#nullable enable
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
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
            typeof(RichTextBox),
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
                    new RichTextBox(),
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
