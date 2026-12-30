#nullable enable
using System;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using DS4Windows.UI;
using DS4Windows.UI.Abstractions;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// ProfileEditor の既存プロファイル名バッジ、未保存変更（*）インジケーター、
    /// および適用完了ステータス表示の挙動を検証する。
    /// </summary>
    [Collection(SharedHostStateCollection.Name)]
    public class ProfileEditorFeedbackTests
    {
        [Fact]
        public void ProfileEditorXaml_DefinesReadOnlyNameBadgeDirtyMarkerAndApplyStatus()
        {
            XDocument doc = XamlTestHelper.Load("DS4Windows/UI/ProfileEditor.xaml");
            if (doc == null) return;

            Assert.NotNull(XamlTestHelper.FindByName(doc, "profileNameBadge"));
            Assert.NotNull(XamlTestHelper.FindByName(doc, "profileNameBadgeText"));

            XElement dirty = XamlTestHelper.FindByName(doc, "dirtyIndicatorText");
            Assert.Equal("*", XamlTestHelper.Attr(dirty, "Text"));
            Assert.Equal("{lex:Loc ProfileEditor_UnsavedTooltip}", XamlTestHelper.Attr(dirty, "ToolTip"));

            XElement applied = XamlTestHelper.FindByName(doc, "applyStatusText");
            Assert.Equal("{lex:Loc ProfileEditor_AppliedStatus}", XamlTestHelper.Attr(applied, "Text"));
        }

        [Fact]
        public void ProfileEditor_SwitchesNameBadgeTracksDirtyAndShowsApplyFeedback()
        {
            WpfPanelTestRunner.Run(() =>
            {
                var themeUri = new Uri("/DS4Windows;component/UI/Themes/ModernLightTheme.xaml", UriKind.Relative);
                var themeDict = (ResourceDictionary)Application.LoadComponent(themeUri);
                var appHelpers = new ResourceDictionary
                {
                    ["NoBGHoverBtn"] = new Style(typeof(Button)),
                };
                var merged = Application.Current!.Resources.MergedDictionaries;
                merged.Add(themeDict);
                merged.Add(appHelpers);
                try
                {
                    IEditorWindowFactory factory = TestHost.GetService<IEditorWindowFactory>();
                    ProfileEditor editor = factory.CreateProfileEditor(ProfileEditor.NoTargetDevice);

                    var nameTxt = Assert.IsType<TextBox>(editor.FindName("profileNameTxt"));
                    var badge = Assert.IsType<Border>(editor.FindName("profileNameBadge"));
                    var badgeText = Assert.IsType<TextBlock>(editor.FindName("profileNameBadgeText"));
                    var dirtyIndicator = Assert.IsType<TextBlock>(editor.FindName("dirtyIndicatorText"));
                    var applyStatus = Assert.IsType<TextBlock>(editor.FindName("applyStatusText"));
                    var keepSizeCk = Assert.IsType<CheckBox>(editor.FindName("keepSizeCheckBox"));
                    var sidebarTabs = Assert.IsType<TabControl>(editor.FindName("sidebarTabControl"));

                    var win = new Window
                    {
                        Width = 1000,
                        Height = 650,
                        Left = -20000,
                        Top = -20000,
                        ShowInTaskbar = false,
                        ShowActivated = false,
                        WindowStyle = WindowStyle.None,
                        Content = editor,
                    };
                    win.Show();
                    try
                    {
                        win.UpdateLayout();

                        // 既存プロファイル表示: 高コントラスト読み取り専用バッジを出し、入力欄を隠す
                        editor.ApplyProfileNameHeader("SampleProfile", isExistingProfile: true);
                        editor.SetDirty(false);
                        Assert.Equal(Visibility.Collapsed, nameTxt.Visibility);
                        Assert.Equal(Visibility.Visible, badge.Visibility);
                        Assert.Equal("SampleProfile", badgeText.Text);
                        Assert.False(editor.IsDirty);
                        Assert.Equal(Visibility.Collapsed, dirtyIndicator.Visibility);

                        // ウィンドウサイズ保持チェックやタブ切替・非フォーカスのバインディング更新では未保存扱いにならない
                        keepSizeCk.IsChecked = true;
                        sidebarTabs.SelectedIndex = 1;
                        nameTxt.Text = "ProgrammaticUpdate";
                        Assert.False(editor.IsDirty);
                        Assert.Equal(Visibility.Collapsed, dirtyIndicator.Visibility);

                        // 新規作成表示: 編集可能なテキスト欄を出し、バッジを隠す
                        editor.ApplyProfileNameHeader(string.Empty, isExistingProfile: false);
                        editor.SetDirty(false);
                        Assert.Equal(Visibility.Visible, nameTxt.Visibility);
                        Assert.True(nameTxt.IsEnabled);
                        Assert.Equal(Visibility.Collapsed, badge.Visibility);

                        // ユーザー操作による入力変更（フォーカス中）で未保存インジケーターが点灯する
                        nameTxt.Focus();
                        System.Windows.Input.Keyboard.Focus(nameTxt);
                        nameTxt.Text = "NewProfile";
                        Assert.True(editor.IsDirty);
                        Assert.Equal(Visibility.Visible, dirtyIndicator.Visibility);

                        // 適用成功時のクリアと一時ステータス表示、再編集時の自動クリア
                        editor.SetDirty(false);
                        editor.ShowApplyStatus();
                        Assert.False(editor.IsDirty);
                        Assert.Equal(Visibility.Collapsed, dirtyIndicator.Visibility);
                        Assert.Equal(Visibility.Visible, applyStatus.Visibility);

                        editor.SetDirty(true);
                        Assert.True(editor.IsDirty);
                        Assert.Equal(Visibility.Visible, dirtyIndicator.Visibility);
                        Assert.Equal(Visibility.Collapsed, applyStatus.Visibility);

                        // タイマー・イベントの後始末
                        editor.Close();
                    }
                    finally
                    {
                        win.Close();
                    }
                }
                finally
                {
                    merged.Remove(appHelpers);
                    merged.Remove(themeDict);
                }
            });
        }
    }
}
