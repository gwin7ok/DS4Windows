#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using DS4Windows.Core.Profiles;
using DS4Windows.Input;
using DS4Windows.Processing.Abstractions;
using DS4Windows.UI;
using DS4Windows.UI.Converters;
using DS4Windows.UI.ViewModels;
using Xunit;

namespace DS4WindowsTests
{
    public class ThemeHardcodeAndLiveSwitchTests
    {
        [Fact]
        public void ScreenXamls_DoNotContainLegacyThemeHardcodeMistakes()
        {
            string langXaml = SourceText.Read("DS4Windows/UI/LanguageSelectDialog.xaml") ?? string.Empty;
            Assert.NotEmpty(langXaml);
            Assert.DoesNotContain("SystemControlForegroundBaseMediumBrush", langXaml, StringComparison.Ordinal);
            Assert.Contains("{DynamicResource BorderBrush}", langXaml, StringComparison.Ordinal);

            string changelogXaml = SourceText.Read("DS4Windows/UI/ChangelogWindow.xaml") ?? string.Empty;
            Assert.NotEmpty(changelogXaml);
            Assert.Contains("MarkdownStyle=\"{DynamicResource DocumentStyleGithubLike}\"", changelogXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("StaticResource DocumentStyleGithubLike", changelogXaml, StringComparison.Ordinal);

            string updaterXaml = SourceText.Read("DS4Windows/UI/UpdaterWindow.xaml") ?? string.Empty;
            Assert.NotEmpty(updaterXaml);
            Assert.Contains("MarkdownStyle=\"{DynamicResource DocumentStyleGithubLike}\"", updaterXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("StaticResource DocumentStyleGithubLike", updaterXaml, StringComparison.Ordinal);

            string mainWindowXaml = SourceText.Read("DS4Windows/UI/MainWindow.xaml") ?? string.Empty;
            Assert.NotEmpty(mainWindowXaml);
            int hidHideLineStart = mainWindowXaml.IndexOf("x:Name=\"hideXboxHidHideMissingText\"", StringComparison.Ordinal);
            Assert.True(hidHideLineStart >= 0, "MainWindow.xaml に hideXboxHidHideMissingText が見つからない");
            int hidHideLineEnd = mainWindowXaml.IndexOf('\n', hidHideLineStart);
            string hidHideLine = hidHideLineEnd >= 0
                ? mainWindowXaml.Substring(hidHideLineStart, hidHideLineEnd - hidHideLineStart)
                : mainWindowXaml.Substring(hidHideLineStart);
            Assert.DoesNotContain("Foreground=\"Red\"", hidHideLine, StringComparison.Ordinal);
            Assert.Contains("{DynamicResource WarningBrush}", hidHideLine, StringComparison.Ordinal);

            int lastMsgStart = mainWindowXaml.IndexOf("<Label x:Name=\"lastMsgLb\"", StringComparison.Ordinal);
            Assert.True(lastMsgStart >= 0, "MainWindow.xaml に lastMsgLb が見つからない");
            int lastMsgEnd = mainWindowXaml.IndexOf("</Label>", lastMsgStart, StringComparison.Ordinal);
            Assert.True(lastMsgEnd > lastMsgStart, "MainWindow.xaml の lastMsgLb に閉じタグ </Label> が見つからない");
            string lastMsgBlock = mainWindowXaml.Substring(lastMsgStart, lastMsgEnd - lastMsgStart);
            Assert.DoesNotContain("Foreground=\"{Binding Color}\"", lastMsgBlock, StringComparison.Ordinal);
            Assert.Contains("WarningBrush", lastMsgBlock, StringComparison.Ordinal);
            Assert.Contains("ForegroundBrush", lastMsgBlock, StringComparison.Ordinal);
            Assert.Contains("escapeAccessConvert", lastMsgBlock, StringComparison.Ordinal);

            string profileEditorXaml = SourceText.Read("DS4Windows/UI/ProfileEditor.xaml") ?? string.Empty;
            Assert.NotEmpty(profileEditorXaml);
            Assert.DoesNotContain("SystemColors.ControlColorKey", profileEditorXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("Value=\"Gray\"", profileEditorXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("Foreground=\"WhiteSmoke\"", profileEditorXaml, StringComparison.Ordinal);
            Assert.Contains("Canvas.Right=\"0\"", profileEditorXaml, StringComparison.Ordinal);

            string bindingWindowXaml = SourceText.Read("DS4Windows/UI/BindingWindow.xaml") ?? string.Empty;
            Assert.NotEmpty(bindingWindowXaml);
            Assert.Contains("{DynamicResource BindingWindowBackground}", bindingWindowXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("Foreground=\"{x:Null}\"", bindingWindowXaml, StringComparison.Ordinal);

            int highlightLbStart = bindingWindowXaml.IndexOf("x:Name=\"highlightLb\"", StringComparison.Ordinal);
            Assert.True(highlightLbStart >= 0, "BindingWindow.xaml に highlightLb が見つからない");
            int highlightLbEnd = bindingWindowXaml.IndexOf("/>", highlightLbStart, StringComparison.Ordinal);
            string highlightLbBlock = bindingWindowXaml.Substring(highlightLbStart, highlightLbEnd - highlightLbStart);
            Assert.DoesNotContain("IsEnabled=\"False\"", highlightLbBlock, StringComparison.Ordinal);
        }

        [Fact]
        public void EscapeAccessKeysConverter_EscapesUnderscores_AndHandlesNull()
        {
            var converter = new EscapeAccessKeysConverter();
            Assert.Equal("原神DS4__for__gwin", converter.Convert("原神DS4_for_gwin", typeof(string), null, CultureInfo.InvariantCulture));
            Assert.Equal(string.Empty, converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void ControllerReadingsControl_RefreshThemeColors_SyncsForegroundToActiveTheme()
        {
            WpfPanelTestRunner.Run(() =>
            {
                var control = new ControllerReadingsControl();
                var darkTheme = (ResourceDictionary)Application.LoadComponent(
                    new Uri("/DS4Windows;component/UI/Themes/ModernDarkTheme.xaml", UriKind.Relative));

                control.Resources.MergedDictionaries.Add(darkTheme);
                control.RefreshThemeColors();

                Color expectedDarkFg = Color.FromArgb(0xFF, 0xE6, 0xE9, 0xF0);
                SolidColorBrush themeForeground = Assert.IsType<SolidColorBrush>(darkTheme["ForegroundBrush"]);
                Assert.Equal(expectedDarkFg, themeForeground.Color);

                SolidColorBrush delayBrush = Assert.IsType<SolidColorBrush>(control.FindName("inpuDelayForeBrush"));
                SolidColorBrush l2Brush = Assert.IsType<SolidColorBrush>(control.FindName("l2ValLbBrush"));
                SolidColorBrush r2Brush = Assert.IsType<SolidColorBrush>(control.FindName("r2ValLbBrush"));

                Assert.Equal(expectedDarkFg, delayBrush.Color);
                Assert.Equal(expectedDarkFg, l2Brush.Color);
                Assert.Equal(expectedDarkFg, r2Brush.Color);
            });
        }

        [Fact]
        public void CompositeDeviceModel_AndControllerListViewModel_RefreshThemeIcons_RaisesIconPropertyChanged()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "ThemeLiveSwitch_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(tempDir, "Profiles"));
            try
            {
                var profileList = new ProfileList(new TempPathService(tempDir));
                var (view, state) = BatteryRefreshTests.FakeView.Create();
                var slots = new StubControllerSlotQuery(new ControllerSlotEntry(0, view));
                var lifecycle = new StubServiceLifecycle();

                using (var listViewModel = new ControllerListViewModel(
                    slots,
                    lifecycle,
                    profileList,
                    TestRepositoryFactory.CreateProfileSettingsService(),
                    TestRepositoryFactory.CreateProfileRepository(),
                    TestRepositoryFactory.CreateAppSettingsService(),
                    new ImmediateUiDispatcher()))
                {
                    CompositeDeviceModel model = Assert.Single(listViewModel.ControllerCol);

                    var directChanges = new List<string?>();
                    model.PropertyChanged += (_, e) => directChanges.Add(e.PropertyName);
                    model.NotifyThemeChanged();

                    Assert.Contains(nameof(CompositeDeviceModel.StatusSource), directChanges);
                    Assert.Contains(nameof(CompositeDeviceModel.ExclusiveSource), directChanges);

                    directChanges.Clear();
                    listViewModel.RefreshThemeIcons();

                    Assert.Contains(nameof(CompositeDeviceModel.StatusSource), directChanges);
                    Assert.Contains(nameof(CompositeDeviceModel.ExclusiveSource), directChanges);
                }

                state.Raise("Removal");
            }
            finally
            {
                try
                {
                    Directory.Delete(tempDir, true);
                }
                catch (IOException)
                {
                    // 一時ディレクトリの削除失敗は無視する
                }
            }
        }

        private sealed class StubControllerSlotQuery : IControllerSlotQuery
        {
            private readonly IReadOnlyList<ControllerSlotEntry> _entries;

            public StubControllerSlotQuery(params ControllerSlotEntry[] entries)
            {
                _entries = entries;
            }

            public int SlotCount => _entries.Count;

            public IControllerSlotView? GetSlot(int slot) => slot >= 0 && slot < _entries.Count ? _entries[slot].View : null;

            public IReadOnlyList<ControllerSlotEntry>? Snapshot() => _entries;

            public event EventHandler<ControllerSlotChangedEventArgs> SlotChanged { add { } remove { } }
        }

        private sealed class StubServiceLifecycle : IServiceLifecycle
        {
            public bool Running { get; set; }
            public bool LoopControllers { get; set; }
            public bool InServiceTask { get; set; }
            public int ActiveControllers { get; set; }
            public bool Suspending { get; set; }
            public event EventHandler ServiceStarted { add { } remove { } }
            public event EventHandler PreServiceStop { add { } remove { } }
            public event EventHandler ServiceStopped { add { } remove { } }
            public event EventHandler RunningChanged { add { } remove { } }
            public event Action<InputDeviceCore, int> HotplugController { add { } remove { } }
            public bool Start(bool showlog = true) => false;
            public bool Stop(bool showlog = true, bool immediateUnplug = false) => false;
            public bool HotPlug() => false;
            public void PrepareAbort() { }
        }
    }
}
