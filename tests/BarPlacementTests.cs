namespace UsageBar.Tests
{
    public static class BarPlacementTests
    {
        // 1920×48 주 작업표시줄(13장 2·6 실측과 같은 크기), 100%, 알림 영역 왼쪽 끝 1650.
        private static readonly PxRect Taskbar = new PxRect(0, 1032, 1920, 1080);
        private const int Baseline = 1650;
        private const int Right = Baseline - 6;   // 창 오른쪽 끝(여백 6)

        private static PxRect Button(int left, int right)
        {
            return new PxRect(left, 1032, right, 1080);
        }

        private static PlacementInput Input(params PxRect[] obstacles)
        {
            var input = new PlacementInput();
            input.Taskbar = Taskbar;
            input.Scale = 1;
            input.BaselineX = Baseline;
            input.Obstacles.AddRange(obstacles);
            return input;
        }

        // 빈 자리 폭이 free가 되도록 장애물을 둔다: free = Right − (장애물 오른쪽 끝 + 6)
        private static PlacementInput WithFree(int free, BarForm? previous)
        {
            PlacementInput input = Input(Button(0, Right - 6 - free));
            input.Previous = previous;
            return input;
        }

        private static BarForm FormFor(int free, BarForm? previous)
        {
            return BarPlacement.Compute(WithFree(free, previous)).Form;
        }

        [Test]
        public static void CenterAlignedAppsLeaveRoomForA()
        {
            // Windows 11 가운데 정렬: 시작·검색·작업 보기와 앱 버튼이 가운데에 있고 오른쪽이 비어 있다.
            Placement p = BarPlacement.Compute(Input(Button(744, 792), Button(792, 840), Button(840, 888), Button(888, 1176)));
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(new PxRect(Right - 104, 1032, Right, 1080), p.Window, "right edge at the baseline, full taskbar height");

            // 보조 모니터가 주 모니터 왼쪽에 있으면 화면 좌표가 음수다(7.4).
            var left = new PlacementInput();
            left.Taskbar = new PxRect(-1920, 1032, 0, 1080);
            left.Scale = 1;
            left.BaselineX = -270;
            left.Obstacles.Add(new PxRect(-1176, 1032, -888, 1080));
            left.Obstacles.Add(new PxRect(-200, 1032, -100, 1080));   // 기준선 오른쪽(알림 영역)
            Placement q = BarPlacement.Compute(left);
            Assert.Equal(BarForm.A, q.Form, "negative coordinates: A");
            Assert.Equal(new PxRect(-380, 1032, -276, 1080), q.Window, "negative coordinates: window");
            Assert.Equal(606, q.FreeWidth, "negative coordinates: free width");
        }

        [Test]
        public static void LeftAlignedAppsNearTheTray()
        {
            Placement p = BarPlacement.Compute(Input(Button(0, 48), Button(48, 1500)));
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(1644 - 1506, p.FreeWidth, "free width between the last app button and the tray");
        }

        [Test]
        public static void FreeWidthBoundaries()   // 12.1: 폭과 같을 때 / 1px 모자랄 때
        {
            Assert.Equal(BarForm.A, FormFor(BarSizes.WidthA, null), "A exactly");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA - 1, null), "1px short of A");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthB, null), "B exactly");
            Assert.Equal(BarForm.E, FormFor(BarSizes.WidthB - 1, null), "1px short of B");
            Assert.Equal(BarForm.E, FormFor(BarSizes.WidthE, null), "E exactly");
            Assert.Equal(BarForm.Hidden, FormFor(BarSizes.WidthE - 1, null), "1px short of E");
        }

        [Test]
        public static void TaskbarHeightLimitsTheForm()   // 12.1: 40px → A, 30px → B
        {
            foreach (int height in new[] { 40, 30, 25, 12 })
            {
                PlacementInput input = Input(Button(0, 1000));
                input.Taskbar = new PxRect(0, 1080 - height, 1920, 1080);
                BarForm expected = height >= 40 ? BarForm.A : height >= 13 ? BarForm.B : BarForm.Hidden;
                Assert.Equal(expected, BarPlacement.Compute(input).Form, height + "px taskbar");
            }
            PlacementInput narrow = WithFree(BarSizes.WidthE, null);
            narrow.Taskbar = new PxRect(0, 1054, 1920, 1080);   // 26px: E가 들어간다
            Assert.Equal(BarForm.E, BarPlacement.Compute(narrow).Form, "26px fits E");
            narrow.Taskbar = new PxRect(0, 1055, 1920, 1080);   // 25px: E 내용 높이 26보다 낮다
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(narrow).Form, "25px is too low for E");
        }

        [Test]
        public static void NoBaselineOrVerticalTaskbarHides()   // 7.2.1 3, 7.2.2
        {
            PlacementInput noBaseline = Input();
            noBaseline.BaselineX = null;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(noBaseline).Form, "no baseline");
            PlacementInput vertical = Input();
            vertical.Taskbar = new PxRect(0, 0, 62, 1080);
            vertical.BaselineX = 0;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(vertical).Form, "vertical taskbar");
            PlacementInput noScale = Input();
            noScale.Scale = 0;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(noScale).Form, "unknown scale");
            noScale.Scale = double.NaN;
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(noScale).Form, "NaN scale");
        }

        [Test]
        public static void ReturningToABiggerFormNeedsSlack()   // 7.2.2 깜빡임 방지(12px)
        {
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA, BarForm.B), "from B, exactly A width is not enough");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA + 11, BarForm.B), "11px slack is not enough");
            Assert.Equal(BarForm.A, FormFor(BarSizes.WidthA + 12, BarForm.B), "12px slack");
            Assert.Equal(BarForm.A, FormFor(BarSizes.WidthA, BarForm.A), "staying A needs no slack");
            Assert.Equal(BarForm.B, FormFor(BarSizes.WidthA - 1, BarForm.A), "shrinking needs no slack");
            Assert.Equal(BarForm.Hidden, FormFor(BarSizes.WidthE, BarForm.Hidden), "from hidden, E width is not enough");
            Assert.Equal(BarForm.E, FormFor(BarSizes.WidthE + 12, BarForm.Hidden), "from hidden with slack");
        }

        [Test]
        public static void OffsetXMovesTheWindowLeft()   // 9장
        {
            PlacementInput input = Input(Button(0, 1400));
            input.OffsetX = 20;
            Placement p = BarPlacement.Compute(input);
            Assert.Equal(Right - 20, p.Window.Right, "20px further left");
            Assert.Equal(Right - 20 - 1406, p.FreeWidth, "free width shrinks by the offset");
        }

        [Test]
        public static void ObstaclesNearTheWindowRightEdge()
        {
            // offsetX 틈(창 오른쪽+여백 ~ 기준선) 안에서 시작하는 요소는 창과 겹치지 않으므로 빈 자리를 줄이지 않는다.
            PlacementInput gap = Input(Button(0, 1000), Button(1630, 1648));
            gap.OffsetX = 20;
            Assert.Equal(BarForm.A, BarPlacement.Compute(gap).Form, "element inside the offset gap");
            // 창 오른쪽 끝에 걸친 장애물이 있으면 빈 자리가 없다.
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(Input(Button(0, 1000), Button(1600, 1660))).Form, "element across the window's right edge");
        }

        [Test]
        public static void NoObstaclesWhenUiaFailed()   // 7.2.1 2: Win32 기준선만 있고 겹침 판정은 생략
        {
            Placement p = BarPlacement.Compute(Input());
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(1644 - 6, p.FreeWidth, "free up to the taskbar's left edge");
        }

        [Test]
        public static void Dpi150ScalesEverything()   // 12.1: DPI 150%
        {
            var input = new PlacementInput();
            input.Taskbar = new PxRect(0, 2088, 2880, 2160);   // 72px
            input.Scale = 1.5;
            input.BaselineX = 2475;
            input.Obstacles.Add(new PxRect(0, 2088, 2000, 2160));
            Placement p = BarPlacement.Compute(input);
            Assert.Equal(BarForm.A, p.Form, "A");
            Assert.Equal(2475 - 9, p.Window.Right, "margin 9");
            Assert.Equal(156, p.Window.Width, "width 156");
            Assert.Equal(2466 - 2009, p.FreeWidth, "free width");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - BarSizes.Scaled(BarSizes.WidthA, 1.5), 2160);
            Assert.Equal(BarForm.A, BarPlacement.Compute(input).Form, "A exactly at 150%");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - BarSizes.Scaled(BarSizes.WidthA, 1.5) + 1, 2160);
            Assert.Equal(BarForm.B, BarPlacement.Compute(input).Form, "1px short of A at 150%");

            // 높이 기준도 배율을 곱한다: A 내용 높이 40 × 1.5 = 60
            input.Obstacles[0] = new PxRect(0, 2088, 2000, 2160);
            input.Taskbar = new PxRect(0, 2101, 2880, 2160);   // 59px
            Assert.Equal(BarForm.B, BarPlacement.Compute(input).Form, "59px is too low for A at 150%");
            input.Taskbar = new PxRect(0, 2100, 2880, 2160);   // 60px
            Assert.Equal(BarForm.A, BarPlacement.Compute(input).Form, "60px fits A at 150%");
            input.Taskbar = new PxRect(0, 2088, 2880, 2160);

            // 돌아갈 때 여유도 배율을 곱한다: 12 × 1.5 = 18
            input.Previous = BarForm.B;
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - 156 - 17, 2160);
            Assert.Equal(BarForm.B, BarPlacement.Compute(input).Form, "17px slack is not enough at 150%");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - 156 - 18, 2160);
            Assert.Equal(BarForm.A, BarPlacement.Compute(input).Form, "18px slack at 150%");
            input.Previous = null;

            // offsetX도 배율을 곱한다: 20 × 1.5 = 30
            input.Obstacles[0] = new PxRect(0, 2088, 2000, 2160);
            input.OffsetX = 20;
            Assert.Equal(2475 - 9 - 30, BarPlacement.Compute(input).Window.Right, "offsetX 30 at 150%");
        }
    }
}
