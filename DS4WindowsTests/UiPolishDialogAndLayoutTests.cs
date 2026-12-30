#nullable enable
using System;
using System.Linq;
using System.Xml.Linq;
using DS4Windows.Core.Model;
using DS4Windows.Core.Settings;
using DS4Windows.UI;
using DS4Windows.UI.Abstractions;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// ダイアログのキーボード操作（Enter/Esc/Ctrl+S）、主要／破壊的ボタンスタイル、
    /// レイアウト見切れ・スクロールバー・右端揃え・RTL 撤去・録画中 Esc 保護を検証する。
    /// </summary>
    public class UiPolishDialogAndLayoutTests
    {
        [Theory]
        [InlineData("DS4Windows/UI/ChangelogWindow.xaml", "closeBtn")]
        [InlineData("DS4Windows/UI/LogMessageDisplay.xaml", "okayButton")]
        [InlineData("DS4Windows/UI/PluginOutDevWindow.xaml", "cancelBtn")]
        [InlineData("DS4Windows/UI/PresetOptionWindow.xaml", "presetCancelBtn")]
        [InlineData("DS4Windows/UI/RenameProfileWindow.xaml", "cancelBtn")]
        [InlineData("DS4Windows/UI/UpdaterWindow.xaml", "noBtn")]
        [InlineData("DS4Windows/UI/WelcomeDialog.xaml", "finishedBtn")]
        [InlineData("DS4Windows/UI/LanguageSelectDialog.xaml", "cancelBtn")]
        [InlineData("DS4Windows/UI/RecordBox.xaml", "cancelBtn")]
        public void DialogCancelButtons_SetIsCancelTrue(string xamlPath, string buttonName)
        {
            XDocument doc = XamlTestHelper.Load(xamlPath);
            if (doc == null) return;

            XElement button = XamlTestHelper.FindByName(doc, buttonName);
            Assert.Equal("True", XamlTestHelper.Attr(button, "IsCancel"));
        }

        [Theory]
        [InlineData("DS4Windows/UI/About.xaml")]
        [InlineData("DS4Windows/UI/ColorPickerWindow.xaml")]
        [InlineData("DS4Windows/UI/ControllerRegisterOptionsWindow.xaml")]
        [InlineData("DS4Windows/UI/PresetOptionWindow.xaml")]
        public void EscapeKeyOnlyDialogs_BindEscapeKey(string xamlPath)
        {
            XDocument doc = XamlTestHelper.Load(xamlPath);
            if (doc == null) return;

            bool hasEscape = doc.Descendants()
                .Where(e => e.Name.LocalName == "KeyBinding")
                .Any(kb => XamlTestHelper.Attr(kb, "Key") == "Escape");
            Assert.True(hasEscape, $"{xamlPath} に Escape の KeyBinding がない");
        }

        [Fact]
        public void ProfileEditor_BindsCtrlSToSaveCommand()
        {
            XDocument doc = XamlTestHelper.Load("DS4Windows/UI/ProfileEditor.xaml");
            if (doc == null) return;

            XElement? ctrlS = doc.Descendants()
                .Where(e => e.Name.LocalName == "KeyBinding")
                .FirstOrDefault(kb => XamlTestHelper.Attr(kb, "Key") == "S" && XamlTestHelper.Attr(kb, "Modifiers") == "Control");
            Assert.NotNull(ctrlS);
            Assert.Contains("SaveCommand", XamlTestHelper.Attr(ctrlS!, "Command") ?? string.Empty);
        }

        [Theory]
        [InlineData("DS4Windows/UI/ProfileEditor.xaml", "saveBtn")]
        [InlineData("DS4Windows/UI/AssignmentEditor.xaml", "saveBtn")]
        [InlineData("DS4Windows/UI/RecordBox.xaml", "saveBtn")]
        [InlineData("DS4Windows/UI/AutoProfiles.xaml", "saveAutoBtn")]
        [InlineData("DS4Windows/UI/DupBox.xaml", "saveBtn")]
        [InlineData("DS4Windows/UI/RenameProfileWindow.xaml", "confirmBtn")]
        [InlineData("DS4Windows/UI/PresetOptionWindow.xaml", "presetApplyBtn")]
        [InlineData("DS4Windows/UI/PluginOutDevWindow.xaml", "acceptBtn")]
        [InlineData("DS4Windows/UI/LanguageSelectDialog.xaml", "okBtn")]
        [InlineData("DS4Windows/UI/OutputSlotManagerControl.xaml", "slotChangeAcceptBtn")]
        [InlineData("DS4Windows/UI/LogMessageDisplay.xaml", "okayButton")]
        [InlineData("DS4Windows/UI/WelcomeDialog.xaml", "finishedBtn")]
        public void PrimaryCommitButtons_UsePrimaryButtonStyle(string xamlPath, string buttonName)
        {
            XDocument doc = XamlTestHelper.Load(xamlPath);
            if (doc == null) return;

            XElement button = XamlTestHelper.FindByName(doc, buttonName);
            Assert.Contains("PrimaryButtonStyle", XamlTestHelper.Attr(button, "Style") ?? string.Empty);
        }

        [Theory]
        [InlineData("DS4Windows/UI/ProfileEditor.xaml", "resetAllControlsBtn")]
        [InlineData("DS4Windows/UI/ProfileEditor.xaml", "removeActionBtn")]
        [InlineData("DS4Windows/UI/MainWindow.xaml", "deleteProfBtn")]
        [InlineData("DS4Windows/UI/MainWindow.xaml", "clearLogBtn")]
        [InlineData("DS4Windows/UI/AutoProfiles.xaml", "removeAutoBtn")]
        [InlineData("DS4Windows/UI/RecordBox.xaml", "clearStepsBtn")]
        public void DestructiveButtons_UseDestructiveButtonStyle(string xamlPath, string buttonName)
        {
            XDocument doc = XamlTestHelper.Load(xamlPath);
            if (doc == null) return;

            XElement button = XamlTestHelper.FindByName(doc, buttonName);
            Assert.Contains("DestructiveButtonStyle", XamlTestHelper.Attr(button, "Style") ?? string.Empty);
        }

        [Fact]
        public void GeneralSettingsAndAutoProfiles_RemoveFixed20pxHeightsAndRtlHack()
        {
            XDocument general = XamlTestHelper.Load("DS4Windows/UI/GeneralSettingsPanel.xaml");
            if (general != null)
            {
                XElement readoutCk = XamlTestHelper.FindByName(general, "useControllerReadoutCk");
                Assert.Null(XamlTestHelper.Attr(readoutCk, "FlowDirection"));
                // 「設定対象」ラベルより先頭（左側）に配置されていること
                Assert.Same(readoutCk, readoutCk.Parent!.Elements().First());

                var upDownHeights = general.Descendants()
                    .Where(e => e.Name.LocalName.EndsWith("UpDown", StringComparison.Ordinal))
                    .Select(e => XamlTestHelper.Attr(e, "Height"))
                    .Where(h => h == "20")
                    .ToList();
                Assert.Empty(upDownHeights);
            }

            XDocument autoProfiles = XamlTestHelper.Load("DS4Windows/UI/AutoProfiles.xaml");
            if (autoProfiles != null)
            {
                Assert.Null(XamlTestHelper.Attr(XamlTestHelper.FindByName(autoProfiles, "removeAutoBtn"), "Height"));
                Assert.Null(XamlTestHelper.Attr(XamlTestHelper.FindByName(autoProfiles, "saveAutoBtn"), "Height"));
            }
        }

        [Fact]
        public void AssignmentEditorAndSpecialActions_FixScrollbarAndEllipsis()
        {
            XDocument assignment = XamlTestHelper.Load("DS4Windows/UI/AssignmentEditor.xaml");
            if (assignment != null)
            {
                XElement triggers = XamlTestHelper.FindByName(assignment, "triggersListView");
                Assert.Equal("Disabled", XamlTestHelper.Attr(triggers, "ScrollViewer.HorizontalScrollBarVisibility"));
            }

            XDocument profileEditor = XamlTestHelper.Load("DS4Windows/UI/ProfileEditor.xaml");
            if (profileEditor != null)
            {
                XElement lv = XamlTestHelper.FindByName(profileEditor, "specialActionsLV");
                var textBlocks = lv.Descendants().Where(e => e.Name.LocalName == "TextBlock").ToList();
                Assert.True(textBlocks.Count >= 3);
                Assert.All(textBlocks, tb =>
                {
                    Assert.Equal("CharacterEllipsis", XamlTestHelper.Attr(tb, "TextTrimming"));
                    Assert.False(string.IsNullOrWhiteSpace(XamlTestHelper.Attr(tb, "ToolTip")));
                });
            }
        }

        [Fact]
        public void RecordBox_AlignsRightMargins_AndBlocksCancelWhileRecording()
        {
            XDocument doc = XamlTestHelper.Load("DS4Windows/UI/RecordBox.xaml");
            if (doc != null)
            {
                Assert.Equal("0,10,0,0", XamlTestHelper.Attr(XamlTestHelper.FindByName(doc, "addMouseMoveBtn"), "Margin"));
                Assert.Equal("0,10,0,0", XamlTestHelper.Attr(XamlTestHelper.FindByName(doc, "addWaitTimeBtn"), "Margin"));
            }

            WpfPanelTestRunner.Run(() =>
            {
                var themeUri = new Uri("/DS4Windows;component/UI/Themes/ModernLightTheme.xaml", UriKind.Relative);
                var themeDict = (System.Windows.ResourceDictionary)System.Windows.Application.LoadComponent(themeUri);
                var merged = System.Windows.Application.Current!.Resources.MergedDictionaries;
                merged.Add(themeDict);
                try
                {
                    var settings = new DS4ControlSettings(DS4Controls.Cross);
                    IEditorWindowFactory factory = TestHost.GetService<IEditorWindowFactory>();
                    RecordBox box = factory.CreateRecordBox(0, settings, targetDevice: -1, showscan: true, repeatable: true, showPlaybackOptions: true);

                    bool canceled = false;
                    box.Cancel += (s, e) => canceled = true;

                    box.RecordBoxVM.Recording = true;
                    box.RecordBoxVM.ControlsEnabled = false;
                    box.CancelCommand.Execute(null);
                    Assert.False(canceled);

                    box.RecordBoxVM.Recording = false;
                    box.RecordBoxVM.ControlsEnabled = true;
                    box.CancelCommand.Execute(null);
                    Assert.True(canceled);
                }
                finally
                {
                    merged.Remove(themeDict);
                }
            });
        }

        [Fact]
        public void ControllersTable_HasExTooltipActionHeaderAndLightbarSwatch()
        {
            XDocument main = XamlTestHelper.Load("DS4Windows/UI/MainWindow.xaml");
            if (main == null) return;

            XElement exCol = XamlTestHelper.FindByName(main, "exclusiveColumn");
            Assert.Contains("MainWindow_ExColumnTip", exCol.ToString());

            XElement editCol = XamlTestHelper.FindByName(main, "editColumn");
            Assert.Equal("{lex:Loc MainWindow_ColAction}", XamlTestHelper.Attr(editCol, "Header"));

            XElement lightBtn = XamlTestHelper.FindByName(main, "LightColorBtn");
            Assert.Contains("ColorSwatchButtonStyle", XamlTestHelper.Attr(lightBtn, "Style") ?? string.Empty);
            Assert.Equal("{lex:Loc MainWindow_LightbarColorTip}", XamlTestHelper.Attr(lightBtn, "ToolTip"));
        }

        [Fact]
        public void AutoProfilesAndRecordBox_DefineClickThroughEmptyStateGuides()
        {
            XDocument autoProfiles = XamlTestHelper.Load("DS4Windows/UI/AutoProfiles.xaml");
            if (autoProfiles != null)
            {
                XElement guide = XamlTestHelper.FindByName(autoProfiles, "emptyAutoProfilesGuide");
                Assert.Equal("{lex:Loc AutoProfiles_EmptyGuide}", XamlTestHelper.Attr(guide, "Text"));
                Assert.Equal("False", XamlTestHelper.Attr(guide, "IsHitTestVisible"));
            }

            XDocument recordBox = XamlTestHelper.Load("DS4Windows/UI/RecordBox.xaml");
            if (recordBox != null)
            {
                XElement guide = XamlTestHelper.FindByName(recordBox, "emptyMacroGuide");
                Assert.Equal("{lex:Loc RecordBox_EmptyGuide}", XamlTestHelper.Attr(guide, "Text"));
                Assert.Equal("False", XamlTestHelper.Attr(guide, "IsHitTestVisible"));
            }
        }

        [Fact]
        public void LightbarAndBindingWindow_ShowRgbNumericReadoutsAndCloseButton()
        {
            XDocument lightbar = XamlTestHelper.Load("DS4Windows/UI/LightbarSettingsPanel.xaml");
            if (lightbar != null)
            {
                foreach (string name in new[] { "mainColorRValue", "mainColorGValue", "mainColorBValue", "lowColorRValue", "lowColorGValue", "lowColorBValue" })
                {
                    XElement tb = XamlTestHelper.FindByName(lightbar, name);
                    Assert.Equal("TextBlock", tb.Name.LocalName);
                    Assert.Contains("Binding", XamlTestHelper.Attr(tb, "Text") ?? string.Empty);
                }
            }

            XDocument binding = XamlTestHelper.Load("DS4Windows/UI/BindingWindow.xaml");
            if (binding != null)
            {
                foreach (string name in new[] { "extrasColorRValue", "extrasColorGValue", "extrasColorBValue" })
                {
                    XElement tb = XamlTestHelper.FindByName(binding, name);
                    Assert.Equal("TextBlock", tb.Name.LocalName);
                    Assert.Contains("Binding", XamlTestHelper.Attr(tb, "Text") ?? string.Empty);
                }

                XElement closeBtn = XamlTestHelper.FindByName(binding, "closeBindingBtn");
                Assert.Equal("True", XamlTestHelper.Attr(closeBtn, "IsCancel"));
                Assert.Contains("CloseWindowCommand", XamlTestHelper.Attr(closeBtn, "Command") ?? string.Empty);

                XElement mouseSens = XamlTestHelper.FindByName(binding, "extrasMouseSensUD");
                Assert.Null(XamlTestHelper.Attr(mouseSens, "Height"));
                Assert.Equal("22", XamlTestHelper.Attr(mouseSens, "MinHeight"));
            }
        }

        [Fact]
        public void RecordBox_EmptyGuide_TogglesBetweenZeroAndNonZeroSteps()
        {
            WpfPanelTestRunner.Run(() =>
            {
                var themeUri = new Uri("/DS4Windows;component/UI/Themes/ModernLightTheme.xaml", UriKind.Relative);
                var themeDict = (System.Windows.ResourceDictionary)System.Windows.Application.LoadComponent(themeUri);
                var merged = System.Windows.Application.Current!.Resources.MergedDictionaries;
                merged.Add(themeDict);
                try
                {
                    var settings = new DS4ControlSettings(DS4Controls.Cross);
                    IEditorWindowFactory factory = TestHost.GetService<IEditorWindowFactory>();
                    RecordBox box = factory.CreateRecordBox(0, settings, targetDevice: -1, showscan: true, repeatable: true, showPlaybackOptions: true);
                    var guide = Assert.IsType<System.Windows.Controls.TextBlock>(box.FindName("emptyMacroGuide"));

                    var win = new System.Windows.Window
                    {
                        Width = 600,
                        Height = 400,
                        Left = -20000,
                        Top = -20000,
                        ShowInTaskbar = false,
                        ShowActivated = false,
                        WindowStyle = System.Windows.WindowStyle.None,
                        Content = box,
                    };
                    win.Show();
                    try
                    {
                        win.UpdateLayout();
                        Assert.Equal(System.Windows.Visibility.Visible, guide.Visibility);

                        box.RecordBoxVM.AddMacroStep(new DS4Windows.Processing.Macro.MacroStep(
                            300, "Wait 100ms",
                            DS4Windows.Processing.Macro.MacroStep.StepType.Wait,
                            DS4Windows.Processing.Macro.MacroStep.StepOutput.None));
                        win.UpdateLayout();
                        Assert.Equal(System.Windows.Visibility.Collapsed, guide.Visibility);

                        box.RecordBoxVM.MacroSteps.Clear();
                        win.UpdateLayout();
                        Assert.Equal(System.Windows.Visibility.Visible, guide.Visibility);
                    }
                    finally
                    {
                        win.Close();
                    }
                }
                finally
                {
                    merged.Remove(themeDict);
                }
            });
        }
    }
}
