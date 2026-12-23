using System;
using System.Collections.Generic;
using System.Globalization;

namespace UsageBar.Tests
{
    // 10단계 Step 1(전체 검토 F3): 패널 열기·닫기 흐름(6.7, 6.8 D7 결정). 창 조작은 가짜로 바꿔 순서를 기록한다.
    public static class PanelFlowTests
    {
        private sealed class FakeSurface : IPanelSurface
        {
            public readonly List<string> Log = new List<string>();
            public bool PrepareOk = true;
            public bool PaintOk = true;
            public bool LayoutOk = true;
            public Action PrepareHook;   // 그리는 데 걸리는 시간을 흉내 낸다
            public Action HideHook;      // 실제 창은 숨길 때 WM_ACTIVATE(WA_INACTIVE)로 닫기를 다시 부른다(D7 검토)

            public bool Prepare()
            {
                Log.Add("Prepare");
                if (PrepareHook != null) PrepareHook();
                return PrepareOk;
            }

            public bool Layout() { Log.Add("Layout"); return LayoutOk; }

            public bool Paint(bool still, double openness)
            {
                Log.Add(still ? "Still" : "Frame(" + openness.ToString("0.##", CultureInfo.InvariantCulture) + ")");
                return PaintOk;
            }

            public void StartFrames() { Log.Add("StartFrames"); }
            public void StopFrames() { Log.Add("StopFrames"); }
            public void Hide()
            {
                Log.Add("Hide");
                if (HideHook != null) HideHook();
            }
            public bool Inert { set { Log.Add("Inert=" + value); } }
            public void Activate() { Log.Add("Activate"); }

            public string Take()
            {
                string text = string.Join(" ", Log);
                Log.Clear();
                return text;
            }
        }

        private sealed class Rig
        {
            public readonly FakeSurface Surface = new FakeSurface();
            public long Now = 1000;
            public bool Animate = true;
            public int ClosedCount;
            public readonly List<bool> Binds = new List<bool>();
            public readonly PanelFlow Flow;

            public Rig()
            {
                Flow = new PanelFlow(Surface, () => Now, () => Animate);
                Flow.Closed += () => ClosedCount++;
            }

            public void Show(object bar, PopupAnchor at)
            {
                Flow.Show(bar, at, appearing => Binds.Add(appearing));
            }

            // 열고 움직임을 끝까지 돌린다.
            public void Open(object bar, PopupAnchor at)
            {
                Show(bar, at);
                Now += (long)PanelMotion.DurationMs;
                Flow.Frame();
                Surface.Log.Clear();
                Binds.Clear();
            }
        }

        private static readonly object BarA = new object();
        private static readonly object BarB = new object();

        private static PopupAnchor Anchor(int left)
        {
            var at = new PopupAnchor();
            at.Scale = 1;
            at.Anchor = new PxRect(left, 1000, left + 60, 1040);
            at.Taskbar = new PxRect(0, 1000, 1920, 1040);
            at.Monitor = new PxRect(0, 0, 1920, 1080);
            at.Work = new PxRect(0, 0, 1920, 1000);
            return at;
        }

        [Test]
        public static void OpeningPreparesBeforeTheMotionStarts()
        {
            var rig = new Rig();
            rig.Surface.PrepareHook = () => rig.Now += 40;   // 고배율에서 카드·그림자를 그리는 데 수십 ms(전체 검토 F1)
            rig.Show(BarA, Anchor(100));
            Assert.Equal("Inert=False Prepare Frame(0) StartFrames Activate", rig.Surface.Take(), "prepare, then the first frame from 0 (drawing time not skipped)");
            Assert.Equal(1, rig.Binds.Count, "bound once");
            Assert.True(rig.Binds[0], "bound as appearing (input reset)");
            Assert.True(rig.Flow.Visible, "visible");
            Assert.True(rig.Flow.Shown, "shown");
            Assert.True(rig.Flow.Bar == BarA, "for bar A");
            rig.Now += (long)PanelMotion.DurationMs;
            rig.Flow.Frame();
            Assert.Equal("StopFrames Still", rig.Surface.Take(), "the end of the motion becomes the still picture");
        }

