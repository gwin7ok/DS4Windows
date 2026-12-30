using System;
using DS4Windows.Core.Model;
using DS4Windows.UI.ViewModels;

namespace DS4Windows.UI
{
    /// <summary>
    /// プロファイル編集画面の「LS」「RS」（スティック）の部分。DataContext は <see cref="StickSettingsViewModel"/>。
    /// 左右とも同じ部品（<see cref="StickSideSettingsView"/>）を使う。
    /// 曲線の編集画面・スティックの校正は、編集画面の全体（実機・ダイアログ）に関わるため、イベントで編集画面へ知らせる。
    /// </summary>
    public partial class StickSettingsPanel : System.Windows.Controls.UserControl
    {
        public StickSettingsPanel()
        {
            InitializeComponent();
            leftView.CustomCurveEditorRequested += (s, e) => CustomCurveEditorRequested?.Invoke(this, "LS");
            rightView.CustomCurveEditorRequested += (s, e) => CustomCurveEditorRequested?.Invoke(this, "RS");
            leftView.CalibrationRequested += (s, e) => CalibrationRequested?.Invoke(this, 0);
            rightView.CalibrationRequested += (s, e) => CalibrationRequested?.Invoke(this, 1);
        }

        /// <summary>カスタム曲線の編集が求められた。引数は対象（"LS" か "RS"）。</summary>
        public event EventHandler<string>? CustomCurveEditorRequested;

        /// <summary>スティックの校正が求められた。引数は 0＝左、1＝右。</summary>
        public event EventHandler<int>? CalibrationRequested;

        // 軸別デッドゾーンの部品。編集画面が、機器との結び付け・試験表示への反映に使う
        public AxialStickUserControl AxialLeft => leftView.AxialStick;
        public AxialStickUserControl AxialRight => rightView.AxialStick;

        /// <summary>LS・RS の Outer Bind の割り当ての表示を、割り当ての一覧の各コントロールへ結ぶ。</summary>
        public void AssignOuterBindAssociation(MappingListViewModel mappingList)
        {
            leftView.AssignOuterBindAssociation(mappingList, DS4Controls.LSOuter);
            rightView.AssignOuterBindAssociation(mappingList, DS4Controls.RSOuter);
        }

        /// <summary>テーマ切替時に左右の応答カーブプレビューを再描画する。</summary>
        public void RefreshThemeColors()
        {
            leftView.RefreshThemeColors();
            rightView.RefreshThemeColors();
        }
    }
}
