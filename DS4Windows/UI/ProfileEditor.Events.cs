using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DS4Windows.UI.Services;
using DS4Windows.UI.ViewModels;
using Xceed.Wpf.Toolkit;

namespace DS4Windows.UI
{
    /// <summary>ViewModel のイベントの登録と解除。</summary>
    public partial class ProfileEditor
    {
        private void SetupEvents()
        {
            outputPanel.OutConTypeCombo.SelectionChanged += OutConTypeCombo_SelectionChanged;
            outputPanel.RumbleTestClick += RumbleTestBtn_Click;
            generalPanel.UseControllerReadoutClick += UseControllerReadoutCk_Click;
            generalPanel.LaunchProgramBrowseClick += LaunchProgBrowseBtn_Click;
            mappingListBox.SelectionChanged += MappingListBox_SelectionChanged;
            Closed += ProfileEditor_Closed;

            profileSettingsVM.SixAxis.PropertyChanged += ProfileSettingsVM_PropertyChanged;
            sixAxisPanel.CustomCurveEditorRequested += SixAxisPanel_CustomCurveEditorRequested;
            gyroPanel.TiltControlClicked += GyroPanel_TiltControlClicked;
            gyroPanel.CalibrationRequested += GyroCalibration_Click;
            profileSettingsVM.Touchpad.PropertyChanged += TouchpadVM_PropertyChanged;
            touchpadPanel.SwipeControlClicked += TouchpadPanel_SwipeControlClicked;
            profileSettingsVM.Triggers.PropertyChanged += TriggersVM_PropertyChanged;
            profileSettingsVM.Sticks.Left.PropertyChanged += SticksVM_PropertyChanged;
            profileSettingsVM.Sticks.Right.PropertyChanged += SticksVM_PropertyChanged;
            profileSettingsVM.Lightbar.PropertyChanged += LightbarVM_PropertyChanged;
            sticksPanel.CustomCurveEditorRequested += SticksPanel_CustomCurveEditorRequested;
            sticksPanel.CalibrationRequested += CalibrateStick_OnClick;
            triggersPanel.CustomCurveEditorRequested += TriggersPanel_CustomCurveEditorRequested;

            // XAML イベント属性を増やさずに編集中の変更を広く検知するため、ルーティングイベントをコードビハインドで購読する
            AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(EditorInput_TextChanged));
            AddHandler(RangeBase.ValueChangedEvent, new RoutedPropertyChangedEventHandler<double>(EditorInput_RangeValueChanged));
            AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(EditorInput_ToggleChanged));
            AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(EditorInput_ToggleChanged));
            AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(EditorInput_SelectionChanged));

            // フォーカスがメインウィンドウやタブ見出し側にある状態でも Ctrl+S で保存できるよう親ウィンドウを購読する
            Loaded += ProfileEditor_LoadedForShortcuts;
        }

        private void ProfileEditor_LoadedForShortcuts(object sender, RoutedEventArgs e)
        {
            AttachShortcutHostWindow();
        }

        private void AttachShortcutHostWindow()
        {
            Window? window = Window.GetWindow(this);
            if (ReferenceEquals(window, shortcutHostWindow))
            {
                return;
            }

            DetachShortcutHostWindow();
            if (window != null)
            {
                shortcutHostWindow = window;
                shortcutHostWindow.PreviewKeyDown += ShortcutHostWindow_PreviewKeyDown;
            }
        }

        private void DetachShortcutHostWindow()
        {
            if (shortcutHostWindow != null)
            {
                shortcutHostWindow.PreviewKeyDown -= ShortcutHostWindow_PreviewKeyDown;
                shortcutHostWindow = null;
            }
        }

        private void ShortcutHostWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.S || Keyboard.Modifiers != ModifierKeys.Control)
            {
                return;
            }

            if (!IsVisible || leftPaneEditor != null)
            {
                return;
            }

            // フォーカス中の入力欄の未確定テキスト（LostFocus 更新）を先に反映してから保存する
            if (Keyboard.FocusedElement is TextBox focusedTextBox)
            {
                focusedTextBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            }

            if (SaveCommand.CanExecute(null))
            {
                SaveCommand.Execute(null);
                e.Handled = true;
            }
        }

        private bool ShouldIgnoreDirtyEvent(object? originalSource)
        {
            if (isLoadingProfile || leftPaneEditor != null)
            {
                return true;
            }

            if (originalSource is FrameworkElement fe && !fe.IsLoaded)
            {
                return true;
            }

            if (originalSource is DependencyObject dep)
            {
                if (IsInsideControl(dep, conReadingsUserCon))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasInteractiveSpinnerAncestor(DependencyObject source)
        {
            DependencyObject? current = source;
            while (current != null)
            {
                if (current is ButtonSpinner spinner)
                {
                    return spinner.IsMouseOver || spinner.IsKeyboardFocusWithin;
                }

                current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(current)
                    : LogicalTreeHelper.GetParent(current);
            }

            return false;
        }

        private bool IsInsideControl(DependencyObject source, DependencyObject ancestor)
        {
            DependencyObject? current = source;
            while (current != null)
            {
                if (ReferenceEquals(current, ancestor))
                {
                    return true;
                }

                if (ReferenceEquals(current, this))
                {
                    return false;
                }

                current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(current)
                    : LogicalTreeHelper.GetParent(current);
            }

            return false;
        }

        private void EditorInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ShouldIgnoreDirtyEvent(e.OriginalSource))
            {
                return;
            }

            if (e.OriginalSource is TextBoxBase textBox)
            {
                if (textBox.IsReadOnly)
                {
                    return;
                }

                // 初期バインディングによる値流し込みではなく、フォーカス入力またはスピナー操作時のみ未保存にする
                if (!textBox.IsKeyboardFocusWithin && !HasInteractiveSpinnerAncestor(textBox))
                {
                    return;
                }

                SetDirty(true);
            }
        }

        private void EditorInput_RangeValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (ShouldIgnoreDirtyEvent(e.OriginalSource))
            {
                return;
            }

            if (e.OriginalSource is Slider slider && (slider.IsMouseCaptureWithin || slider.IsMouseOver || slider.IsKeyboardFocusWithin))
            {
                SetDirty(true);
            }
        }

        private void EditorInput_ToggleChanged(object sender, RoutedEventArgs e)
        {
            if (ShouldIgnoreDirtyEvent(e.OriginalSource))
            {
                return;
            }

            // ウィンドウサイズ保持チェックボックスや ComboBox/Expander の開閉トグルはプロファイル設定の変更ではない
            if (ReferenceEquals(e.OriginalSource, keepSizeCheckBox))
            {
                return;
            }

            if (e.OriginalSource is CheckBox cb && (cb.IsMouseOver || cb.IsKeyboardFocusWithin || cb.IsFocused))
            {
                SetDirty(true);
            }
            else if (e.OriginalSource is RadioButton rb && (rb.IsMouseOver || rb.IsKeyboardFocusWithin || rb.IsFocused))
            {
                SetDirty(true);
            }
        }

        private void EditorInput_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ShouldIgnoreDirtyEvent(e.OriginalSource))
            {
                return;
            }

            // タブ切替や一覧の行選択・初期バインディングではなく、ユーザー操作による ComboBox 選択変更だけを未保存として扱う
            if (e.OriginalSource is ComboBox combo && (combo.IsDropDownOpen || combo.IsKeyboardFocusWithin || combo.IsMouseOver))
            {
                SetDirty(true);
            }
        }

        private void LightbarVM_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (isLoadingProfile)
            {
                return;
            }

            switch (e.PropertyName)
            {
                case nameof(LightbarSettingsViewModel.MainColor):
                case nameof(LightbarSettingsViewModel.LowColor):
                case nameof(LightbarSettingsViewModel.FlashColor):
                case nameof(LightbarSettingsViewModel.ChargingColor):
                case nameof(LightbarSettingsViewModel.Rainbow):
                    SetDirty(true);
                    break;
            }
        }

        /// <summary>
        /// 6 軸の設定の値が変わったとき、試験表示（デッドゾーン）へ反映する。
        /// </summary>
        private void ProfileSettingsVM_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(SixAxisSettingsViewModel.SXDeadZone): UpdateReadingsSXDeadZone(sender, EventArgs.Empty); break;
                case nameof(SixAxisSettingsViewModel.SZDeadZone): UpdateReadingsSZDeadZone(sender, EventArgs.Empty); break;
            }
        }

        /// <summary>
        /// 左右のスティックの軸ごとのデッドゾーンが変わったとき、試験表示へ反映する。
        /// </summary>
        private void AxialStick_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            bool left = ReferenceEquals(sender, sticksPanel.AxialLeft.AxialVM);
            switch (e.PropertyName)
            {
                case nameof(AxialStickControlViewModel.DeadZoneX):
                    if (left) UpdateReadingsLsDeadZoneX(sender, EventArgs.Empty); else UpdateReadingsRsDeadZoneX(sender, EventArgs.Empty);
                    break;
                case nameof(AxialStickControlViewModel.DeadZoneY):
                    if (left) UpdateReadingsLsDeadZoneY(sender, EventArgs.Empty); else UpdateReadingsRsDeadZoneY(sender, EventArgs.Empty);
                    break;
            }
        }

        /// <summary>デッドゾーンの種類（円形／軸ごと）に合わせて、入力の表示の値と形（楕円／長方形）を更新する。</summary>
        private void ApplyReadingsDeadZoneShape()
        {
            var dead = ReadingsDeadZoneSnapshot.Create(profileSettingsVM, sticksPanel.AxialLeft.AxialVM, sticksPanel.AxialRight.AxialVM);
            if (dead.LsDeadX is { } lsDeadX && dead.LsDeadY is { } lsDeadY)
            {
                conReadingsUserCon.LsDeadX = lsDeadX;
                conReadingsUserCon.LsDeadY = lsDeadY;
            }
            if (dead.RsDeadX is { } rsDeadX && dead.RsDeadY is { } rsDeadY)
            {
                conReadingsUserCon.RsDeadX = rsDeadX;
                conReadingsUserCon.RsDeadY = rsDeadY;
            }
            conReadingsUserCon.LsDeadAxial = profileSettingsVM.Sticks.Left.IsAxialDeadZone;
            conReadingsUserCon.RsDeadAxial = profileSettingsVM.Sticks.Right.IsAxialDeadZone;
        }

        private void SticksVM_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // デッドゾーンを変えたら、コントローラーの読み取り値の表示（試験表示）へ反映する。左右は、通知の送り手で見分ける
            bool left = ReferenceEquals(sender, profileSettingsVM.Sticks.Left);
            switch (e.PropertyName)
            {
                case nameof(StickSideViewModel.DeadTypeIndex):
                    ApplyReadingsDeadZoneShape(); break;
                case nameof(StickSideViewModel.DeadZone):
                    if (left) UpdateReadingsLsDeadZone(sender, EventArgs.Empty); else UpdateReadingsRsDeadZone(sender, EventArgs.Empty);
                    break;
                case nameof(StickSideViewModel.DriftXAxis):
                case nameof(StickSideViewModel.DriftYAxis):
                    if (left) UpdateReadingsLSDrift(sender, EventArgs.Empty); else UpdateReadingsRSDrift(sender, EventArgs.Empty);
                    break;
            }
        }

        private void TriggersVM_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // デッドゾーンを変えたら、コントローラーの読み取り値の表示（試験表示）へ反映する
            switch (e.PropertyName)
            {
                case nameof(TriggerSettingsViewModel.L2DeadZone): UpdateReadingsL2DeadZone(sender, EventArgs.Empty); break;
                case nameof(TriggerSettingsViewModel.R2DeadZone): UpdateReadingsR2DeadZone(sender, EventArgs.Empty); break;
            }
        }

        private void UnregisterEvents()
        {
            outputPanel.OutConTypeCombo.SelectionChanged -= OutConTypeCombo_SelectionChanged;
            outputPanel.RumbleTestClick -= RumbleTestBtn_Click;
            generalPanel.UseControllerReadoutClick -= UseControllerReadoutCk_Click;
            generalPanel.LaunchProgramBrowseClick -= LaunchProgBrowseBtn_Click;
            mappingListBox.SelectionChanged -= MappingListBox_SelectionChanged;
            Closed -= ProfileEditor_Closed;

            profileSettingsVM.SixAxis.PropertyChanged -= ProfileSettingsVM_PropertyChanged;
            sixAxisPanel.CustomCurveEditorRequested -= SixAxisPanel_CustomCurveEditorRequested;
            gyroPanel.TiltControlClicked -= GyroPanel_TiltControlClicked;
            gyroPanel.CalibrationRequested -= GyroCalibration_Click;
            profileSettingsVM.Touchpad.PropertyChanged -= TouchpadVM_PropertyChanged;
            touchpadPanel.SwipeControlClicked -= TouchpadPanel_SwipeControlClicked;
            profileSettingsVM.Triggers.PropertyChanged -= TriggersVM_PropertyChanged;
            profileSettingsVM.Sticks.Left.PropertyChanged -= SticksVM_PropertyChanged;
            profileSettingsVM.Sticks.Right.PropertyChanged -= SticksVM_PropertyChanged;
            profileSettingsVM.Lightbar.PropertyChanged -= LightbarVM_PropertyChanged;
            sticksPanel.CustomCurveEditorRequested -= SticksPanel_CustomCurveEditorRequested;
            sticksPanel.CalibrationRequested -= CalibrateStick_OnClick;
            triggersPanel.CustomCurveEditorRequested -= TriggersPanel_CustomCurveEditorRequested;
            if (sticksPanel.AxialLeft.AxialVM != null) sticksPanel.AxialLeft.AxialVM.PropertyChanged -= AxialStick_PropertyChanged;
            if (sticksPanel.AxialRight.AxialVM != null) sticksPanel.AxialRight.AxialVM.PropertyChanged -= AxialStick_PropertyChanged;

            RemoveHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(EditorInput_TextChanged));
            RemoveHandler(RangeBase.ValueChangedEvent, new RoutedPropertyChangedEventHandler<double>(EditorInput_RangeValueChanged));
            RemoveHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(EditorInput_ToggleChanged));
            RemoveHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(EditorInput_ToggleChanged));
            RemoveHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(EditorInput_SelectionChanged));
            Loaded -= ProfileEditor_LoadedForShortcuts;
            DetachShortcutHostWindow();

            if (applyStatusTimer != null)
            {
                applyStatusTimer.Stop();
                applyStatusTimer.Elapsed -= ApplyStatusTimer_Elapsed;
                applyStatusTimer.Dispose();
                applyStatusTimer = null;
            }

            inputTimer?.Stop();
            if (inputTimer != null) inputTimer.Elapsed -= InputDS4;
            inputTimer = null;

            StopEditorBindings();
        }
    }
}