        [Test]
        public static void ClosingAnimatesAndRaisesClosedOnce()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Flow.Close();
            Assert.Equal("Inert=True Frame(1) StartFrames", rig.Surface.Take(), "closing motion starts from open, input ignored");
            Assert.False(rig.Flow.Visible, "not visible while closing");
            Assert.True(rig.Flow.Shown, "still on screen while closing");
            Assert.True(rig.Flow.Bar == null, "no bar while closing");
            Assert.Equal(1, rig.ClosedCount, "Closed once");
            rig.Flow.Close();
            Assert.Equal("", rig.Surface.Take(), "pressing again while closing does nothing");
            Assert.Equal(1, rig.ClosedCount, "still Closed once");
            rig.Now += (long)PanelMotion.DurationMs;
            rig.Flow.Frame();
            Assert.Equal("StopFrames Hide Inert=False", rig.Surface.Take(), "the window goes away at the end");
            Assert.False(rig.Flow.Shown, "gone");
        }

        [Test]
        public static void ReopeningAtTheSamePlaceWhileClosingReverses()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Flow.Close();
            rig.Now += 50;
            rig.Surface.Log.Clear();
            rig.Show(BarA, Anchor(100));
            string log = rig.Surface.Take();
            Assert.False(log.Contains("Prepare"), "no new picture: " + log);
            Assert.False(log.Contains("Hide"), "not hidden: " + log);
            Assert.True(log.StartsWith("Inert=False Layout Frame(0.", StringComparison.Ordinal), "laid out again, then goes back from where it is: " + log);
            Assert.True(log.EndsWith("StartFrames Activate", StringComparison.Ordinal), "asks to be the active window again: " + log);
            Assert.True(rig.Flow.Visible, "visible again");
            Assert.True(rig.Binds[0], "appearing again (input reset)");
            Assert.Equal(1, rig.ClosedCount, "no extra Closed");
        }

        [Test]
        public static void ReopeningElsewhereWhileClosingStartsFresh()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Flow.Close();
            rig.Now += 50;
            rig.Surface.Log.Clear();
            rig.Show(BarA, Anchor(300));
            Assert.Equal("StopFrames Hide Inert=False Inert=False Prepare Frame(0) StartFrames Activate", rig.Surface.Take(),
                "the old place goes away at once, then a fresh opening");
        }

        [Test]
        public static void ShowingForAnotherBarMovesWithoutClosed()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Show(BarB, Anchor(300));
            Assert.Equal("StopFrames Hide Inert=False Inert=False Prepare Frame(0) StartFrames Activate", rig.Surface.Take(),
                "the old place goes away, the new one opens with the motion");
            Assert.True(rig.Flow.Bar == BarB, "for bar B");
            Assert.Equal(0, rig.ClosedCount, "moving is not closing");
        }

        [Test]
        public static void ShowingAgainWhileOpenOnlyRepaints()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Show(BarA, Anchor(100));
            Assert.Equal("Inert=False Layout Still", rig.Surface.Take(), "new content is laid out and drawn at once");
            Assert.False(rig.Binds[0], "not appearing (input kept)");
        }

        [Test]
        public static void FailingToPrepareClosesAtOnce()
        {
            var rig = new Rig();
            rig.Surface.PrepareOk = false;
            rig.Show(BarA, Anchor(100));
            Assert.Equal("Inert=False Prepare StopFrames Hide Inert=False", rig.Surface.Take(), "nothing is shown");
            Assert.False(rig.Flow.Visible, "not visible");
            Assert.False(rig.Flow.Shown, "not shown");
            Assert.Equal(1, rig.ClosedCount, "Closed so the caller unblocks the tooltip");
        }

        [Test]
        public static void FailingToPaintAFrameVanishes()
        {
            var rig = new Rig();
            rig.Show(BarA, Anchor(100));
            rig.Surface.Log.Clear();
            rig.Surface.PaintOk = false;
            rig.Now += 50;
            rig.Flow.Frame();
            string log = rig.Surface.Take();
            Assert.True(log.StartsWith("Frame(0.", StringComparison.Ordinal), "tried the frame: " + log);
            Assert.False(rig.Flow.Visible, "closed");
            Assert.False(rig.Flow.Shown, "gone");
            Assert.Equal(1, rig.ClosedCount, "Closed once");
        }

        [Test]
        public static void WithoutAnimationItShowsAndHidesAtOnce()
        {
            var rig = new Rig();
            rig.Animate = false;
            rig.Show(BarA, Anchor(100));
            Assert.Equal("Inert=False Layout Still Activate", rig.Surface.Take(), "no preparing, no frames");
            rig.Flow.Close();
            Assert.Equal("StopFrames Hide Inert=False", rig.Surface.Take(), "gone at once");
            Assert.Equal(1, rig.ClosedCount, "Closed once");
        }

        [Test]
        public static void CloseNowWhileClosingVanishesWithoutAnotherClosed()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Flow.Close();
            rig.Surface.Log.Clear();
            rig.Flow.CloseNow();
            Assert.Equal("StopFrames Hide Inert=False", rig.Surface.Take(), "the closing motion ends at once");
            Assert.Equal(1, rig.ClosedCount, "Closed once");
        }

        // D7 검토: 숨길 때 오는 WM_ACTIVATE가 닫기를 다시 불러도 Closed는 한 번이고, 닫히는 움직임이 다시 시작되지 않는다.
        [Test]
        public static void ClosingAgainWhileHidingDoesNotRaiseClosedTwice()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Surface.HideHook = () => rig.Flow.Close();
            rig.Flow.CloseNow();
            Assert.Equal("StopFrames Hide Inert=False", rig.Surface.Take(), "no closing motion after hiding");
            Assert.Equal(1, rig.ClosedCount, "Closed once");
        }

        [Test]
        public static void MovingToAnotherBarIgnoresTheCloseWhileHiding()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Surface.HideHook = () => rig.Flow.Close();
            rig.Show(BarB, Anchor(300));
            rig.Surface.HideHook = null;
            Assert.Equal("StopFrames Hide Inert=False Inert=False Prepare Frame(0) StartFrames Activate", rig.Surface.Take(),
                "the old place goes away, the new one opens");
            Assert.Equal(0, rig.ClosedCount, "moving is not closing");
            Assert.True(rig.Flow.Visible, "open at the new place");
            Assert.True(rig.Flow.Bar == BarB, "for bar B");
        }

        // 배치에 실패하면 그리지 않고 바로 닫는다(예전처럼 시계·장면에 손대지 않는다).
        [Test]
        public static void FailingToLayOutClosesWithoutPainting()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Surface.LayoutOk = false;
            rig.Flow.Follow(Anchor(120));
            Assert.Equal("Layout StopFrames Hide Inert=False", rig.Surface.Take(), "closed at once, nothing painted");
            Assert.Equal(1, rig.ClosedCount, "Closed once");
        }

        [Test]
        public static void FollowRepaintsOnlyForANewPlace()
        {
            var rig = new Rig();
            rig.Open(BarA, Anchor(100));
            rig.Flow.Follow(Anchor(100));
            Assert.Equal("", rig.Surface.Take(), "same place: nothing");
            rig.Flow.Follow(Anchor(120));
            Assert.Equal("Layout Still", rig.Surface.Take(), "new place: laid out again");
            Assert.True(rig.Flow.Anchor.SameAs(Anchor(120)), "remembers the new place");
            rig.Flow.Close();
            rig.Surface.Log.Clear();
            rig.Flow.Follow(Anchor(140));
            Assert.Equal("", rig.Surface.Take(), "closing: nothing");
        }
    }
}
