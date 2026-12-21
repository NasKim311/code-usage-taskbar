using System;
using System.Drawing;

namespace UsageBar.Tests
{
    // 6.8 애니메이션: 시간 곡선, 진행 값(도중 반전, 효과 꺼짐), 패널 움직임(투명도·위치·크기), 미니 창 호버 색.
    public static class AnimationTests
    {
        private static void Near(double expected, double actual, double tolerance, string message)
        {
            Assert.True(Math.Abs(expected - actual) <= tolerance, message + ": expected " + expected + ", actual " + actual);
        }

        [Test]
        public static void CurvesMatchCss()   // cubic-bezier 값(CSS와 같은 정의: x에 맞는 t를 찾아 y)
        {
            Near(0, Curve.Panel.At(0), 1e-9, "panel 0");
            Near(1, Curve.Panel.At(1), 1e-9, "panel 1");
            Near(0.494391, Curve.Panel.At(0.1), 1e-4, "panel 0.1");
            Near(0.825622, Curve.Panel.At(0.25), 1e-4, "panel 0.25");
            Near(0.971779, Curve.Panel.At(0.5), 1e-4, "panel 0.5");
            Near(0.094796, Curve.Ease.At(0.1), 1e-4, "ease 0.1");
            Near(0.802403, Curve.Ease.At(0.5), 1e-4, "ease 0.5");
            Near(0.960459, Curve.Ease.At(0.75), 1e-4, "ease 0.75");
            Near(0, Curve.Ease.At(-1), 1e-9, "clamped below");
            Near(1, Curve.Ease.At(2), 1e-9, "clamped above");
        }

        [Test]
        public static void TransitionRunsOverItsDuration()
        {
            var t = new Transition(Curve.Panel, 200);
            Near(0, t.Value(0), 1e-9, "starts closed");
            t.To(1, 1000, true);
            Near(0, t.Value(1000), 1e-9, "at start");
            Assert.True(t.Running(1000), "running at start");
            Near(0.971779, t.Value(1100), 1e-4, "half time");
            Near(1, t.Value(1200), 1e-9, "done");
            Assert.False(t.Running(1200), "stopped at the end");
            Near(1, t.Value(5000), 1e-9, "stays");
            Assert.Equal(1.0, t.Target, "target");
        }

        [Test]
        public static void TransitionReversesFromWhereItIs()   // D7 결정: 도중에 바뀌면 지금 모습에서 바로 거꾸로(CSS와 같다)
        {
            var t = new Transition(Curve.Panel, 200);
            t.To(1, 0, true);
            double middle = t.Value(20);   // 0.1 진행: 약 0.49
            t.To(0, 20, true);
            Near(middle, t.Value(20), 1e-9, "no jump when reversing");
            Assert.True(t.Value(30) < middle, "heads back down");
            // 남은 거리만큼 짧아진다(CSS 반전 단축): 200ms × 0.49 ≈ 99ms
            Assert.True(t.Running(20 + 90), "still running before the shortened end");
            Near(0, t.Value(20 + (long)Math.Ceiling(200 * middle)), 1e-9, "ends at 0 after the shortened time");
            t.To(0, 500, true);
            Assert.False(t.Running(500), "already there: nothing to run");
        }

        [Test]
        public static void TransitionJumpsWhenAnimationIsOff()   // 6.8: 애니메이션 효과가 꺼져 있으면 바로 바뀐다
        {
            var t = new Transition(Curve.Ease, 180);
            t.To(1, 0, false);
            Near(1, t.Value(0), 1e-9, "jumped");
            Assert.False(t.Running(0), "not running");
            t.To(0, 10, true);
            t.Jump(1);
            Near(1, t.Value(10), 1e-9, "jump stops a running transition");
            Assert.False(t.Running(10), "stopped");
            Assert.Equal(1.0, t.Target, "jump sets the target");
        }

