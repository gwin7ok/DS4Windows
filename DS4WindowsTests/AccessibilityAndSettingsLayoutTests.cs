#nullable enable
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// 設定タブの 2 列レイアウト＆論理グループ配置（OSC/UDP 右列移動）と、
    /// アイコンのみ／色見本ボタンの AutomationProperties.Name および主要フォームの Label Target 紐付けを検証する。
    /// </summary>
    public class AccessibilityAndSettingsLayoutTests
    {
        [Theory]
        [InlineData("DS4Windows/UI/MainWindow.xaml", "fakeExeNameExplainBtn")]
        [InlineData("DS4Windows/UI/MainWindow.xaml", "LightColorBtn")]
        [InlineData("DS4Windows/UI/ProfileEditor.xaml", "ds4LightbarColorBtn")]
        [InlineData("DS4Windows/UI/StickSideSettingsView.xaml", "customEditorBtn")]
        [InlineData("DS4Windows/UI/TriggerSettingsPanel.xaml", "l2CustomEditorBtn")]
        [InlineData("DS4Windows/UI/TriggerSettingsPanel.xaml", "r2CustomEditorBtn")]
        [InlineData("DS4Windows/UI/SixAxisSettingsPanel.xaml", "sxCustomEditorBtn")]
        [InlineData("DS4Windows/UI/SixAxisSettingsPanel.xaml", "szCustomEditorBtn")]
        [InlineData("DS4Windows/UI/LightbarSettingsPanel.xaml", "lowColorBtn")]
        [InlineData("DS4Windows/UI/LightbarSettingsPanel.xaml", "flashColorBtn")]
        [InlineData("DS4Windows/UI/LightbarSettingsPanel.xaml", "chargingColorBtn")]
        [InlineData("DS4Windows/UI/GeneralSettingsPanel.xaml", "launchProgIconBtn")]
        [InlineData("DS4Windows/UI/AssignmentEditor.xaml", "batteryLowColorBtn")]
        [InlineData("DS4Windows/UI/AssignmentEditor.xaml", "batteryFullColorBtn")]
        [InlineData("DS4Windows/UI/WindowTargetEditor.xaml", "targetMark")]
        [InlineData("DS4Windows/UI/BindingWindow.xaml", "extrasColorChoosebtn")]
        public void IconAndColorSwatchControls_HaveLocalizedAutomationName(string xamlPath, string elementName)
        {
            XDocument doc = XamlTestHelper.Load(xamlPath);
            if (doc == null) return;

            XElement element = XamlTestHelper.FindByName(doc, elementName);
            string? autoName = XamlTestHelper.Attr(element, "AutomationProperties.Name");
            Assert.False(string.IsNullOrWhiteSpace(autoName), $"{xamlPath}:{elementName} に AutomationProperties.Name がない");
            Assert.StartsWith("{lex:Loc ", autoName);
        }

        [Fact]
        public void SettingsTab_UsesTwoColumnGrid_WithGroupedLeftColumnAndRightColumnOscUdp()
        {
            XDocument main = XamlTestHelper.Load("DS4Windows/UI/MainWindow.xaml");
            if (main == null) return;

            XElement grid = XamlTestHelper.FindByName(main, "settingsTwoColumnGrid");
            XElement leftCol = XamlTestHelper.FindByName(main, "settingsLeftColumn");
            XElement rightCol = XamlTestHelper.FindByName(main, "settingsRightColumn");

            Assert.Contains(grid, leftCol.Ancestors());
            Assert.Contains(grid, rightCol.Ancestors());
            Assert.Equal("0", XamlTestHelper.Attr(leftCol, "Grid.Column"));
            Assert.Equal("2", XamlTestHelper.Attr(rightCol, "Grid.Column"));

            // 左列が論理 GroupBox に整理されていること
            Assert.Contains(leftCol, XamlTestHelper.FindByName(main, "controllerSettingsGroupBox").Ancestors());
            Assert.Contains(leftCol, XamlTestHelper.FindByName(main, "appBehaviorSettingsGroupBox").Ancestors());
            Assert.Contains(leftCol, XamlTestHelper.FindByName(main, "appearanceUpdatesSettingsGroupBox").Ancestors());

            // OSC と UDP が右列に配置されていること
            Assert.Contains(rightCol, XamlTestHelper.FindByName(main, "oscSettingsGroupBox").Ancestors());
            Assert.Contains(rightCol, XamlTestHelper.FindByName(main, "udpSettingsGroupBox").Ancestors());
            Assert.Contains(rightCol, XamlTestHelper.FindByName(main, "advancedSettingsGroupBox").Ancestors());

            // Utils は 1 項目 1 行の縦積みであること
            XElement utilsPanel = XamlTestHelper.FindByName(main, "utilsLinksPanel");
            Assert.Equal("StackPanel", utilsPanel.Name.LocalName);
            Assert.Equal("Vertical", XamlTestHelper.Attr(utilsPanel, "Orientation"));

            // 必須の名前付きコントロールがすべて維持されていること
            foreach (string requiredName in new[]
            {
                "hideDS4ContCk", "hideXboxContCk", "swipeTouchCk", "runAtStartCk", "runAsGroupBox",
                "useIconChoiceCom", "appThemeCom", "checkEveryOptionsStack", "useOscServerCk",
                "oscPortNum", "useOscSenderCk", "useUdpServerCk", "updPortNum", "languagePackControl",
                "customSteamCk", "customSteamTxt", "fakeExeNameTxt", "fakeExeNameExplainBtn",
                "ProcessPriorityComboBox", "logMaxArchiveFilesUpDown", "logMinLevelComboBox",
                "deviceOptionSettingsBtn",
            })
            {
                Assert.NotNull(XamlTestHelper.FindByName(main, requiredName));
            }
        }

        [Theory]
        [InlineData("DS4Windows/UI/MainWindow.xaml", 10)]
        [InlineData("DS4Windows/UI/AutoProfiles.xaml", 9)]
        [InlineData("DS4Windows/UI/LightbarSettingsPanel.xaml", 8)]
        [InlineData("DS4Windows/UI/GeneralSettingsPanel.xaml", 5)]
        [InlineData("DS4Windows/UI/StickSideSettingsView.xaml", 6)]
        [InlineData("DS4Windows/UI/AssignmentEditor.xaml", 4)]
        [InlineData("DS4Windows/UI/BindingWindow.xaml", 6)]
        [InlineData("DS4Windows/UI/WindowTargetEditor.xaml", 2)]
        [InlineData("DS4Windows/UI/LanguagePackControl.xaml", 1)]
        public void MainForms_BindLabelsToInputControlsViaTarget(string xamlPath, int minTargets)
        {
            XDocument doc = XamlTestHelper.Load(xamlPath);
            if (doc == null) return;

            int count = doc.Descendants()
                .Where(e => e.Name.LocalName == "Label")
                .Count(e => !string.IsNullOrWhiteSpace(XamlTestHelper.Attr(e, "Target")));

            Assert.True(count >= minTargets, $"{xamlPath} の Label Target 紐付け数が不足: 実測 {count} < 期待 {minTargets}");
        }
    }
}
