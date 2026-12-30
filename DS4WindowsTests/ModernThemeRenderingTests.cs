#nullable enable
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using DS4Windows.UI.Converters;
using Xceed.Wpf.Toolkit;
using Xceed.Wpf.Toolkit.Chromes;
using Xunit;

namespace DS4WindowsTests
{
    public class ModernThemeRenderingTests
    {
        private static readonly Type[] ExpectedBasicControlTypes =
        {
            typeof(Window),
            typeof(Label),
            typeof(TextBlock),
            typeof(Hyperlink),
            typeof(Button),
            typeof(RepeatButton),
            typeof(ToggleButton),
            typeof(CheckBox),
            typeof(RadioButton),
            typeof(TextBox),
            typeof(PasswordBox),
            typeof(System.Windows.Controls.RichTextBox),
            typeof(Slider),
            typeof(ProgressBar),
            typeof(Separator),
            typeof(GroupBox),
            typeof(Expander),
            typeof(ToolTip),
            typeof(ScrollBar),
            typeof(ScrollViewer),
        };

        private static readonly Type[] ExpectedFocusableControlTypes =
        {
            typeof(Button),
            typeof(RepeatButton),
            typeof(ToggleButton),
            typeof(CheckBox),
            typeof(RadioButton),
            typeof(Slider),
        };

        [Theory]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void ModernThemes_DefineAndApplyBasicControlStyles(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);

                foreach (Type controlType in ExpectedBasicControlTypes)
                {
                    Assert.True(dict.Contains(controlType), $"{theme} に {controlType.Name} の暗黙スタイルがない");
                    Assert.IsType<Style>(dict[controlType]);
                }

                Control[] controls =
                {
                    new Label { Content = "Label" },
                    new Button { Content = "Button" },
                    new RepeatButton { Content = "Repeat" },
                    new ToggleButton { Content = "Toggle" },
                    new CheckBox { Content = "Check" },
                    new RadioButton { Content = "Radio" },
                    new TextBox { Text = "Text" },
                    new PasswordBox(),
                    new System.Windows.Controls.RichTextBox(),
                    new Slider { Orientation = Orientation.Horizontal },
                    new Slider { Orientation = Orientation.Vertical },
                    new ProgressBar { Value = 50 },
                    new Separator(),
                    new GroupBox { Header = "Group", Content = "Body" },
                    new Expander { Header = "Expand", Content = "Body" },
                    new ToolTip { Content = "Tip" },
                    new ScrollBar { Orientation = Orientation.Vertical },
                    new ScrollBar { Orientation = Orientation.Horizontal },
                    new ScrollViewer { Content = new Border() },
                };

