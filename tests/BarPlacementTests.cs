namespace UsageBar.Tests
{
    public static class BarPlacementTests
    {
        // 1920×48 주 작업표시줄(13장 2·6 실측과 같은 크기), 100%, 알림 영역 왼쪽 끝 1650.
        private static readonly PxRect Taskbar = new PxRect(0, 1032, 1920, 1080);
        private const int Baseline = 1650;
        private const int Right = Baseline - 6;   // 창 오른쪽 끝(여백 6)
        private const int Wide = 205;             // 6.1 폭(자물쇠 없음, 2026-12-22 글자 크기 키움)
        private const int Medium = 146;
        private const int MediumLow = 122;        // 작업표시줄이 40px보다 낮을 때의 보통(6.1)
        private const int Narrow = 67;
        private const int WideLocked = 225;       // 자물쇠가 있을 때(6.1)
        private const int MediumLocked = 164;
        private const int MediumLowLocked = 140;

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
        public static void CenterAlignedAppsLeaveRoomForWide()
        {
            // Windows 11 가운데 정렬: 시작·검색·작업 보기와 앱 버튼이 가운데에 있고 오른쪽이 비어 있다.
            Placement p = BarPlacement.Compute(Input(Button(744, 792), Button(792, 840), Button(840, 888), Button(888, 1176)));
            Assert.Equal(BarForm.Wide, p.Form, "wide");
            Assert.Equal(new PxRect(Right - Wide, 1032, Right, 1080), p.Window, "right edge at the baseline, full taskbar height");

            // 보조 모니터가 주 모니터 왼쪽에 있으면 화면 좌표가 음수다(7.4).
            var left = new PlacementInput();
            left.Taskbar = new PxRect(-1920, 1032, 0, 1080);
            left.Scale = 1;
            left.BaselineX = -270;
            left.Obstacles.Add(new PxRect(-1176, 1032, -888, 1080));
            left.Obstacles.Add(new PxRect(-200, 1032, -100, 1080));   // 기준선 오른쪽(알림 영역)
            Placement q = BarPlacement.Compute(left);
            Assert.Equal(BarForm.Wide, q.Form, "negative coordinates: wide");
            Assert.Equal(new PxRect(-276 - Wide, 1032, -276, 1080), q.Window, "negative coordinates: window");
            Assert.Equal(606, q.FreeWidth, "negative coordinates: free width");
        }

        [Test]
        public static void LeftAlignedAppsNearTheTray()
        {
            Placement p = BarPlacement.Compute(Input(Button(0, 48), Button(48, 1478)));
            Assert.Equal(1644 - 1484, p.FreeWidth, "free width between the last app button and the tray");
            Assert.Equal(BarForm.Medium, p.Form, "160px fits medium (146) but not wide (205)");
        }

        [Test]
        public static void FreeWidthBoundaries()   // 12.1: 폭과 같을 때 / 1px 모자랄 때
        {
            Assert.Equal(BarForm.Wide, FormFor(Wide, null), "wide exactly");
            Assert.Equal(BarForm.Medium, FormFor(Wide - 1, null), "1px short of wide");
            Assert.Equal(BarForm.Medium, FormFor(Medium, null), "medium exactly");
            Assert.Equal(BarForm.Narrow, FormFor(Medium - 1, null), "1px short of medium");
            Assert.Equal(BarForm.Narrow, FormFor(Narrow, null), "narrow exactly");
            Assert.Equal(BarForm.Hidden, FormFor(Narrow - 1, null), "1px short of narrow");
        }

        private static Placement LockedFor(int free, BarForm? previous, bool locked)
        {
            return LockedFor(free, previous, locked, false);
        }

        private static Placement LockedFor(int free, BarForm? previous, bool locked, bool lockChanged)
        {
            PlacementInput input = WithFree(free, previous);
            input.Lock = locked;
            input.LockChanged = lockChanged;
            return BarPlacement.Compute(input);
        }

        [Test]
        public static void LockWidensTheForm()   // 6.1, 7.2.2: 자물쇠가 있으면 넓음 225px, 보통 164px, 좁음은 67px 그대로
        {
            Placement wide = LockedFor(WideLocked, null, true);
            Assert.Equal(BarForm.Wide, wide.Form, "locked wide exactly");
            Assert.Equal(new PxRect(Right - WideLocked, 1032, Right, 1080), wide.Window, "locked wide window, right edge at the baseline");
            Placement medium = LockedFor(WideLocked - 1, null, true);
            Assert.Equal(BarForm.Medium, medium.Form, "1px short of locked wide");
            Assert.Equal(MediumLocked, medium.Window.Width, "locked medium width");
            Assert.Equal(BarForm.Medium, LockedFor(MediumLocked, null, true).Form, "locked medium exactly");
            Placement narrow = LockedFor(MediumLocked - 1, null, true);
            Assert.Equal(BarForm.Narrow, narrow.Form, "1px short of locked medium");
            Assert.Equal(Narrow, narrow.Window.Width, "narrow has no lock");
            Assert.Equal(BarForm.Hidden, LockedFor(Narrow - 1, null, true).Form, "1px short of narrow");

            PlacementInput dpi = Input(Button(0, 1000));
            dpi.Scale = 1.5;
            dpi.Lock = true;
            Assert.Equal(338, BarPlacement.Compute(dpi).Window.Width, "locked wide at 150%: 225 x 1.5 = 337.5 -> 338");
        }

        [Test]
        public static void LockChangeChoosesAgain()   // 7.2.2: 자물쇠가 생기거나 없어지면 폭이 바뀌므로 다시 배치한다
        {
            // 넓음(205)으로 있다가 자물쇠가 생기면 빈 자리 215에는 넓음(225)이 들어가지 않아 보통이 된다.
            Assert.Equal(BarForm.Medium, LockedFor(215, BarForm.Wide, true, true).Form, "lock appears, wide no longer fits");
            // 225가 들어가면 넓음 그대로 폭만 늘어난다(작은 단계로 갈 때는 여유를 보지 않는다).
            Placement stays = LockedFor(WideLocked, BarForm.Wide, true, true);
            Assert.Equal(BarForm.Wide, stays.Form, "lock appears, wide still fits");
            Assert.Equal(WideLocked, stays.Window.Width, "wide grows by the lock");
            // 자물쇠가 없어진 그 계산은 여유를 보지 않는다: 같은 빈 자리(215)에서 넓음으로 바로 돌아간다(2026-12-20 결정).
            Assert.Equal(BarForm.Wide, LockedFor(215, BarForm.Medium, false, true).Form, "lock gone, back to wide without slack");
            Assert.Equal(BarForm.Medium, LockedFor(Wide - 1, BarForm.Medium, false, true).Form, "lock gone, wide still does not fit");
            // 자물쇠가 그대로인 다음 계산부터는 다시 12px 여유가 필요하다(깜빡임 방지).
            Assert.Equal(BarForm.Medium, LockedFor(Wide + 11, BarForm.Medium, false).Form, "no lock change, 11px slack is not enough");
            Assert.Equal(BarForm.Wide, LockedFor(Wide + 12, BarForm.Medium, false).Form, "no lock change, 12px slack");
            // 자물쇠가 있는 채로 큰 단계로 돌아갈 때는 자물쇠 폭에 여유를 더한다.
            Assert.Equal(BarForm.Medium, LockedFor(WideLocked + 11, BarForm.Medium, true).Form, "locked, 11px slack is not enough");
            Assert.Equal(BarForm.Wide, LockedFor(WideLocked + 12, BarForm.Medium, true).Form, "locked, 12px slack");
        }

        [Test]
        public static void TaskbarHeightLimitsTheForm()   // 7.2.2: 세 형태 모두 작업표시줄 30px 이상
        {
            foreach (int height in new[] { 48, 40, 30, 29, 12 })
            {
                PlacementInput input = Input(Button(0, 1000));
                input.Taskbar = new PxRect(0, 1080 - height, 1920, 1080);
                BarForm expected = height >= 30 ? BarForm.Wide : BarForm.Hidden;
                Assert.Equal(expected, BarPlacement.Compute(input).Form, height + "px taskbar");
            }
            PlacementInput narrow = WithFree(Narrow, null);
            narrow.Taskbar = new PxRect(0, 1050, 1920, 1080);   // 30px
            Assert.Equal(BarForm.Narrow, BarPlacement.Compute(narrow).Form, "30px fits narrow");
            narrow.Taskbar = new PxRect(0, 1051, 1920, 1080);   // 29px
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(narrow).Form, "29px hides every form");
        }

        [Test]
        public static void LowTaskbarUsesTheSmallMedium()   // 6.1, 7.2.2: 작업표시줄이 40px × 배율보다 낮으면 보통은 예전 폭 122(자물쇠 140)
        {
            foreach (int height in new[] { 30, 39 })
            {
                PlacementInput low = WithFree(MediumLow, null);
                low.Taskbar = new PxRect(0, 1080 - height, 1920, 1080);
                Placement p = BarPlacement.Compute(low);
                Assert.Equal(BarForm.Medium, p.Form, height + "px: small medium fits 122");
                Assert.Equal(MediumLow, p.Window.Width, height + "px: small medium width");
                PlacementInput shortBy1 = WithFree(MediumLow - 1, null);
                shortBy1.Taskbar = low.Taskbar;
                Assert.Equal(BarForm.Narrow, BarPlacement.Compute(shortBy1).Form, height + "px: 1px short of the small medium");
                low.Lock = true;
                Assert.Equal(BarForm.Narrow, BarPlacement.Compute(low).Form, height + "px: locked small medium needs 140");
                PlacementInput locked = WithFree(MediumLowLocked, null);
                locked.Taskbar = low.Taskbar;
                locked.Lock = true;
                Assert.Equal(MediumLowLocked, BarPlacement.Compute(locked).Window.Width, height + "px: locked small medium width");
            }
            PlacementInput full = WithFree(MediumLow, null);
            full.Taskbar = new PxRect(0, 1040, 1920, 1080);   // 40px: 키운 보통(146)이 필요하다
            Assert.Equal(BarForm.Narrow, BarPlacement.Compute(full).Form, "40px: 122 is not enough for medium");
            Assert.Equal(BarForm.Medium, FormFor(Medium, null), "48px: medium 146");

            // WithFree는 100% 여백(6)으로 장애물을 둔다. 150%에서는 여백이 9라 빈 자리가 6px 줄어 그만큼 더한다.
            PlacementInput dpi = WithFree(BarSizes.Scaled(MediumLow, 1.5) + 6, null);
            dpi.Scale = 1.5;
            dpi.Taskbar = new PxRect(0, 1080 - 59, 1920, 1080);   // 59 < 40 × 1.5
            Assert.Equal(BarForm.Medium, BarPlacement.Compute(dpi).Form, "150%, 59px: small medium");
            dpi.Taskbar = new PxRect(0, 1080 - 60, 1920, 1080);
            Assert.Equal(BarForm.Narrow, BarPlacement.Compute(dpi).Form, "150%, 60px: large medium needed");
        }

        [Test]
        public static void TaskbarHeightLimitRoundsDown()   // 7.2.2: 30px × 배율은 내린다(2026-12-20 결정)
        {
            Assert.Equal(30, BarSizes.MinTaskbarHeightAt(1.0), "100%");
            Assert.Equal(37, BarSizes.MinTaskbarHeightAt(1.25), "125%: 37.5 -> 37");
            Assert.Equal(45, BarSizes.MinTaskbarHeightAt(1.5), "150%");
            Assert.Equal(52, BarSizes.MinTaskbarHeightAt(1.75), "175%: 52.5 -> 52");
            Assert.Equal(60, BarSizes.MinTaskbarHeightAt(2.0), "200%");
            Assert.Equal(35, BarSizes.MinTaskbarHeightAt(112 / 96.0), "112 DPI: exactly 35 stays 35");

            foreach (double scale in new[] { 1.25, 1.75 })
            {
                int lowest = scale == 1.25 ? 37 : 52;
                PlacementInput input = Input(Button(0, 1000));
                input.Scale = scale;
                input.Taskbar = new PxRect(0, 1080 - lowest, 1920, 1080);
                Assert.Equal(BarForm.Wide, BarPlacement.Compute(input).Form, lowest + "px fits at " + scale);
                input.Taskbar = new PxRect(0, 1080 - lowest + 1, 1920, 1080);
                Assert.Equal(BarForm.Hidden, BarPlacement.Compute(input).Form, (lowest - 1) + "px is too low at " + scale);
            }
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
            Assert.Equal(BarForm.Medium, FormFor(Wide, BarForm.Medium), "from medium, exactly the wide width is not enough");
            Assert.Equal(BarForm.Medium, FormFor(Wide + 11, BarForm.Medium), "11px slack is not enough");
            Assert.Equal(BarForm.Wide, FormFor(Wide + 12, BarForm.Medium), "12px slack");
            Assert.Equal(BarForm.Wide, FormFor(Wide, BarForm.Wide), "staying wide needs no slack");
            Assert.Equal(BarForm.Medium, FormFor(Wide - 1, BarForm.Wide), "shrinking needs no slack");
            Assert.Equal(BarForm.Hidden, FormFor(Narrow, BarForm.Hidden), "from hidden, the narrow width is not enough");
            Assert.Equal(BarForm.Narrow, FormFor(Narrow + 12, BarForm.Hidden), "from hidden with slack");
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
            Assert.Equal(BarForm.Wide, BarPlacement.Compute(gap).Form, "element inside the offset gap");
            // 창 오른쪽 끝에 걸친 장애물이 있으면 빈 자리가 없다.
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(Input(Button(0, 1000), Button(1600, 1660))).Form, "element across the window's right edge");
        }

        [Test]
        public static void NoObstaclesWhenUiaFailed()   // 7.2.1 2: Win32 기준선만 있고 겹침 판정은 생략
        {
            Placement p = BarPlacement.Compute(Input());
            Assert.Equal(BarForm.Wide, p.Form, "wide");
            Assert.Equal(1644 - 6, p.FreeWidth, "free up to the taskbar's left edge");
        }

        [Test]
        public static void Dpi150ScalesEverything()   // 12.1: DPI 150%
        {
            int wide150 = BarSizes.Scaled(Wide, 1.5);   // 307.5 → 308
            var input = new PlacementInput();
            input.Taskbar = new PxRect(0, 2088, 2880, 2160);   // 72px
            input.Scale = 1.5;
            input.BaselineX = 2475;
            input.Obstacles.Add(new PxRect(0, 2088, 2000, 2160));
            Placement p = BarPlacement.Compute(input);
            Assert.Equal(BarForm.Wide, p.Form, "wide");
            Assert.Equal(2475 - 9, p.Window.Right, "margin 9");
            Assert.Equal(308, p.Window.Width, "width 205 x 1.5 = 307.5 -> 308");
            Assert.Equal(2466 - 2009, p.FreeWidth, "free width");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - wide150, 2160);
            Assert.Equal(BarForm.Wide, BarPlacement.Compute(input).Form, "wide exactly at 150%");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - wide150 + 1, 2160);
            Assert.Equal(BarForm.Medium, BarPlacement.Compute(input).Form, "1px short of wide at 150%");

            // 높이 기준도 배율을 곱한다: 30 × 1.5 = 45
            input.Obstacles[0] = new PxRect(0, 2088, 2000, 2160);
            input.Taskbar = new PxRect(0, 2116, 2880, 2160);   // 44px
            Assert.Equal(BarForm.Hidden, BarPlacement.Compute(input).Form, "44px is too low at 150%");
            input.Taskbar = new PxRect(0, 2115, 2880, 2160);   // 45px
            Assert.Equal(BarForm.Wide, BarPlacement.Compute(input).Form, "45px fits at 150%");
            input.Taskbar = new PxRect(0, 2088, 2880, 2160);

            // 돌아갈 때 여유도 배율을 곱한다: 12 × 1.5 = 18
            input.Previous = BarForm.Medium;
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - wide150 - 17, 2160);
            Assert.Equal(BarForm.Medium, BarPlacement.Compute(input).Form, "17px slack is not enough at 150%");
            input.Obstacles[0] = new PxRect(0, 2088, 2466 - 9 - wide150 - 18, 2160);
            Assert.Equal(BarForm.Wide, BarPlacement.Compute(input).Form, "18px slack at 150%");
            input.Previous = null;

            // offsetX도 배율을 곱한다: 20 × 1.5 = 30
            input.Obstacles[0] = new PxRect(0, 2088, 2000, 2160);
            input.OffsetX = 20;
            Assert.Equal(2475 - 9 - 30, BarPlacement.Compute(input).Window.Right, "offsetX 30 at 150%");
        }
    }
}
