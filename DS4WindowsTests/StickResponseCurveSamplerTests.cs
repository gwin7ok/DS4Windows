#nullable enable
using System;
using System.Linq;
using DS4Windows.Core.Settings;
using DS4Windows.Core.Utilities;
using DS4Windows.Processing.Services.Conditioning;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// <see cref="StickResponseCurveSampler"/> の応答サンプリング計算が本番のデッドゾーン／出力カーブと一致し、
    /// Radial／Axial・各カーブ種別・不正なカスタム文字列でも安全に動作することを検証する。
    /// </summary>
    public class StickResponseCurveSamplerTests
    {
        [Fact]
        public void LinearNoDeadZone_ProducesIdentityCurve()
        {
            var mod = new StickDeadZoneInfo();
            mod.Reset();

            StickCurvePreviewData data = StickResponseCurveSampler.Sample(mod, sensitivity: 1.0, curveMode: 0, customBezier: null);

            Assert.False(data.IsAxial);
            Assert.Equal(StickResponseCurveSampler.DefaultSampleSteps + 1, data.PrimaryPoints.Count);
            Assert.Equal(0.0, data.PrimaryPoints.First().Output, precision: 3);
            Assert.Equal(1.0, data.PrimaryPoints.Last().Output, precision: 3);

            var mid = data.PrimaryPoints[StickResponseCurveSampler.DefaultSampleSteps / 2];
            Assert.InRange(Math.Abs(mid.Output - mid.Input), 0.0, 0.02);
        }

        [Fact]
        public void RadialDeadZoneAndMaxOutput_AreReflectedInSampledCurve()
        {
            var mod = new StickDeadZoneInfo();
            mod.Reset();
            mod.deadZone = 32;      // ~0.25
            mod.maxOutput = 60.0;   // 0.60

            StickCurvePreviewData data = StickResponseCurveSampler.Sample(mod, sensitivity: 1.0, curveMode: 0, customBezier: null);

            // デッドゾーン内は 0 のまま
            Assert.All(data.PrimaryPoints.Where(p => p.Input <= 0.20), p => Assert.Equal(0.0, p.Output, precision: 3));
            // 最大出力付近は MaxOutput（0.60 周辺）に頭打ちされる
            Assert.InRange(data.PrimaryPoints.Last().Output, 0.55, 0.65);
        }

        [Fact]
        public void AntiDeadZone_ProducesVerticalStepAtDeadZoneBoundary()
        {
            var mod = new StickDeadZoneInfo();
            mod.Reset();
            mod.deadZone = 25;       // ~0.20
            mod.antiDeadZone = 30;   // 0.30

            StickCurvePreviewData data = StickResponseCurveSampler.Sample(mod, sensitivity: 1.0, curveMode: 0, customBezier: null);

            bool hasVerticalStep = false;
            for (int i = 1; i < data.PrimaryPoints.Count; i++)
            {
                var prev = data.PrimaryPoints[i - 1];
                var curr = data.PrimaryPoints[i];
                if (Math.Abs(prev.Input - curr.Input) < 1e-9 && prev.Output == 0.0 && curr.Output >= 0.25)
                {
                    hasVerticalStep = true;
                    break;
                }
            }

            Assert.True(hasVerticalStep, "アンチデッドゾーン境界で同一 Input の垂直立ち上がり点が出力されていない");
        }

        [Theory]
        [InlineData(1)] // EnhancedPrecision
        [InlineData(2)] // Quadratic
        [InlineData(3)] // Cubic
        [InlineData(4)] // EaseoutQuad
        [InlineData(5)] // EaseoutCubic
        public void PresetCurves_ProduceExpectedRelativeMidpointShapes(int curveMode)
        {
            var mod = new StickDeadZoneInfo();
            mod.Reset();

            StickCurvePreviewData data = StickResponseCurveSampler.Sample(mod, sensitivity: 1.0, curveMode: curveMode, customBezier: null);
            double midOutput = data.PrimaryPoints[StickResponseCurveSampler.DefaultSampleSteps / 2].Output;

            Assert.Equal(0.0, data.PrimaryPoints.First().Output, precision: 3);
            Assert.Equal(1.0, data.PrimaryPoints.Last().Output, precision: 2);

            if (curveMode is 1 or 2 or 3)
            {
                // 精度重視・2次・3次は中盤の出力がリニア（0.5）より控えめ
                Assert.True(midOutput < 0.50, $"curveMode={curveMode}: midOutput={midOutput}");
            }
            else
            {
                // Easeout 系は中盤の出力がリニア（0.5）より高め
                Assert.True(midOutput > 0.50, $"curveMode={curveMode}: midOutput={midOutput}");
            }
        }

        [Fact]
        public void CustomBezierMode_HandlesUninitializedOrMalformedDefinitionSafely()
        {
            var mod = new StickDeadZoneInfo();
            mod.Reset();

            // LUT 未初期化かつ不正文字列でも例外を出さずにフォールバックする
            var uninitialized = new BezierCurve { CustomDefinition = "not-a-curve" };
            StickCurvePreviewData fallback = StickResponseCurveSampler.Sample(mod, sensitivity: 1.0, curveMode: 6, customBezier: uninitialized);
            Assert.Equal(StickResponseCurveSampler.DefaultSampleSteps + 1, fallback.PrimaryPoints.Count);

            // 有効なカスタムベジェ曲線
            var valid = new BezierCurve();
            valid.InitBezierCurve("0.25, 0.75, 0.25, 1.00", BezierCurve.AxisType.LSRS, setCustomDefinitionProperty: true);
            StickCurvePreviewData custom = StickResponseCurveSampler.Sample(mod, sensitivity: 1.0, curveMode: 6, customBezier: valid);
            Assert.True(custom.PrimaryPoints[StickResponseCurveSampler.DefaultSampleSteps / 2].Output > 0.55);
        }

        [Fact]
        public void AxialMode_SamplesXAndYAxesSeparately()
        {
            var mod = new StickDeadZoneInfo();
            mod.Reset();
            mod.deadzoneType = StickDeadZoneInfo.DeadZoneType.Axial;
            mod.xAxisDeadInfo.deadZone = 10;
            mod.yAxisDeadInfo.deadZone = 60;

            StickCurvePreviewData data = StickResponseCurveSampler.Sample(mod, sensitivity: 1.0, curveMode: 0, customBezier: null);

            Assert.True(data.IsAxial);
            Assert.True(data.HasDistinctSecondaryAxis);
            Assert.True(data.PrimaryPoints.Count >= StickResponseCurveSampler.DefaultSampleSteps + 1);
            Assert.True(data.SecondaryPoints.Count >= StickResponseCurveSampler.DefaultSampleSteps + 1);
            // 入力 0.30 付近では X 軸は出力が出始めているが、Y 軸（DZ ~0.47）はまだ 0
            Assert.True(data.PrimaryPoints.First(p => p.Input >= 0.30).Output > 0.10);
            Assert.Equal(0.0, data.SecondaryPoints.First(p => p.Input >= 0.30).Output, precision: 3);
        }
    }
}
