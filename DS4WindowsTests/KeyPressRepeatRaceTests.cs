#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using DS4Windows.Core.Platform;
using DS4Windows.Processing;
using DS4Windows.Processing.Abstractions;
using DS4Windows.Processing.Actions;
using Xunit;

namespace DS4WindowsTests
{
    /// <summary>
    /// <see cref="RepeatHelper"/> と <see cref="KeyButtonActionController"/>（Press モード）における、
    /// キー解放（<c>SendRelease</c>）のあとにリピート用の押下（<c>SendPress</c>）が追い越して
    /// キーが押されっぱなしになる競合の回帰テスト。
    /// </summary>
    public sealed class KeyPressRepeatRaceTests
    {
        private sealed class RecordingDispatcher : ISyntheticDispatcher
        {
            private readonly object _sync = new object();
            private readonly List<(string Kind, ushort Key)> _events = new List<(string Kind, ushort Key)>();

            public IReadOnlyList<(string Kind, ushort Key)> Snapshot()
            {
                lock (_sync)
                {
                    return _events.ToArray();
                }
            }

            public uint ResolveNativeKey(ushort kvpKey) => kvpKey;

            public void SendPress(int device, ushort kvpKey, uint nativeKey, bool useScanCode, IVirtualKBM? handler = null)
            {
                lock (_sync) { _events.Add(("Press", kvpKey)); }
            }

            public void SendRelease(int device, ushort kvpKey, uint nativeKey, bool useScanCode, IVirtualKBM? handler = null)
            {
                lock (_sync) { _events.Add(("Release", kvpKey)); }
            }

            public void ResetKeyTiming(int device, ushort kvpKey) { }
        }

        private sealed class CapturingTimeProvider : TimeProvider
        {
            private readonly object _sync = new object();
            private readonly List<CapturedTimer> _timers = new List<CapturedTimer>();
            private readonly ManualResetEventSlim _timerCreated = new ManualResetEventSlim(false);

            public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            {
                var timer = new CapturedTimer(callback, state, dueTime, period);
                lock (_sync)
                {
                    _timers.Add(timer);
                    _timerCreated.Set();
                }
                return timer;
            }

            public bool WaitForTimerCount(int expectedCount, TimeSpan timeout)
            {
                var sw = Stopwatch.StartNew();
                while (sw.Elapsed < timeout)
                {
                    lock (_sync)
                    {
                        if (_timers.Count >= expectedCount) return true;
                        _timerCreated.Reset();
                    }
                    _timerCreated.Wait(TimeSpan.FromMilliseconds(5));
                }
                lock (_sync) { return _timers.Count >= expectedCount; }
            }

            public CapturedTimer[] GetTimers()
            {
                lock (_sync) { return _timers.ToArray(); }
            }

            internal sealed class CapturedTimer : ITimer
            {
                private readonly TimerCallback _callback;
                private readonly object? _state;

                public bool IsActive { get; private set; }

                public CapturedTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
                {
                    _callback = callback;
                    _state = state;
                    Change(dueTime, period);
                }

                public bool Change(TimeSpan dueTime, TimeSpan period)
                {
                    IsActive = dueTime != Timeout.InfiniteTimeSpan;
                    return true;
                }

                // Stop/Dispose 後にスレッドプールへ既にキュー済みだったコールバックが遅れて走る状況を再現する
                public void ForceFireCallback() => _callback(_state);

                public void Dispose() => IsActive = false;
                public System.Threading.Tasks.ValueTask DisposeAsync() { IsActive = false; return default; }
            }
        }

        [Fact]
        public void RepeatHelper_LateTimerCallbackAfterStop_DoesNotSendPress()
        {
            var dispatcher = new RecordingDispatcher();
            var time = new CapturingTimeProvider();

            using var helper = new RepeatHelper(dispatcher, 0, 87, 87, false, new MockVirtualKBM(), time, intervalMillis: 50, sendFirstImmediate: true);
            Assert.Single(dispatcher.Snapshot());

            helper.Stop();

            // Stop 後に遅延して発火した TimerCallback を強制実行しても SendPress が送られないこと
            foreach (var timer in time.GetTimers())
                timer.ForceFireCallback();

            Assert.Single(dispatcher.Snapshot());
        }

        [Fact]
        public void RepeatHelper_LateTimerCallbackAfterDispose_DoesNotSendPress()
        {
            var dispatcher = new RecordingDispatcher();
            var time = new CapturingTimeProvider();

            var helper = new RepeatHelper(dispatcher, 0, 87, 87, false, new MockVirtualKBM(), time, intervalMillis: 50, sendFirstImmediate: true);
            Assert.Single(dispatcher.Snapshot());

            helper.Dispose();

            foreach (var timer in time.GetTimers())
                timer.ForceFireCallback();

            Assert.Single(dispatcher.Snapshot());
        }

