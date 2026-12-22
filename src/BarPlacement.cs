using System;
using System.Collections.Generic;

namespace UsageBar
{
    // 화면 좌표 사각형(px). 위치 계산을 순수 로직으로 두려고 System.Drawing 대신 쓴다(7.2, 14장).
    public struct PxRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public PxRect(int left, int top, int right, int bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public int Width
        {
            get { return Right - Left; }
        }

        public int Height
        {
            get { return Bottom - Top; }
        }

        public bool IsEmpty
        {
            get { return Width <= 0 || Height <= 0; }
        }

        public bool Intersects(PxRect other)
        {
            return Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
        }

        public override string ToString()
        {
            return Left + "," + Top + "," + Right + "," + Bottom;
        }
    }

    public sealed class PlacementInput
    {
        public PxRect Taskbar;                                // 작업표시줄 사각형(화면 좌표)
        public double Scale = 1;                              // 그 작업표시줄의 DPI / 96(7.4 5)
        public int? BaselineX;                                // 알림 영역(보조는 시계)의 왼쪽 끝(7.2.2 1). 없으면 숨김(7.2.1 3)
        public List<PxRect> Obstacles = new List<PxRect>();  // 앱 버튼 등(7.2.1 1). UIA를 못 읽었으면 비어 있다(7.2.1 2)
        public BarForm? Previous;                             // 직전 결과(깜빡임 방지). 처음이면 null
        public int OffsetX;                                   // config offsetX(100% 기준 px, 9장)
        public bool Lock;                                     // 사용률 100%인 한도가 있어 자물쇠를 그린다(6.1). 넓음·보통의 폭이 늘어난다
        public bool LockChanged;                              // 직전 배치와 자물쇠가 다르다. 이때는 돌아갈 때 여유를 보지 않는다(7.2.2)
    }

    public sealed class Placement
    {
        public BarForm Form;
        public PxRect Window;   // 화면 좌표. Hidden이면 쓰지 않는다
        public int FreeWidth;   // 빈 자리 폭(기록·확인용)
    }

    // 7.2.2 자리 고르기. 작업표시줄의 버튼·알림 영역은 읽기만 하고, 자리가 없으면 UsageBar가 작아지거나 숨는다(7.2).
    public static class BarPlacement
    {
        public const int Margin = 6;         // 빈 자리 양쪽 여백(7.2.2 2)
        public const int ReturnSlack = 12;   // 더 큰 단계로 돌아갈 때 필요한 여유(깜빡임 방지, 7.2.2)

        public static Placement Compute(PlacementInput input)
        {
            var result = new Placement();
            result.Form = BarForm.Hidden;
            PxRect taskbar = input.Taskbar;
            if (taskbar.IsEmpty || taskbar.Height > taskbar.Width) return result;   // 세로 작업표시줄은 숨김(7.2.2)
            if (!input.BaselineX.HasValue) return result;                            // 기준선을 얻지 못함(7.2.1 3)

            double scale = input.Scale;
            if (!(scale > 0)) return result;   // 배율을 모르면(0·NaN) 숨긴다(7.2.1 3과 같은 방향)
            int margin = BarSizes.Scaled(Margin, scale);
            // 창 오른쪽 끝: 기준선에서 여백과 offsetX만큼 왼쪽(9장 offsetX도 빈 자리 계산에 반영).
            int right = input.BaselineX.Value - margin - BarSizes.Scaled(Math.Max(0, input.OffsetX), scale);
            // 빈 자리 왼쪽 끝: 창 오른쪽(+여백)보다 왼쪽에서 시작하는 장애물 중 가장 오른쪽 끝 + 여백. 없으면 작업표시줄 왼쪽 끝.
            int left = taskbar.Left;
            foreach (PxRect obstacle in input.Obstacles)
            {
                if (obstacle.Left < right + margin && obstacle.Right > left) left = obstacle.Right;
            }
            left += margin;
            result.FreeWidth = right - left;
            // 세 형태 모두 작업표시줄 높이 30px(배율을 곱해 내림) 이상이 필요하다(7.2.2). 더 낮으면 알약이 너무 작아 숨긴다.
            if (taskbar.Height < BarSizes.MinTaskbarHeightAt(scale)) return result;

            // 빈 자리 폭이 맞는 가장 큰 형태(넓음 → 보통 → 좁음). 자물쇠가 있으면 늘어난 폭으로 고른다(7.2.2).
            // 자물쇠가 생기거나 없어지면 부르는 쪽(TaskbarHost.SetState)이 다시 계산하므로 여기서 다시 고르게 된다.
            // 작업표시줄이 40px × 배율보다 낮으면 보통은 예전 폭(122)으로 고른다(6.1, 2026-12-22 글자 크기 키움).
            bool low = BarSizes.IsLowTaskbar(taskbar.Height, scale);
            foreach (BarForm form in new[] { BarForm.Wide, BarForm.Medium, BarForm.Narrow })
            {
                int width = BarSizes.Scaled(BarSizes.Width(form, input.Lock, low), scale);
                int need = width;
                // 자물쇠로 폭이 한 번 바뀐 계산은 빈 자리가 흔들린 것이 아니므로 처음 계산처럼 여유를 보지 않는다(7.2.2).
                if (input.Previous.HasValue && form > input.Previous.Value && !input.LockChanged) need += BarSizes.Scaled(ReturnSlack, scale);
                if (result.FreeWidth < need) continue;
                result.Form = form;
                // 기준선 쪽에 오른쪽을 맞춘다. 높이는 작업표시줄 전체(내용은 BarPainter가 세로 가운데에 그린다).
                result.Window = new PxRect(right - width, taskbar.Top, right, taskbar.Bottom);
                return result;
            }
            return result;
        }
    }
}
