using System;
using System.Collections.Generic;

namespace DS4Windows.Processing.Services.Conditioning
{
    /// <summary>
    /// スティック応答カーブ・プレビュー用の不変データ。
    /// 入力 0.0〜1.0 に対する X（Radial 時は代表軸）・Y 軸の正規化出力点列と主要ゾーン境界を保持する。
    /// </summary>
    public sealed class StickCurvePreviewData
    {
        public StickCurvePreviewData(
            IReadOnlyList<(double Input, double Output)> primaryPoints,
            IReadOnlyList<(double Input, double Output)> secondaryPoints,
            bool isAxial,
            bool hasDistinctSecondaryAxis,
            double deadZoneX,
            double deadZoneY,
            double maxZoneX,
            double antiDeadZoneX,
            double maxOutputX,
            int curveMode)
        {
            ArgumentNullException.ThrowIfNull(primaryPoints);
            ArgumentNullException.ThrowIfNull(secondaryPoints);
            PrimaryPoints = primaryPoints;
            SecondaryPoints = secondaryPoints;
            IsAxial = isAxial;
            HasDistinctSecondaryAxis = hasDistinctSecondaryAxis;
            DeadZoneX = deadZoneX;
            DeadZoneY = deadZoneY;
            MaxZoneX = maxZoneX;
            AntiDeadZoneX = antiDeadZoneX;
            MaxOutputX = maxOutputX;
            CurveMode = curveMode;
        }

        public IReadOnlyList<(double Input, double Output)> PrimaryPoints { get; }

        public IReadOnlyList<(double Input, double Output)> SecondaryPoints { get; }

        public bool IsAxial { get; }

        public bool HasDistinctSecondaryAxis { get; }

        public double DeadZoneX { get; }

        public double DeadZoneY { get; }

        public double MaxZoneX { get; }

        public double AntiDeadZoneX { get; }

        public double MaxOutputX { get; }

        public int CurveMode { get; }
    }
}