        [Fact]
        public void KeyPressController_ReleaseBeforeDelayedRepeatFires_NeverSendsPressAfterRelease()
        {
            var dispatcher = new RecordingDispatcher();
            var time = new CapturingTimeProvider();
            var manager = TestActions.Manager;
            var kbm = new MockVirtualKBM();

            using var controller = new KeyButtonActionController(0, KeyButtonActionController.Mode.Press, manager, dispatcher, time, "wasd-w");

            controller.OnSATriggerEstablished(87, 87, false, kbm, false);
            Assert.True(time.WaitForTimerCount(1, TimeSpan.FromSeconds(2)), "Expected delayed repeat timer to be scheduled");

            // 遅延完了と同時に離された状況を再現: 先に解放してから遅延タイマーを発火させる
            controller.OnSATriggerReleased(87, 87, false, kbm);
            foreach (var timer in time.GetTimers())
                timer.ForceFireCallback();

            // Task.Run の継続が走る余地をわずかに与える
            Thread.Sleep(20);

            var events = dispatcher.Snapshot();
            Assert.Equal(2, events.Count);
            Assert.Equal(("Press", (ushort)87), events[0]);
            Assert.Equal(("Release", (ushort)87), events[1]);
        }

        [Fact]
        public void KeyPressController_RapidPressReleaseCycles_OldDelayedTaskNeverLeavesKeyStuck()
        {
            var dispatcher = new RecordingDispatcher();
            var time = new CapturingTimeProvider();
            var manager = TestActions.Manager;
            var kbm = new MockVirtualKBM();

            using var controller = new KeyButtonActionController(0, KeyButtonActionController.Mode.Press, manager, dispatcher, time, "wasd-a");

            // 1 回目の押下→解放
            controller.OnSATriggerEstablished(65, 65, false, kbm, false);
            Assert.True(time.WaitForTimerCount(1, TimeSpan.FromSeconds(2)));
            var firstTimers = time.GetTimers();
            controller.OnSATriggerReleased(65, 65, false, kbm);

            // 2 回目の押下→解放（古い遅延タスクが新しい CTS を見て誤爆しないこと）
            controller.OnSATriggerEstablished(65, 65, false, kbm, false);
            Assert.True(time.WaitForTimerCount(2, TimeSpan.FromSeconds(2)));
            controller.OnSATriggerReleased(65, 65, false, kbm);

            foreach (var timer in firstTimers)
                timer.ForceFireCallback();
            foreach (var timer in time.GetTimers())
                timer.ForceFireCallback();

            Thread.Sleep(20);

            var events = dispatcher.Snapshot();
            Assert.Equal(4, events.Count);
            Assert.Equal(("Release", (ushort)65), events[events.Count - 1]);
        }

        [Fact]
        public void KeyPressController_HoldPastInitialDelay_RepeatsAndReleasesCleanly()
        {
            var dispatcher = new RecordingDispatcher();
            var time = new ManualTimeProvider();
            var manager = TestActions.Manager;
            var kbm = new MockVirtualKBM();

            using var controller = new KeyButtonActionController(0, KeyButtonActionController.Mode.Press, manager, dispatcher, time, "wasd-s");

            controller.OnSATriggerEstablished(83, 83, false, kbm, false);

            // Task.Run が Task.Delay のタイマーを登録するまで待つ
            var sw = Stopwatch.StartNew();
            while (time.ActiveTimerCount == 0 && sw.Elapsed < TimeSpan.FromSeconds(2))
                Thread.Sleep(1);
            Assert.True(time.ActiveTimerCount >= 1);

            // InitialRepeatDelayMs 経過させてリピート開始
            time.Advance(TimeSpan.FromMilliseconds(KeyboardSettings.InitialRepeatDelayMs + 1));

            // RepeatHelper のタイマーが立ち上がり、リピート押下が来るのを待つ
            sw.Restart();
            while (dispatcher.Snapshot().Count < 2 && sw.Elapsed < TimeSpan.FromSeconds(2))
                Thread.Sleep(1);
            Assert.True(dispatcher.Snapshot().Count >= 2);

            // 追加でリピート発火
            time.Advance(TimeSpan.FromMilliseconds(KeyboardSettings.RepeatIntervalMs * 2));
            int pressCountBeforeRelease = dispatcher.Snapshot().Count;
            Assert.True(pressCountBeforeRelease >= 4);

            // 解放後はリピートが止まり、最後のイベントが Release であること
            controller.OnSATriggerReleased(83, 83, false, kbm);
            Assert.Equal(0, time.ActiveTimerCount);

            time.Advance(TimeSpan.FromMilliseconds(KeyboardSettings.RepeatIntervalMs * 5));
            var events = dispatcher.Snapshot();
            Assert.Equal(pressCountBeforeRelease + 1, events.Count);
            Assert.Equal(("Release", (ushort)83), events[events.Count - 1]);
        }
    }
}
