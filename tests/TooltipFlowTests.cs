using System;
using System.Collections.Generic;

namespace UsageBar.Tests
{
    // 10단계 Step 2(전체 검토 F3): 툴팁 흐름(6.4). 창·타이머 조작은 가짜로 바꿔 순서를 기록하고, 지연 끝남은 직접 부른다.
    public static class TooltipFlowTests
    {
        private sealed class FakeSurface : ITooltipSurface
        {
            public readonly List<string> Log = new List<string>();
            public bool ShowOk = true;

            public void StartDelay() { Log.Add("StartDelay"); }
            public void StopDelay() { Log.Add("StopDelay"); }

            public bool Show(object bar)
            {
                Log.Add("Show(" + Name(bar) + ")");
                return ShowOk;
            }

            public void Hide() { Log.Add("Hide"); }

            public string Take()
            {
                string text = string.Join(" ", Log);
                Log.Clear();
                return text;
            }
        }

        private static readonly object BarA = new object();
        private static readonly object BarB = new object();

        private static string Name(object bar)
        {
            return bar == BarA ? "A" : bar == BarB ? "B" : "?";
        }

        private static TooltipFlow Shown(FakeSurface surface, object bar)
        {
            var flow = new TooltipFlow(surface);
            flow.Enter(bar);
            flow.DelayElapsed();
            surface.Log.Clear();
            return flow;
        }

        [Test]
        public static void ShowsAfterTheDelay()
        {
            var surface = new FakeSurface();
            var flow = new TooltipFlow(surface);
            flow.Enter(BarA);
            Assert.Equal("StopDelay StartDelay", surface.Take(), "waits for the delay");
            Assert.True(flow.ShownFor == null, "not yet");
            flow.DelayElapsed();
            Assert.Equal("StopDelay Show(A)", surface.Take(), "then shows for the hovered bar");
            Assert.True(flow.ShownFor == BarA, "shown for A");
        }

        [Test]
        public static void LeavingHidesIt()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            flow.Leave(BarA);
            Assert.Equal("StopDelay Hide", surface.Take(), "hidden");
            Assert.True(flow.ShownFor == null, "nothing shown");
            flow.DelayElapsed();
            Assert.Equal("StopDelay", surface.Take(), "a late delay shows nothing");
        }

        [Test]
        public static void LeavingAnotherBarKeepsIt()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            flow.Leave(BarB);
            Assert.Equal("", surface.Take(), "nothing changes");
            Assert.True(flow.ShownFor == BarA, "still shown for A");
        }

        [Test]
        public static void PressingHidesItUntilTheMouseComesBack()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            flow.Press(BarA);
            Assert.Equal("StopDelay Hide", surface.Take(), "hidden at once");
            flow.DelayElapsed();
            Assert.Equal("StopDelay", surface.Take(), "not shown again while the mouse stays");
            flow.Leave(BarA);
            flow.Enter(BarA);
            surface.Log.Clear();
            flow.DelayElapsed();
            Assert.Equal("StopDelay Show(A)", surface.Take(), "shown again after leaving and coming back");
        }

        [Test]
        public static void BlockedHidesItAndKeepsItHidden()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            flow.Blocked = true;
            Assert.Equal("StopDelay Hide", surface.Take(), "a menu, dialog or panel hides it");
            flow.Enter(BarB);
            Assert.Equal("StopDelay", surface.Take(), "no delay while blocked");
            flow.DelayElapsed();
            Assert.Equal("StopDelay", surface.Take(), "nothing shown while blocked");
            flow.Blocked = false;
            Assert.Equal("", surface.Take(), "unblocking does not show it by itself");
            Assert.False(flow.Blocked, "unblocked");
            flow.Enter(BarB);
            Assert.Equal("StopDelay StartDelay", surface.Take(), "the next hover waits for the delay again");
        }

        [Test]
        public static void ForgettingARemovedBarHidesIt()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            flow.Forget(BarA);
            Assert.Equal("StopDelay Hide", surface.Take(), "hidden");
            flow.DelayElapsed();
            Assert.Equal("StopDelay", surface.Take(), "the removed bar is not shown");
            flow.Forget(BarB);
            Assert.Equal("", surface.Take(), "another bar: nothing");
        }

        [Test]
        public static void RefreshRedrawsOnlyTheShownBar()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            flow.Refresh(BarB);
            Assert.Equal("", surface.Take(), "another bar: nothing");
            flow.Refresh(BarA);
            Assert.Equal("Show(A)", surface.Take(), "new place and values");
        }

        [Test]
        public static void HoveringAnotherBarAfterPressingShowsIt()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            flow.Press(BarA);
            flow.Enter(BarB);   // B에 올라온 알림이 A에서 벗어난 알림보다 먼저 와도
            surface.Log.Clear();
            flow.DelayElapsed();
            Assert.Equal("StopDelay Show(B)", surface.Take(), "pressing A does not keep B hidden");
        }

        [Test]
        public static void PressingABarTheMouseIsNotOnKeepsTheHoveredOneShowable()
        {
            var surface = new FakeSurface();
            var flow = new TooltipFlow(surface);
            flow.Enter(BarA);
            flow.Press(BarB);
            surface.Log.Clear();
            flow.DelayElapsed();
            Assert.Equal("StopDelay Show(A)", surface.Take(), "only the pressed bar under the mouse stays hidden");
        }

        [Test]
        public static void AFailedRefreshLeavesNothingShown()
        {
            var surface = new FakeSurface();
            TooltipFlow flow = Shown(surface, BarA);
            surface.ShowOk = false;
            flow.Refresh(BarA);
            Assert.Equal("Show(A)", surface.Take(), "tried");
            Assert.True(flow.ShownFor == null, "nothing shown after the failure");
            flow.Leave(BarA);
            Assert.Equal("StopDelay", surface.Take(), "nothing left to hide");
        }

        [Test]
        public static void AFailedShowLeavesNothingShown()
        {
            var surface = new FakeSurface();
            surface.ShowOk = false;
            TooltipFlow flow = Shown(surface, BarA);
            Assert.True(flow.ShownFor == null, "nothing shown");
            flow.Refresh(BarA);
            Assert.Equal("", surface.Take(), "nothing to refresh");
        }
    }
}
