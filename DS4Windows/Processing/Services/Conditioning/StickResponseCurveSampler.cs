using System;
using System.Collections.Generic;
using DS4Windows.Core.Settings;
using DS4Windows.Core.Utilities;

namespace DS4Windows.Processing.Services.Conditioning
{
    /// <summary>
    /// スティック応答カーブのプレビュー点列を、本番と同一の
    /// <see cref="StickDeadZoneProcessor"/>・<see cref="OutputCurveProcessor"/> でサンプリングする純粋計算部品。
    /// </summary>
    public static class StickResponseCurveSampler
    {
        public const int DefaultSampleSteps = 127;
        private const double StepJumpThreshold = 0.03;

        private static readonly StickDeadZoneProcessor DeadZoneProcessor = new StickDeadZoneProcessor();
        private static readonly OutputCurveProcessor CurveProcessor = new OutputCurveProcessor();

        /// <summary>
        /// 現在のスティック設定から 0.0〜1.0 の入力に対する出力応答をサンプリングする。
        /// 呼び出し側の設定オブジェクト（<paramref name="mod"/> や <paramref name="customBezier"/>）は書き換えない。
        /// </summary>
        public static StickCurvePreviewData Sample(
            StickDeadZoneInfo mod,
            double sensitivity,
            int curveMode,
            BezierCurve? customBezier,
            int steps = DefaultSampleSteps)
        {
            ArgumentNullException.ThrowIfNull(mod);
            if (steps < 2)
            {
                steps = DefaultSampleSteps;
            }

            BezierCurve safeBezier = ResolveSafeBezier(curveMode, customBezier);
            bool isAxial = mod.deadzoneType == StickDeadZoneInfo.DeadZoneType.Axial;

            var primary = new List<(double Input, double Output)>(steps + 2);
            var secondary = isAxial ? new List<(double Input, double Output)>(steps + 2) : new List<(double Input, double Output)>(0);
            bool hasDistinctY = false;

            double prevInput = 0.0;
            double prevOutX = 0.0;
            double prevOutY = 0.0;

            for (int i = 0; i <= steps; i++)
            {
                double input = (double)i / steps;
                byte raw = (byte)Math.Clamp((int)Math.Round(128.0 + input * 127.0), 128, 255);

                double outX = EvaluateSingleAxis(mod, sensitivity, curveMode, safeBezier, rawX: raw, rawY: 128, readY: false);
                if (i > 0 && prevOutX <= 0.0 && outX > StepJumpThreshold)
                {
                    // アンチデッドゾーンによる不連続ジャンプはデッドゾーン境界で垂直に立ち上げる
                    primary.Add((prevInput, outX));
                }

                primary.Add((input, outX));
                prevOutX = outX;

                if (isAxial)
                {
                    double outY = EvaluateSingleAxis(mod, sensitivity, curveMode, safeBezier, rawX: 128, rawY: raw, readY: true);
                    if (i > 0 && prevOutY <= 0.0 && outY > StepJumpThreshold)
                    {
                        secondary.Add((prevInput, outY));
                    }

                    secondary.Add((input, outY));
                    prevOutY = outY;

                    if (Math.Abs(outX - outY) > 0.015)
                    {
                        hasDistinctY = true;
                    }
                }

                prevInput = input;
            }

            double deadZoneX = isAxial
                ? Math.Clamp(mod.xAxisDeadInfo.deadZone / 127.0, 0.0, 1.0)
                : Math.Clamp(mod.deadZone / 127.0, 0.0, 1.0);
            double deadZoneY = isAxial
                ? Math.Clamp(mod.yAxisDeadInfo.deadZone / 127.0, 0.0, 1.0)
                : deadZoneX;
            double maxZoneX = isAxial
                ? Math.Clamp(mod.xAxisDeadInfo.maxZone / 100.0, 0.0, 1.0)
                : Math.Clamp(mod.maxZone / 100.0, 0.0, 1.0);
            double antiDeadZoneX = isAxial
                ? Math.Clamp(mod.xAxisDeadInfo.antiDeadZone / 100.0, 0.0, 1.0)
                : Math.Clamp(mod.antiDeadZone / 100.0, 0.0, 1.0);
            double maxOutputX = isAxial
                ? Math.Clamp(mod.xAxisDeadInfo.maxOutput / 100.0, 0.0, 1.0)
                : Math.Clamp(mod.maxOutput / 100.0, 0.0, 1.0);

            return new StickCurvePreviewData(
                primary,
                secondary,
                isAxial,
                hasDistinctY,
                deadZoneX,
                deadZoneY,
                maxZoneX,
                antiDeadZoneX,
                maxOutputX,
                curveMode);
        }

        private static double EvaluateSingleAxis(
            StickDeadZoneInfo mod,
            double sensitivity,
            int curveMode,
            BezierCurve safeBezier,
            byte rawX,
            byte rawY,
            bool readY)
        {
            byte x = rawX;
            byte y = rawY;
            byte outer = 0;

            DeadZoneProcessor.Process(mod, rawX, rawY, ref x, ref y, ref outer);

            if (mod.deadzoneType == StickDeadZoneInfo.DeadZoneType.Radial && Math.Abs(sensitivity - 1.0) > 1e-9)
            {
                x = (byte)NumericUtil.Clamp(0, sensitivity * (x - 128.0) + 128.0, 255);
                y = (byte)NumericUtil.Clamp(0, sensitivity * (y - 128.0) + 128.0, 255);
            }

            if (curveMode > 0 && (x != 128 || y != 128))
            {
                CurveProcessor.ProcessStickCurve(curveMode, mod.deadzoneType, safeBezier, ref x, ref y);
            }

            byte result = readY ? y : x;
            return Math.Clamp((result - 128.0) / 127.0, 0.0, 1.0);
        }

        private static BezierCurve ResolveSafeBezier(int curveMode, BezierCurve? source)
        {
            if (curveMode != 6)
            {
                return source ?? new BezierCurve();
            }

            if (source?.arrayBezierLUT != null)
            {
                return source;
            }

            var fallback = new BezierCurve();
            string def = source?.CustomDefinition ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(def))
            {
                fallback.InitBezierCurve(def, BezierCurve.AxisType.LSRS, setCustomDefinitionProperty: false);
            }
            else
            {
                fallback.InitBezierCurve(0.0, 0.0, 1.0, 1.0, BezierCurve.AxisType.LSRS);
            }

            return fallback;
        }
    }
}
