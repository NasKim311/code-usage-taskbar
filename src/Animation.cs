using System;
using System.Diagnostics;
using System.Drawing;

namespace UsageBar
{
    // 6.8 시간 곡선. CSS cubic-bezier와 같은 정의다: 시간 x(0~1)에 맞는 매개변수를 찾아 진행 y를 돌려준다.
    public sealed class Curve
    {
        public static readonly Curve Panel = new Curve(0.16, 1, 0.3, 1);    // 패널 열기·닫기(6.8)
        public static readonly Curve Ease = new Curve(0.25, 0.1, 0.25, 1);  // CSS ease: 미니 창 호버(6.8, D7 결정)

        private readonly double x1, y1, x2, y2;

        public Curve(double x1, double y1, double x2, double y2)
        {
            this.x1 = x1;
            this.y1 = y1;
            this.x2 = x2;
            this.y2 = y2;
        }

        public double At(double x)
        {
            if (x <= 0) return 0;
            if (x >= 1) return 1;
            // x(t)는 0~1에서 늘기만 하므로(x1·x2가 0~1) 이분법으로 t를 찾는다.
            double lo = 0, hi = 1;
            for (int i = 0; i < 40; i++)
            {
                double mid = (lo + hi) / 2;
                if (Bezier(x1, x2, mid) < x) lo = mid;
                else hi = mid;
            }
            return Bezier(y1, y2, (lo + hi) / 2);
        }

        private static double Bezier(double p1, double p2, double t)
        {
            double u = 1 - t;
            return 3 * p1 * u * u * t + 3 * p2 * u * t * t + t * t * t;
        }
    }

    // 0~1 사이 값 하나가 목표(0 또는 1)로 가는 전환(순수 로직, 시각은 ms). CSS transition과 같다:
    // 도중에 목표가 바뀌면 지금 값에서 새 목표로 가고, 걸리는 시간은 남은 거리만큼 짧아진다(D7 결정).
    public sealed class Transition
    {
        private readonly Curve curve;
        private readonly double duration;
        private double from;
        private double to;
        private long start;
        private double length;   // 이번 전환에 걸리는 시간(ms). 0이면 멈춰 있다

        public Transition(Curve curve, double durationMs)
        {
            this.curve = curve;
            duration = durationMs;
        }

        public double Target
        {
            get { return to; }
        }

        public double Value(long now)
        {
            if (length <= 0) return to;
            double x = (now - start) / length;
            if (x >= 1) return to;
            return from + (to - from) * curve.At(x);
        }

        public bool Running(long now)
        {
            return length > 0 && now - start < length;
        }

        // animate가 거짓이면(애니메이션 효과 꺼짐) 바로 목표 값이 된다.
        public void To(double target, long now, bool animate)
        {
            double current = Value(now);
            from = current;
            to = target;
            start = now;
            length = animate ? duration * Math.Abs(target - current) : 0;
        }

        // 움직임 없이 바로 그 값으로(진행 중인 전환도 멈춘다).
        public void Jump(double value)
        {
            from = value;
            to = value;
            length = 0;
        }
    }

    // 6.8 패널 열기·닫기의 한 장면(순수 로직). v는 열린 정도(0 닫힘 ~ 1 열림)이고, 투명도·위치·크기가 모두 v를 따른다(시안은 같은 시간·곡선).
    public struct PanelMotion
    {
        public const double DurationMs = 200;
        public const int Offset = 14;          // px(100%), 작업표시줄 쪽
        public const double MinScale = 0.97;

        public double Opacity;
        public double Scale;
        public int OffsetY;   // 화면 좌표로 창을 옮기는 양. 아래 작업표시줄이면 +(아래로), 위면 -(위로)

        public static PanelMotion At(double v, bool taskbarAtBottom, double dpiScale)
        {
            var m = new PanelMotion();
            m.Opacity = v;
            m.Scale = MinScale + (1 - MinScale) * v;
            int offset = (int)Math.Round(Offset * dpiScale * (1 - v), MidpointRounding.AwayFromZero);
            m.OffsetY = taskbarAtBottom ? offset : -offset;
            return m;
        }

        // 크기 기준점: 카드의 작업표시줄 쪽 오른쪽 모서리(D7 결정). card는 비트맵 안의 카드 사각형이다.
        public static PointF Origin(Rectangle card, bool taskbarAtBottom)
        {
            return new PointF(card.Right, taskbarAtBottom ? card.Bottom : card.Top);
        }

        // size 크기 비트맵을 origin을 기준으로 scale배 했을 때 그릴 자리.
        public static RectangleF ScaledRect(Size size, PointF origin, double scale)
        {
            float s = (float)scale;
            return new RectangleF(origin.X - origin.X * s, origin.Y - origin.Y * s, size.Width * s, size.Height * s);
        }
    }

    // 애니메이션 시계(ms). Environment.TickCount보다 정밀하다.
    internal static class AnimationClock
    {
        private static readonly Stopwatch Watch = Stopwatch.StartNew();

        public static long Now
        {
            get { return Watch.ElapsedMilliseconds; }
        }

        // 6.8: Windows 설정의 "애니메이션 효과". 읽지 못하면 켜진 것으로 본다.
        public static bool Enabled
        {
            get { return Native.ClientAreaAnimation(); }
        }
    }
}