        [Test]
        public static void PanelMotionMovesTowardTheTaskbar()   // 6.8: 투명도 0↔1, 14px 작업표시줄 쪽, 0.97배
        {
            PanelMotion open = PanelMotion.At(1, true, 1.0);
            Near(1, open.Opacity, 1e-9, "open opacity");
            Near(1, open.Scale, 1e-9, "open scale");
            Assert.Equal(0, open.OffsetY, "open offset");

            PanelMotion closed = PanelMotion.At(0, true, 1.0);
            Near(0, closed.Opacity, 1e-9, "closed opacity");
            Near(0.97, closed.Scale, 1e-9, "closed scale");
            Assert.Equal(14, closed.OffsetY, "bottom taskbar: 14px down");

            Assert.Equal(-21, PanelMotion.At(0, false, 1.5).OffsetY, "top taskbar at 150%: 21px up");
            PanelMotion half = PanelMotion.At(0.5, true, 1.0);
            Assert.Equal(7, half.OffsetY, "half way");
            Near(0.985, half.Scale, 1e-9, "half scale");
        }

        [Test]
        public static void PanelScalesAroundTheTaskbarCorner()   // D7 결정: 작업표시줄 쪽 오른쪽 모서리 기준
        {
            var size = new Size(400, 300);
            RectangleF bottom = PanelMotion.ScaledRect(size, new PointF(380, 280), 0.5);
            Assert.Equal(new RectangleF(190, 140, 200, 150), bottom, "corner stays put");
            RectangleF same = PanelMotion.ScaledRect(size, new PointF(380, 280), 1.0);
            Assert.Equal(new RectangleF(0, 0, 400, 300), same, "full size");
            PointF bottomCorner = PanelMotion.Origin(new Rectangle(20, 20, 360, 260), true);
            Assert.Equal(new PointF(380, 280), bottomCorner, "bottom taskbar: card's bottom right");
            PointF topCorner = PanelMotion.Origin(new Rectangle(20, 10, 360, 260), false);
            Assert.Equal(new PointF(380, 10), topCorner, "top taskbar: card's top right");
        }

        [Test]
        public static void FrameScalesTheCachedImage()   // 움직이는 동안 그릴 한 장면: 같은 크기 비트맵에 기준점 쪽으로 줄여 그린다
        {
            using (var source = new Bitmap(100, 80, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(source)) g.Clear(Color.FromArgb(255, 200, 40, 40));
                using (Bitmap same = PopupFrames.Scale(source, new PointF(100, 80), 1.0))
                {
                    Assert.Equal(source.Size, same.Size, "same size");
                    Assert.Equal(source.GetPixel(0, 0), same.GetPixel(0, 0), "full scale copies the image");
                }
                using (Bitmap half = PopupFrames.Scale(source, new PointF(100, 80), 0.5))
                {
                    Assert.Equal(source.Size, half.Size, "frame keeps the window size");
                    Assert.Equal(0, half.GetPixel(10, 10).A, "far corner is clear");
                    Assert.Equal(255, half.GetPixel(90, 70).A, "origin corner keeps the image");
                }
                using (Bitmap top = PopupFrames.Scale(source, new PointF(100, 0), 0.5))
                {
                    Assert.Equal(255, top.GetPixel(90, 10).A, "top origin: top right keeps the image");
                    Assert.Equal(0, top.GetPixel(90, 70).A, "top origin: bottom is clear");
                }
            }
        }

        [Test]
        public static void PillHoverBlends()   // 6.8 미니 창 호버: 배경색이 바뀌는 중간 값
        {
            foreach (bool light in new[] { false, true })
            {
                BarTheme theme = BarTheme.For(light);
                foreach (PillLevel level in new[] { PillLevel.Gray, PillLevel.Normal, PillLevel.Danger, PillLevel.Limit })
                {
                    Assert.Equal(theme.PillBackground(level, false), theme.PillBackground(level, 0.0), "rest " + level);
                    Assert.Equal(theme.PillBackground(level, true), theme.PillBackground(level, 1.0), "hover " + level);
                    Color a = theme.PillBackground(level, false), b = theme.PillBackground(level, true), m = theme.PillBackground(level, 0.5);
                    Assert.True(Math.Abs(m.A - (a.A + b.A) / 2.0) <= 1, "half alpha " + level + " " + m);
                    Assert.Equal(b.R, m.R, "same color " + level);
                }
            }
        }
    }
}
