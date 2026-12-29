#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DS4Windows.UI;
using MdXaml;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// R-6（Release-Backlog.md）: マウスホイールを、Windows の「1 画面ずつ」の設定に合わせる。
    /// ノッチ数の計算（端数の持ち越し）と、ScrollViewer・FlowDocumentScrollViewer（MarkdownScrollViewer）・
    /// TextBoxBase（RichTextBox／TextBox）で 1 画面送りになることを守る。
    /// </summary>
    public class R6PageScrollWheelTests
    {
        [Theory]
        [InlineData(120, 0, 1, 0)]
        [InlineData(-120, 0, -1, 0)]
        [InlineData(240, 0, 2, 0)]
        [InlineData(60, 0, 0, 60)]        // 細かい値は、たまるまで進まない
        [InlineData(60, 60, 1, 0)]        // 2 回で 1 ノッチ
        [InlineData(-60, -60, -1, 0)]
        [InlineData(-120, 60, -1, 0)]     // 向きが変わったら、端数を捨てる
        [InlineData(0, 30, 0, 30)]
        public void TheNotches_AreCountedFromTheDelta_AndTheRemainderIsCarried(int delta, int remainderBefore, int expectedNotches, int expectedRemainder)
        {
            int remainder = remainderBefore;
            int notches = PageScrollWheelHandler.ConsumeNotches(ref remainder, delta);

            Assert.Equal(expectedNotches, notches);
            Assert.Equal(expectedRemainder, remainder);
        }

        [Fact]
        public void MarkdownScrollViewer_WheelOnFlowDocumentRun_ScrollsOnePage_WhenPageScrollEnabled()
        {
            RunWithPageScrollSetting(enabled: true, () =>
            {
                string longMd = string.Join("\n\n", Enumerable.Range(1, 80).Select(i => $"## Heading {i}\n- Item {i} description text."));
                var viewer = new MarkdownScrollViewer { Markdown = longMd, Height = 200, Width = 400 };
                WithHiddenWindow(viewer, () =>
                {
                    ScrollViewer host = FindVisualChildren<ScrollViewer>(viewer).First();
                    FlowDocument doc = Assert.IsType<FlowDocument>(viewer.Document);
                    Run run = doc.Blocks.OfType<Paragraph>().SelectMany(p => p.Inlines).OfType<Run>().First();

                    RaiseWheel(run, -PageScrollWheelHandler.WheelDelta);
                    PumpDispatcher();

                    Assert.True(host.ViewportHeight > 100);
                    Assert.InRange(host.VerticalOffset, host.ViewportHeight * 0.85, host.ViewportHeight * 1.15);
                });
            });
        }

        [Fact]
        public void MarkdownScrollViewer_WheelOnFlowDocumentRun_DoesNotPageScroll_WhenPageScrollDisabled()
        {
            RunWithPageScrollSetting(enabled: false, () =>
            {
                string longMd = string.Join("\n\n", Enumerable.Range(1, 80).Select(i => $"## Heading {i}\n- Item {i} description text."));
                var viewer = new MarkdownScrollViewer { Markdown = longMd, Height = 200, Width = 400 };
                WithHiddenWindow(viewer, () =>
                {
                    ScrollViewer host = FindVisualChildren<ScrollViewer>(viewer).First();
                    FlowDocument doc = Assert.IsType<FlowDocument>(viewer.Document);
                    Run run = doc.Blocks.OfType<Paragraph>().SelectMany(p => p.Inlines).OfType<Run>().First();

                    RaiseWheel(run, -PageScrollWheelHandler.WheelDelta);
                    PumpDispatcher();

                    Assert.True(host.VerticalOffset < host.ViewportHeight * 0.5,
                        $"無効時にページ送りされてしまった: Offset={host.VerticalOffset}, ViewportH={host.ViewportHeight}");
                });
            });
        }

        [Fact]
        public void RichTextBox_WheelOnFlowDocumentRun_ScrollsOnePage_WhenPageScrollEnabled()
        {
            RunWithPageScrollSetting(enabled: true, () =>
            {
                string longText = string.Join("\n", Enumerable.Range(1, 200).Select(i => $"Log line {i}"));
                var run = new Run(longText);
                var rtb = new RichTextBox
                {
                    IsReadOnly = true,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Height = 200,
                    Width = 400,
                    Document = new FlowDocument(new Paragraph(run))
                };
                WithHiddenWindow(rtb, () =>
                {
                    ScrollViewer host = FindVisualChildren<ScrollViewer>(rtb).First();

                    RaiseWheel(run, -PageScrollWheelHandler.WheelDelta);
                    PumpDispatcher();

                    Assert.True(host.ViewportHeight > 100);
                    Assert.InRange(host.VerticalOffset, host.ViewportHeight * 0.85, host.ViewportHeight * 1.15);
                });
            });
        }

        [Fact]
        public void TextBox_WheelOnControlEdge_ScrollsOnePage_WhenPageScrollEnabled()
        {
            RunWithPageScrollSetting(enabled: true, () =>
            {
                string longText = string.Join("\n", Enumerable.Range(1, 200).Select(i => $"License line {i}"));
                var textBox = new TextBox
                {
                    Text = longText,
                    IsReadOnly = true,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                    Height = 200,
                    Width = 400
                };
                WithHiddenWindow(textBox, () =>
                {
                    ScrollViewer host = FindVisualChildren<ScrollViewer>(textBox).First();

                    RaiseWheel(textBox, -PageScrollWheelHandler.WheelDelta);
                    PumpDispatcher();

                    Assert.True(host.ViewportHeight > 100);
                    Assert.InRange(host.VerticalOffset, host.ViewportHeight * 0.85, host.ViewportHeight * 1.15);
                });
            });
        }

        [Fact]
        public void SingleLineTextBoxInsideScrollViewer_WheelScrollsOuterScrollViewerOnePage()
        {
            RunWithPageScrollSetting(enabled: true, () =>
            {
                var outer = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 200, Width = 350 };
                var stack = new StackPanel();
                var singleLine = new TextBox { Text = "1.00, 0.27, 0.55, 1.05", Height = 24, Width = 200 };
                stack.Children.Add(singleLine);
                for (int i = 0; i < 40; i++)
                {
                    stack.Children.Add(new TextBlock { Text = $"Row {i}", Height = 25 });
                }
                outer.Content = stack;

                WithHiddenWindow(outer, () =>
                {
                    RaiseWheel(singleLine, -PageScrollWheelHandler.WheelDelta);
                    PumpDispatcher();

                    Assert.InRange(outer.VerticalOffset, outer.ViewportHeight * 0.85, outer.ViewportHeight * 1.15);
                });
            });
        }

        private static void RunWithPageScrollSetting(bool enabled, Action body)
        {
            WpfPanelTestRunner.Run(() =>
            {
                PageScrollWheelHandler.Register();
                Func<bool> previous = PageScrollWheelHandler.PageScrollEnabledCheck;
                PageScrollWheelHandler.PageScrollEnabledCheck = () => enabled;
                PageScrollWheelHandler.ResetRemainder();
                try
                {
                    body();
                }
                finally
                {
                    PageScrollWheelHandler.PageScrollEnabledCheck = previous;
                    PageScrollWheelHandler.ResetRemainder();
                }
            });
        }

        private static void WithHiddenWindow(FrameworkElement content, Action body)
        {
            var win = new Window
            {
                Width = 500,
                Height = 300,
                Left = -20000,
                Top = -20000,
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStyle = WindowStyle.None,
                Content = content
            };
            win.Show();
            try
            {
                PumpDispatcher();
                win.UpdateLayout();
                PumpDispatcher();
                body();
            }
            finally
            {
                win.Close();
            }
        }

        private static void RaiseWheel(IInputElement target, int delta)
        {
            var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, delta)
            {
                RoutedEvent = UIElement.MouseWheelEvent,
                Source = target
            };
            target.RaiseEvent(args);
        }

        private static void PumpDispatcher()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new DispatcherOperationCallback(_ =>
            {
                frame.Continue = false;
                return null;
            }), null);
            Dispatcher.PushFrame(frame);
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj is T match) yield return match;
            int count = VisualTreeHelper.GetChildrenCount(depObj);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(depObj, i);
                foreach (T sub in FindVisualChildren<T>(child))
                {
                    yield return sub;
                }
            }
        }
    }
}
