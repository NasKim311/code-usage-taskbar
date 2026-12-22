using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace UsageBar.Tests
{
    // 6.5 직접 그린 메뉴(D5): 배치(항목 높이 26, 구분선, 폭은 가장 긴 항목), 위치(예전 기본 메뉴와 같게),
    // 키보드·마우스 규칙(D5 결정), 틀 색, 체크 표시.
    public static class MenuTests
    {
        private static List<MenuRow> Items(params string[] texts)
        {
            var items = new List<MenuRow>();
            for (int i = 0; i < texts.Length; i++) items.Add(texts[i] == null ? MenuRow.Line() : new MenuRow(i + 1, texts[i], false));
            return items;
        }

        // 배치·키보드·마우스 계산용 예시 모양(9줄): 연결 / 선 / 자동 실행·설정 파일·표시 초기화·데이터 폴더 / 선 / 정보·종료.
        // 2026-12-22 프로그램 폴더 열기를 넣기 전 메뉴 모양이다. 실제 항목·순서는 FromModel이 MenuModel.Build와 비교해 확인한다.
        private static List<MenuRow> ModelShape()
        {
            return Items("a", null, "b", "c", "d", "e", null, "f", "g");
        }

        private static float[] Widths(params float[] widths)
        {
            return widths;
        }

        [Test]
        public static void ArrangeAt100()   // 6.5: 틀 여백 4 + 테두리 1, 항목 26, 항목 사이 2, 구분선 1px(위아래 3·좌우 6)
        {
            List<MenuRow> items = ModelShape();
            MenuGeometry g = MenuLayout.Arrange(items, Widths(100, 0, 140, 80, 60, 90, 0, 30, 30), 8f, 1.0);
            // 폭: 140 + 12 + 8 + 항목 여백 10×2 + 틀 5×2 = 190
            Assert.Equal(new Size(190, 222), g.Card, "card (7 items × 26 + 2 lines × 7 + 8 gaps × 2 + 5 × 2)");
            Assert.Equal(new Rectangle(5, 5, 180, 26), g.Rows[0], "first item");
            Assert.Equal(new Rectangle(11, 36, 168, 1), g.Rows[1], "separator line");
            Assert.Equal(new Rectangle(5, 42, 180, 26), g.Rows[2], "item after separator");
            Assert.Equal(new Rectangle(5, 70, 180, 26), g.Rows[3], "next item (gap 2)");
            Assert.Equal(new Rectangle(5, 191, 180, 26), g.Rows[8], "last item");
            Assert.Equal(217 + 5, g.Card.Height, "bottom padding");
        }

        [Test]
        public static void ArrangeKeepsMinimumWidth()   // 6.5: 186px 이상
        {
            MenuGeometry g = MenuLayout.Arrange(Items("a", "b"), Widths(40, 50), 8f, 1.0);
            Assert.Equal(186, g.Card.Width, "min width");
            Assert.Equal(new Rectangle(5, 5, 176, 26), g.Rows[0], "item fills the card");
            Assert.Equal(5 + 26 + 2 + 26 + 5, g.Card.Height, "height");
        }

        [Test]
        public static void ArrangeAt150()
        {
            List<MenuRow> items = ModelShape();
            MenuGeometry g = MenuLayout.Arrange(items, Widths(150, 0, 210, 120, 90, 135, 0, 45, 45), 12f, 1.5);
            // 폭: 틀 여백 Round(7.5)=8 ×2 + ceil(210 + 18 + 12 + 20×1.5) = 16 + 270 = 286 (최소 279보다 넓음)
            Assert.Equal(new Size(286, 333), g.Card, "card");
            Assert.Equal(new Rectangle(8, 8, 270, 39), g.Rows[0], "first item (5×1.5 = 7.5 → 8, 26×1.5 = 39, right edge mirrors left)");
            Assert.Equal(54, g.Rows[1].Y, "separator line at (5+26+2+3)×1.5 = 54");
            Assert.Equal(1, g.Rows[1].Height, "line is 1px at 150% (floor)");
            Assert.Equal(new Rectangle(8, 63, 270, 39), g.Rows[2], "item after separator at 42×1.5");
        }

        [Test]
        public static void WidthIgnoresCheckState()   // D5 결정: 체크 칸 자리를 늘 둔다
        {
            var on = new List<MenuRow> { new MenuRow(1, "Windows 시작 시 자동 실행", true), new MenuRow(2, "종료", false) };
            var off = new List<MenuRow> { new MenuRow(1, "Windows 시작 시 자동 실행", false), new MenuRow(2, "종료", false) };
            foreach (double scale in new[] { 1.0, 1.5 })
            {
                Assert.Equal(MenuPainter.Arrange(on, scale).Card, MenuPainter.Arrange(off, scale).Card, "same size " + scale);
            }
        }

        [Test]
        public static void ArrangeMeasuresLongestItem()   // 실제 글꼴: 긴 항목이면 186보다 넓어지고, 글자 + 12 + ✓ 폭이 들어간다
        {
            string longText = "statusline 연결 해제 statusline 연결 해제";
            var items = new List<MenuRow> { new MenuRow(1, longText, false), new MenuRow(2, "종료", false) };
            MenuGeometry g = MenuPainter.Arrange(items, 1.0);
            float text = MenuPainter.TextWidth(longText, 1.0);
            float check = MenuPainter.CheckWidth(1.0);
            Assert.True(g.Card.Width > 186, "wider than min: " + g.Card.Width);
            Assert.True(g.Card.Width >= text + 12 + check + 30, "fits text + gap + check + padding: " + g.Card.Width + " vs " + (text + 12 + check + 30));
            Assert.True(g.Card.Width <= Math.Ceiling(text + 12 + check + 30) + 1, "not wider than needed: " + g.Card.Width);
        }

        [Test]
        public static void CheckGapAtEveryScale()   // D5 검토: 반올림 때문에 글자와 ✓ 사이가 12px×배율보다 좁아지지 않는다
        {
            var items = new List<MenuRow> { new MenuRow(1, "Windows 시작 시 자동 실행", true), new MenuRow(2, "종료", false) };
            // 실제로 그리는 배율은 모니터 배율 × 1.3이다(6장 앞 글자 크기 키움).
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75, PopupLayout.ZoomedScale(1.0), PopupLayout.ZoomedScale(1.25), PopupLayout.ZoomedScale(1.5), PopupLayout.ZoomedScale(1.75) })
            {
                MenuGeometry g = MenuPainter.Arrange(items, scale);
                Rectangle row = g.Rows[0];
                float gap = row.Width - 2 * 10 * (float)scale - MenuPainter.CheckWidth(scale) - MenuPainter.TextWidth(items[0].Text, scale);
                Assert.True(gap >= 12 * scale - 1e-3, "gap at " + scale + ": " + gap);
            }
            // 175%: 틀 여백 Round(8.75)=9가 0.25px씩 올라가도 폭에 같은 정수를 더하므로 간격이 21px 그대로다
            MenuGeometry wide = MenuLayout.Arrange(Items("a"), Widths(300), 8f, 1.75);
            Assert.Equal(21f, wide.Rows[0].Width - 35f - 8f - 300f, "175% gap with given widths");
        }

        [Test]
        public static void HitTest()
        {
            MenuGeometry g = MenuLayout.Arrange(ModelShape(), Widths(100, 0, 140, 80, 60, 90, 0, 30, 30), 8f, 1.0);
            Assert.Equal(0, g.HitTest(new Point(10, 10)), "first item");
            Assert.Equal(0, g.HitTest(new Point(184, 30)), "first item bottom-right");
            Assert.Equal(-1, g.HitTest(new Point(10, 32)), "gap between items");
            Assert.Equal(-1, g.HitTest(new Point(50, 36)), "separator");
            Assert.Equal(2, g.HitTest(new Point(50, 42)), "item after separator");
            Assert.Equal(-1, g.HitTest(new Point(2, 10)), "frame padding");
            Assert.Equal(-1, g.HitTest(new Point(-5, -5)), "outside");
            Assert.Equal(8, g.HitTest(new Point(100, 200)), "last item");
        }

        [Test]
        public static void ContainsCard()
        {
            MenuGeometry g = MenuLayout.Arrange(Items("a"), Widths(10), 8f, 1.0);
            Assert.True(g.Contains(new Point(0, 0)), "top-left");
            Assert.True(g.Contains(new Point(185, 35)), "bottom-right");
            Assert.False(g.Contains(new Point(186, 10)), "right of card");
            Assert.False(g.Contains(new Point(10, -1)), "above card");
        }

        [Test]
        public static void StepSkipsSeparatorsAndWraps()   // D5 결정: 고름 없이 시작, ↓ 첫 항목, ↑ 마지막 항목, 끝에서 넘어감
        {
            List<MenuRow> items = ModelShape();
            Assert.Equal(0, MenuLayout.Step(items, -1, true), "down from none");
            Assert.Equal(8, MenuLayout.Step(items, -1, false), "up from none");
            Assert.Equal(2, MenuLayout.Step(items, 0, true), "down skips separator");
            Assert.Equal(0, MenuLayout.Step(items, 2, false), "up skips separator");
            Assert.Equal(7, MenuLayout.Step(items, 5, true), "down skips second separator");
            Assert.Equal(0, MenuLayout.Step(items, 8, true), "down wraps");
            Assert.Equal(8, MenuLayout.Step(items, 0, false), "up wraps");
            Assert.Equal(-1, MenuLayout.Step(Items(null, null), -1, true), "only separators");
            Assert.Equal(-1, MenuLayout.Step(new List<MenuRow>(), -1, false), "empty");
            Assert.Equal(1, MenuLayout.Step(Items(null, "a", null), 1, true), "single item stays");
        }

        [Test]
        public static void PlaceLikeWindowsMenu()   // D5 결정: 왼쪽 위를 커서에, 넘치면 뒤집기, 그래도 넘치면 모니터 안으로
        {
            var monitor = new PxRect(0, 0, 1920, 1080);
            Assert.Equal(new PxRect(500, 300, 690, 522), MenuLayout.Place(500, 300, monitor, 190, 222), "fits below-right");
            Assert.Equal(new PxRect(1500, 818, 1690, 1040), MenuLayout.Place(1500, 1040, monitor, 190, 222), "bottom taskbar: opens up");
            Assert.Equal(new PxRect(1710, 300, 1900, 522), MenuLayout.Place(1900, 300, monitor, 190, 222), "right edge: opens left");
            Assert.Equal(new PxRect(1720, 858, 1910, 1080 - 2), MenuLayout.Place(1910, 1078, monitor, 190, 220), "corner: up and left");
            Assert.Equal(new PxRect(0, 0, 190, 222), MenuLayout.Place(100, 100, new PxRect(0, 0, 150, 200), 190, 222), "larger than monitor: left-top");
            Assert.Equal(new PxRect(0, 100, 190, 322), MenuLayout.Place(100, 100, new PxRect(0, 0, 250, 1080), 190, 222), "flipped left goes off: pulled in");
            var left = new PxRect(-1920, 0, 0, 1080);
            Assert.Equal(new PxRect(-200, 818, -10, 1040), MenuLayout.Place(-10, 1040, left, 190, 222), "monitor on the left (negative x)");
        }

        [Test]
        public static void MenuStyleColors()   // 6.5 틀: 다크는 시안, 라이트는 패널 라이트(6.7)
        {
            PopupStyle dark = PopupStyle.Menu(false);
            Assert.Equal(BarTheme.Alpha(0.94, 0x262626), dark.Background, "dark background");
            Assert.Equal(BarTheme.Alpha(0.10, 0xFFFFFF), dark.Border, "dark border");
            Assert.Equal(BarTheme.Alpha(0.08, 0xFFFFFF), dark.Separator, "dark separator");
            Assert.Equal(8f, dark.Radius, "radius");
            Assert.Equal(14f, dark.ShadowY, "dark shadow y");
            Assert.Equal(32f, dark.ShadowBlur, "dark shadow blur");
            Assert.Equal(BarTheme.Alpha(0.55, 0x000000), dark.Shadow, "dark shadow");
            PopupStyle light = PopupStyle.Menu(true);
            Assert.Equal(BarTheme.Alpha(0.94, 0xFAFAFA), light.Background, "light background");
            Assert.Equal(BarTheme.Alpha(0.08, 0x000000), light.Border, "light border");
            Assert.Equal(BarTheme.Alpha(0.08, 0x000000), light.Separator, "light separator");
            Assert.Equal(16f, light.ShadowY, "light shadow y");
            Assert.Equal(40f, light.ShadowBlur, "light shadow blur");
            Assert.Equal(BarTheme.Alpha(0.14, 0x000000), light.Shadow, "light shadow");
            Assert.Equal(BarTheme.Alpha(0.08, 0xFFFFFF), MenuPainter.HoverColor(false), "dark hover");
            Assert.Equal(BarTheme.Alpha(0.06, 0x000000), MenuPainter.HoverColor(true), "light hover");
            Assert.Equal(BarTheme.Rgb(0x60CDFF), MenuPainter.CheckColor(false), "dark check");
            Assert.Equal(BarTheme.Rgb(0x0067C0), MenuPainter.CheckColor(true), "light check");
        }

        [Test]
        public static void KeyboardRules()   // D5 결정: Enter 실행, Esc·Alt 닫기, 고른 것이 없으면 Enter는 아무 일 없음
        {
            var state = new MenuState(ModelShape());
            Assert.Equal(-1, state.Selected, "starts with nothing selected");
            Assert.Equal(MenuAction.None, state.Key(MenuState.VkReturn).Kind, "enter with nothing selected");
            Assert.Equal(MenuAction.None, state.Key(MenuState.VkDown).Kind, "down");
            Assert.Equal(0, state.Selected, "first item");
            state.Key(MenuState.VkDown);
            Assert.Equal(2, state.Selected, "skips separator");
            MenuAction choose = state.Key(MenuState.VkReturn);
            Assert.Equal(MenuAction.Choose, choose.Kind, "enter chooses");
            Assert.Equal(3, choose.Id, "chosen id is the item's id");
            Assert.Equal(MenuAction.Close, new MenuState(ModelShape()).Key(MenuState.VkEscape).Kind, "esc closes");
            Assert.Equal(MenuAction.Close, new MenuState(ModelShape()).Key(MenuState.VkMenu).Kind, "alt closes");
            Assert.Equal(MenuAction.None, new MenuState(ModelShape()).Key(0x79).Kind, "f10 does nothing (D5: only Esc and Alt close)");
            var other = new MenuState(ModelShape());
            Assert.Equal(MenuAction.None, other.Key(0x41).Kind, "letters do nothing (no access keys)");
            Assert.Equal(-1, other.Selected, "still nothing selected");
            var up = new MenuState(ModelShape());
            up.Key(MenuState.VkUp);
            Assert.Equal(8, up.Selected, "up selects the last item");
        }

        [Test]
        public static void MouseRules()   // D5 결정: 올리면 고름, 나가면 풀림, 항목 위에서 단추를 놓으면 실행, 구분선·여백은 무시, 카드 밖을 누르면 닫기
        {
            var state = new MenuState(ModelShape());
            state.Move(3);
            Assert.Equal(3, state.Selected, "hover selects");
            state.Move(1);
            Assert.Equal(-1, state.Selected, "over a separator: nothing selected");
            state.Move(4);
            state.Leave();
            Assert.Equal(-1, state.Selected, "leaving clears");
            Assert.Equal(MenuAction.None, state.Release(1).Kind, "release on separator does nothing");
            Assert.Equal(MenuAction.None, state.Release(-1).Kind, "release on padding does nothing");
            MenuAction choose = state.Release(7);
            Assert.Equal(MenuAction.Choose, choose.Kind, "release on item chooses");
            Assert.Equal(8, choose.Id, "id");
            Assert.Equal(MenuAction.None, state.Press(true).Kind, "press inside the card keeps it open");
            Assert.Equal(MenuAction.Close, state.Press(false).Kind, "press on the shadow (outside the card) closes");
            var keyboard = new MenuState(ModelShape());
            keyboard.Key(MenuState.VkDown);
            keyboard.Move(-1);
            Assert.Equal(-1, keyboard.Selected, "mouse over padding clears keyboard selection");
        }

        [Test]
        public static void FromModel()   // 항목·순서는 MenuModel 그대로(6.5)
        {
            List<MenuEntry> entries = MenuModel.Build(ConnectionState.Connected, true, Strings.For(Lang.Ko));
            List<MenuRow> items = MenuRow.From(entries);
            Assert.Equal(entries.Count, items.Count, "count");
            for (int i = 0; i < entries.Count; i++)
            {
                Assert.Equal(entries[i].IsSeparator, items[i].Separator, "separator " + i);
                if (entries[i].IsSeparator) continue;
                Assert.Equal((int)entries[i].Command, items[i].Id, "id " + i);
                Assert.Equal(entries[i].Text, items[i].Text, "text " + i);
                Assert.Equal(entries[i].Checked, items[i].Checked, "checked " + i);
            }
        }

        [Test]
        public static void PaintsCheckAndHover()   // 체크 표시는 오른쪽 끝(파랑), 고른 항목은 호버 배경
        {
            foreach (bool light in new[] { false, true })
            {
                var items = new List<MenuRow> { new MenuRow(1, "Windows 시작 시 자동 실행", true), new MenuRow(2, "설정 파일 열기", false), new MenuRow(3, "종료", false) };
                double scale = 1.5;
                MenuGeometry g = MenuPainter.Arrange(items, scale);
                Padding margin = PopupPainter.ShadowMargin(PopupStyle.Menu(light), scale);
                using (Bitmap bitmap = MenuPainter.Paint(items, 2, light, scale))
                {
                    Assert.Equal(new Size(g.Card.Width + margin.Horizontal, g.Card.Height + margin.Vertical), bitmap.Size, "bitmap holds card + shadow " + light);
                    Color check = MenuPainter.CheckColor(light);
                    Assert.True(HasColorNear(bitmap, CheckZone(g.Rows[0], scale, margin), check), "checked row shows ✓ " + light);
                    Assert.False(HasColorNear(bitmap, CheckZone(g.Rows[1], scale, margin), check), "unchecked row has no ✓ " + light);
                    Color plain = bitmap.GetPixel(margin.Left + g.Rows[1].Right - 3, margin.Top + g.Rows[1].Top + g.Rows[1].Height / 2);
                    Color hovered = bitmap.GetPixel(margin.Left + g.Rows[2].Right - 3, margin.Top + g.Rows[2].Top + g.Rows[2].Height / 2);
                    Assert.True(plain.ToArgb() != hovered.ToArgb(), "selected row has hover background " + light);
                }
            }
        }

        // 항목 오른쪽 여백 10px 안쪽의 체크 칸(14px 폭)
        private static Rectangle CheckZone(Rectangle row, double scale, Padding margin)
        {
            int right = margin.Left + row.Right - (int)(10 * scale);
            int width = (int)(14 * scale);
            return new Rectangle(right - width, margin.Top + row.Top, width, row.Height);
        }

        private static bool HasColorNear(Bitmap bitmap, Rectangle zone, Color target)
        {
            for (int y = zone.Top; y < zone.Bottom; y++)
            {
                for (int x = zone.Left; x < zone.Right; x++)
                {
                    Color c = bitmap.GetPixel(x, y);
                    if (c.A > 200 && Math.Abs(c.R - target.R) < 40 && Math.Abs(c.G - target.G) < 40 && Math.Abs(c.B - target.B) < 40) return true;
                }
            }
            return false;
        }
    }
}