                foreach (Control control in controls)
                {
                    control.Resources.MergedDictionaries.Add(dict);
                    control.Style = (Style)dict[control.GetType()];
                    control.ApplyTemplate();
                }
            });
        }

        [Theory]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void ModernThemes_FocusableControls_HaveNonNullFocusVisualStyle(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);

                foreach (Type controlType in ExpectedFocusableControlTypes)
                {
                    Assert.True(dict.Contains(controlType), $"{theme} に {controlType.Name} の暗黙スタイルがない");
                    Style style = Assert.IsType<Style>(dict[controlType]);
                    Setter? focusSetter = FindSetter(style, FrameworkElement.FocusVisualStyleProperty);
                    Assert.NotNull(focusSetter);
                    Assert.NotNull(focusSetter!.Value);
                }
            });
        }

        private static readonly Type[] ExpectedCompositeAndXceedControlTypes =
        {
            typeof(TabControl),
            typeof(TabItem),
            typeof(ComboBox),
            typeof(ComboBoxItem),
            typeof(ListBox),
            typeof(ListBoxItem),
            typeof(ListView),
            typeof(ListViewItem),
            typeof(GridViewColumnHeader),
            typeof(ContextMenu),
            typeof(Menu),
            typeof(MenuItem),
            typeof(ToolBar),
            typeof(Thumb),
            typeof(WatermarkTextBox),
            typeof(ButtonSpinner),
            typeof(ButtonChrome),
            typeof(SplitButton),
            typeof(IntegerUpDown),
            typeof(DoubleUpDown),
            typeof(DecimalUpDown),
            typeof(SByteUpDown),
            typeof(UIntegerUpDown),
            typeof(ColorCanvas),
            typeof(ColorPicker),
        };

        private static readonly object[] ExpectedExplicitCompositeStyleKeys =
        {
            GridView.GridViewScrollViewerStyleKey,
            MenuItem.SeparatorStyleKey,
        };

        [Theory]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void ModernThemes_DefineAndApplyCompositeAndXceedControlStyles(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);

                foreach (Type controlType in ExpectedCompositeAndXceedControlTypes)
                {
                    Assert.True(dict.Contains(controlType), $"{theme} に {controlType.Name} の暗黙スタイルがない");
                    Assert.IsType<Style>(dict[controlType]);
                }

                foreach (object styleKey in ExpectedExplicitCompositeStyleKeys)
                {
                    Assert.True(dict.Contains(styleKey), $"{theme} に {styleKey} の明示スタイルがない");
                    Assert.IsType<Style>(dict[styleKey]);
                }

                Control[] controls =
                {
                    new TabControl(),
                    new TabItem { Header = "Tab" },
                    new ComboBox(),
                    new ComboBoxItem { Content = "Item" },
                    new ListBox(),
                    new ListBoxItem { Content = "Item" },
                    new ListView(),
                    new ListViewItem { Content = "Item" },
                    new GridViewColumnHeader { Content = "Header" },
                    new ContextMenu(),
                    new Menu(),
                    new MenuItem { Header = "Action" },
                    new ToolBar(),
                    new Thumb(),
                    new WatermarkTextBox { Watermark = "Placeholder" },
                    new ButtonSpinner(),
                    new ButtonChrome { Content = "Chrome" },
                    new SplitButton { Content = "Split" },
                    new IntegerUpDown { Value = 10 },
                    new DoubleUpDown { Value = 1.5 },
                    new DecimalUpDown { Value = 2.5m },
                    new SByteUpDown { Value = 3 },
                    new UIntegerUpDown { Value = 4u },
                    new ColorCanvas(),
                    new ColorPicker(),
                };

                foreach (Control control in controls)
                {
                    control.Resources.MergedDictionaries.Add(dict);
                    control.Style = (Style)dict[control.GetType()];
                    control.ApplyTemplate();
                }

                var gridScrollViewer = new ScrollViewer { Content = new Border() };
                gridScrollViewer.Resources.MergedDictionaries.Add(dict);
                gridScrollViewer.Style = (Style)dict[GridView.GridViewScrollViewerStyleKey];
                gridScrollViewer.ApplyTemplate();

                var menuSeparator = new Separator();
                menuSeparator.Resources.MergedDictionaries.Add(dict);
                menuSeparator.Style = (Style)dict[MenuItem.SeparatorStyleKey];
                menuSeparator.ApplyTemplate();
            });
        }

        [Theory]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void ModernThemes_UpDownWithNumberInputStyle_RetainsMinWidthAndSpinnerTemplate(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);

                Assert.True(dict.Contains("NumberInputSmall"), $"{theme} に NumberInputSmall スタイルがない");
                Assert.True(dict.Contains(typeof(ButtonSpinner)), $"{theme} に ButtonSpinner の暗黙スタイルがない");
                Assert.True(dict.Contains(typeof(WatermarkTextBox)), $"{theme} に WatermarkTextBox の暗黙スタイルがない");

                var upDown = new IntegerUpDown { Value = 42 };
                upDown.Resources.MergedDictionaries.Add(dict);
                upDown.Style = (Style)dict["NumberInputSmall"];

                Assert.Equal(50d, upDown.MinWidth);
                Assert.Same(dict["ControlBrush"], upDown.Background);
                Assert.Same(dict["ForegroundBrush"], upDown.Foreground);
                upDown.ApplyTemplate();
            });
        }

        [Theory]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void ModernThemes_WindowStyle_DoesNotForceDisplayTextFormattingMode(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);
                Style windowStyle = Assert.IsType<Style>(dict["WindowStyle"]);
                Setter? formattingSetter = FindSetter(windowStyle, System.Windows.Media.TextOptions.TextFormattingModeProperty);
                Assert.Null(formattingSetter);
            });
        }

        [Theory]
        [InlineData(12.0, 2.0, 24.0)]
        [InlineData(12.0, 1.5, 18.0)]
        [InlineData(16.0, 2.0, 32.0)]
        [InlineData(16.0, 1.25, 20.0)]
        [InlineData(16.0, 0.85, 13.6)]
        public void ScaledMessageFontSize_ComputesProportionalSizes(double baseSize, double factor, double expected)
        {
            Assert.Equal(expected, ScaledMessageFontSizeExtension.Compute(baseSize, factor));
        }

        [Theory]
        [InlineData("DefaultTheme")]
        [InlineData("DarkTheme")]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void DocumentStyleGithubLike_UsesSystemMessageFontAndSize(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);
                Style docStyle = Assert.IsType<Style>(dict["DocumentStyleGithubLike"]);
                var doc = new FlowDocument { Style = docStyle };

                Assert.Equal(SystemFonts.MessageFontFamily, doc.FontFamily);
                Assert.Equal(SystemFonts.MessageFontSize, doc.FontSize);
            });
        }

        [Fact]
        public void LightAndModernLight_AlignControllerAndBindingCanvasBackgrounds()
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary light = LoadThemeDictionary("DefaultTheme");
                SolidColorBrush lightCtrl = Assert.IsType<SolidColorBrush>(light["ControllerCanvasBackground"]);
                SolidColorBrush lightWin = Assert.IsType<SolidColorBrush>(light["BindingWindowBackground"]);
                Assert.Equal(SystemColors.WindowColor, lightCtrl.Color);
                Assert.Equal(SystemColors.WindowColor, lightWin.Color);

                ResourceDictionary modernLight = LoadThemeDictionary("ModernLightTheme");
                SolidColorBrush mlCtrl = Assert.IsType<SolidColorBrush>(modernLight["ControllerCanvasBackground"]);
                SolidColorBrush mlCanvas = Assert.IsType<SolidColorBrush>(modernLight["BindingCanvasBackground"]);
                SolidColorBrush mlWin = Assert.IsType<SolidColorBrush>(modernLight["BindingWindowBackground"]);
                Assert.Equal(mlCanvas.Color, mlCtrl.Color);
                Assert.Equal(mlCanvas.Color, mlWin.Color);

                ResourceDictionary modernDark = LoadThemeDictionary("ModernDarkTheme");
                SolidColorBrush mdBg = Assert.IsType<SolidColorBrush>(modernDark["BackgroundBrush"]);
                SolidColorBrush mdWin = Assert.IsType<SolidColorBrush>(modernDark["BindingWindowBackground"]);
                Assert.Equal(mdBg.Color, mdWin.Color);
            });
        }

        [Theory]
        [InlineData("DefaultTheme")]
        [InlineData("DarkTheme")]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void LabelWithExplicitForeground_IsNotClobberedByImplicitTextBlockStyle(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);
                var win = new Window
                {
                    Width = 300,
                    Height = 200,
                    Left = -20000,
                    Top = -20000,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                    WindowStyle = WindowStyle.None
                };
                win.Resources.MergedDictionaries.Add(dict);
                win.Style = (Style)dict["WindowStyle"];

                var highlightLabel = new Label
                {
                    Content = "Dpad Up",
                    Background = (Brush)dict["KeyHighlight.Background"],
                    Foreground = (Brush)dict["KeyHighlight.Foreground"]
                };
                var warningLabel = new Label
                {
                    Content = "Warning",
                    Foreground = (Brush)dict["WarningBrush"]
                };
                var normalText = new TextBlock { Text = "Normal" };
                var panel = new StackPanel();
                panel.Children.Add(highlightLabel);
                panel.Children.Add(warningLabel);
                panel.Children.Add(normalText);
                win.Content = panel;

                win.Show();
                try
                {
                    win.UpdateLayout();

                    TextBlock highlightInner = Assert.IsAssignableFrom<TextBlock>(FindFirstVisualChild<TextBlock>(highlightLabel));
                    TextBlock warningInner = Assert.IsAssignableFrom<TextBlock>(FindFirstVisualChild<TextBlock>(warningLabel));

                    SolidColorBrush expectedHighlight = Assert.IsType<SolidColorBrush>(dict["KeyHighlight.Foreground"]);
                    SolidColorBrush expectedWarning = Assert.IsType<SolidColorBrush>(dict["WarningBrush"]);
                    SolidColorBrush expectedNormal = Assert.IsType<SolidColorBrush>(dict["ForegroundBrush"]);

                    Assert.Equal(expectedHighlight.Color, Assert.IsType<SolidColorBrush>(highlightInner.Foreground).Color);
                    Assert.Equal(expectedWarning.Color, Assert.IsType<SolidColorBrush>(warningInner.Foreground).Color);
                    Assert.Equal(expectedNormal.Color, Assert.IsType<SolidColorBrush>(normalText.Foreground).Color);
                }
                finally
                {
                    win.Close();
                }
            });
        }

        [Theory]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void Slider_Template_PreservesExplicitBackground(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);

                var hSlider = new Slider { Orientation = Orientation.Horizontal, Background = Brushes.Red };
                hSlider.Resources.MergedDictionaries.Add(dict);
                hSlider.Style = (Style)dict[typeof(Slider)];
                hSlider.ApplyTemplate();

                Border hRoot = Assert.IsType<Border>(hSlider.Template.FindName("SliderRootBorder", hSlider));
                Assert.Same(Brushes.Red, hRoot.Background);

                var vSlider = new Slider { Orientation = Orientation.Vertical, Background = Brushes.Blue };
                vSlider.Resources.MergedDictionaries.Add(dict);
                vSlider.Style = (Style)dict[typeof(Slider)];
                vSlider.ApplyTemplate();

                Border vRoot = Assert.IsType<Border>(vSlider.Template.FindName("SliderRootBorder", vSlider));
                Assert.Same(Brushes.Blue, vRoot.Background);
            });
        }

        [Fact]
        public void TabControl_CollapsedHeadersHideBottomBorder_AndVisibleHeadersKeepBorder()
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary("ModernLightTheme");
                var win = new Window
                {
                    Width = 400,
                    Height = 300,
                    Left = -20000,
                    Top = -20000,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                    WindowStyle = WindowStyle.None
                };
                win.Resources.MergedDictionaries.Add(dict);

                var collapsedTabs = new TabControl();
                collapsedTabs.Items.Add(new TabItem { Header = "Normal", Visibility = Visibility.Collapsed, Content = new TextBlock { Text = "Body" } });
                collapsedTabs.SelectedIndex = 0;

                var visibleTabs = new TabControl();
                visibleTabs.Items.Add(new TabItem { Header = "Tab1", Content = new TextBlock { Text = "Body1" } });
                visibleTabs.SelectedIndex = 0;

                var stack = new StackPanel();
                stack.Children.Add(collapsedTabs);
                stack.Children.Add(visibleTabs);
                win.Content = stack;

                win.Show();
                try
                {
                    win.UpdateLayout();

                    Border collapsedHeader = Assert.IsType<Border>(collapsedTabs.Template.FindName("HeaderBorder", collapsedTabs));
                    Assert.Equal(new Thickness(0), collapsedHeader.BorderThickness);
                    Assert.Equal(0d, collapsedHeader.ActualHeight);

                    Border visibleHeader = Assert.IsType<Border>(visibleTabs.Template.FindName("HeaderBorder", visibleTabs));
                    Assert.True(visibleHeader.ActualHeight > 0);
                    Assert.Equal(1d, visibleHeader.BorderThickness.Bottom);
                }
                finally
                {
                    win.Close();
                }
            });
        }

        [Theory]
        [InlineData("DefaultTheme")]
        [InlineData("DarkTheme")]
        [InlineData("ModernLightTheme")]
        [InlineData("ModernDarkTheme")]
        public void AllThemes_DefinePrimaryDestructiveSwatchAndValidationStyles(string theme)
        {
            WpfPanelTestRunner.Run(() =>
            {
                ResourceDictionary dict = LoadThemeDictionary(theme);

                Style primaryStyle = Assert.IsType<Style>(dict["PrimaryButtonStyle"]);
                Style destructiveStyle = Assert.IsType<Style>(dict["DestructiveButtonStyle"]);
                Style swatchStyle = Assert.IsType<Style>(dict["ColorSwatchButtonStyle"]);
                ControlTemplate errorTemplate = Assert.IsType<ControlTemplate>(dict["ModernValidationErrorTemplate"]);

                var primaryBtn = new Button { Content = "Save" };
                primaryBtn.Resources.MergedDictionaries.Add(dict);
                primaryBtn.Style = primaryStyle;
                primaryBtn.ApplyTemplate();
                Assert.Same(dict["AccentBrush"], primaryBtn.Background);
                Assert.Same(dict["Modern.Text.OnAccent"], primaryBtn.Foreground);

                var destructiveBtn = new Button { Content = "Delete" };
                destructiveBtn.Resources.MergedDictionaries.Add(dict);
                destructiveBtn.Style = destructiveStyle;
                destructiveBtn.ApplyTemplate();
                Assert.Same(dict["SecondaryBrush"], destructiveBtn.Background);
                Assert.Same(dict["ForegroundBrush"], destructiveBtn.Foreground);
                Assert.Contains(destructiveStyle.Triggers, t =>
                    t is Trigger tr && tr.Property == UIElement.IsMouseOverProperty && Equals(tr.Value, true)
                    && tr.Setters.OfType<Setter>().Any(s => s.Property == Control.ForegroundProperty));

                var swatchBtn = new Button { Background = Brushes.DeepSkyBlue };
                swatchBtn.Resources.MergedDictionaries.Add(dict);
                swatchBtn.Style = swatchStyle;
                swatchBtn.ApplyTemplate();
                Border swatchBorder = Assert.IsType<Border>(swatchBtn.Template.FindName("swatchBorder", swatchBtn));
                Assert.Same(Brushes.DeepSkyBlue, swatchBorder.Background);

                Type[] validatedTypes =
                {
                    typeof(Button),
                    typeof(CheckBox),
                    typeof(TextBox),
                    typeof(PasswordBox),
                    typeof(ComboBox),
                    typeof(ListView),
                    typeof(IntegerUpDown),
                    typeof(DoubleUpDown),
                    typeof(DecimalUpDown),
                    typeof(SByteUpDown),
                    typeof(UIntegerUpDown),
                };

                foreach (Type controlType in validatedTypes)
                {
                    Style controlStyle = Assert.IsType<Style>(dict[controlType]);
                    Setter? errorSetter = FindSetter(controlStyle, Validation.ErrorTemplateProperty);
                    Assert.NotNull(errorSetter);
                    Assert.Same(errorTemplate, errorSetter!.Value);
                }
            });
        }

        private static T? FindFirstVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match)
                {
                    return match;
                }

                T? nested = FindFirstVisualChild<T>(child);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static ResourceDictionary LoadThemeDictionary(string theme)
        {
            var uri = new Uri($"/DS4Windows;component/UI/Themes/{theme}.xaml", UriKind.Relative);
            return (ResourceDictionary)Application.LoadComponent(uri);
        }

        private static Setter? FindSetter(Style style, DependencyProperty property)
        {
            for (Style? current = style; current != null; current = current.BasedOn)
            {
                foreach (SetterBase setterBase in current.Setters)
                {
                    if (setterBase is Setter setter && setter.Property == property)
                    {
                        return setter;
                    }
                }
            }

            return null;
        }
    }
}
