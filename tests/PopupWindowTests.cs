using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace UsageBar.Tests
{
    // 위쪽 창(PopupWindow)의 키보드. 메뉴(6.5)·패널(6.7)처럼 뜰 때 활성 창이 되는 창은
    // WinForms 메시지 루프를 지나도 Esc·화살표·Enter를 WM_KEYDOWN으로 받아야 한다.
    // WinForms는 컨트롤이 아닌 창으로 가는 키 메시지를 IsDialogMessage에 넘기는데, 창이 모든 키를 원한다고 답하지 않으면
    // Esc는 WM_COMMAND(IDCANCEL)로, 화살표·Enter는 대화상자 이동으로 바뀌어 창까지 오지 않는다(D6 Step 4: 패널 Esc가 안 됨).
    public static class PopupWindowTests
    {
        private const int VkEscape = 0x1B;
        private const int VkReturn = 0x0D;
        private const int VkUp = 0x26;
        private const int VkDown = 0x28;

        [Test]
        public static void ActivatePopupGetsKeysThroughWinFormsLoop()
        {
            using (var owner = new OwnerWindow())
            using (var popup = new PopupWindow(owner, false, true))
            {
                var received = new List<int>();
                popup.Handler = delegate(ref Message m)
                {
                    if (m.Msg == Native.WM_KEYDOWN) received.Add(unchecked((int)m.WParam.ToInt64()));
                    return false;
                };
                foreach (int key in new[] { VkEscape, VkDown, VkUp, VkReturn })
                {
                    Assert.True(Native.PostMessage(popup.Handle, (uint)Native.WM_KEYDOWN, new IntPtr(key), IntPtr.Zero), "PostMessage " + key);
                }
                Application.DoEvents();
                Assert.Equal("1B,28,26,0D", string.Join(",", received.ConvertAll(k => k.ToString("X2")).ToArray()), "WM_KEYDOWN이 창에 온 키(Esc, 아래, 위, Enter)");
            }
        }

        // 메뉴·패널의 그림자는 마우스가 통과하는 별도 창이다(D6 검토 결정). 그림자가 작업표시줄·미니 창을 덮어도 클릭은 그 아래로 간다.
        // 카드 창만 마우스·키보드를 받고 활성 창이 된다. (창을 띄우면 테스트가 활성 창을 가져가므로 창 모양과 자리 계산만 본다.)
        [Test]
        public static void ShadowWindowLetsClicksThrough()
        {
            using (var owner = new OwnerWindow())
            using (var popup = new ShadowedPopup(owner))
            {
                uint shadow = unchecked((uint)Native.GetWindowLong(popup.ShadowHandle, Native.GWL_EXSTYLE));
                uint card = unchecked((uint)Native.GetWindowLong(popup.Handle, Native.GWL_EXSTYLE));
                Assert.True((shadow & Native.WS_EX_TRANSPARENT) != 0, "shadow lets the mouse through");
                Assert.True((shadow & Native.WS_EX_NOACTIVATE) != 0, "shadow never activates");
                Assert.True((card & Native.WS_EX_TRANSPARENT) == 0, "card takes the mouse");
                Assert.True((card & Native.WS_EX_NOACTIVATE) == 0, "card activates (keyboard)");
            }
        }

        [Test]
        public static void PopupsZoomTheMonitorScale()   // 6장 앞 글자 크기 키움(2026-12-22): 툴팁·메뉴·패널은 모니터 배율 × 1.3
        {
            Assert.Equal(1.3, PopupLayout.Zoom, "zoom");
            Assert.Equal(1.3, PopupLayout.ZoomedScale(1.0), "100%");
            Assert.True(Math.Abs(PopupLayout.ZoomedScale(1.25) - 1.625) < 1e-9, "125% -> 1.625");
            Assert.True(Math.Abs(PopupLayout.ZoomedScale(1.5) - 1.95) < 1e-9, "150% -> 1.95");
            // 카드도 1.3배로 커진다(툴팁 폭 206 → 약 268).
            Size baseCard = TooltipPainter.Measure(SampleTip(), 1.0);
            Size zoomed = TooltipPainter.Measure(SampleTip(), PopupLayout.ZoomedScale(1.0));
            Assert.True(Math.Abs(zoomed.Width - baseCard.Width * 1.3) <= 3, "tooltip width x 1.3: " + baseCard.Width + " -> " + zoomed.Width);
            Assert.True(Math.Abs(zoomed.Height - baseCard.Height * 1.3) <= 3, "tooltip height x 1.3: " + baseCard.Height + " -> " + zoomed.Height);
        }

        // 10단계 Step 3(F3): 툴팁·패널의 작업표시줄 간격은 1.3배 하지 않고 모니터 배율로만 잰다(6장 앞, 6.4·6.7).
        [Test]
        public static void PopupGapUsesTheMonitorScaleNotTheZoom()
        {
            var taskbar = new PxRect(0, 1352, 2560, 1440);
            var monitor = new PxRect(0, 0, 2560, 1440);
            var anchor = new PxRect(2000, 1352, 2200, 1440);
            double[] scales = { 1.0, 1.25, 1.5, 1.75, 2.0 };
            int[] gaps = { 10, 13, 15, 18, 20 };
            for (int i = 0; i < scales.Length; i++)
            {
                PxRect at = PopupLayout.PlaceNearTaskbar(anchor, taskbar, monitor, monitor, 300, 200, 10, scales[i]);
                Assert.Equal(taskbar.Top - gaps[i], at.Bottom, "gap at " + scales[i] + " is 10 x monitor scale, not x 1.3");
            }
            var top = new PxRect(0, 0, 2560, 88);
            Assert.Equal(88 + 18, PopupLayout.PlaceNearTaskbar(new PxRect(2000, 0, 2200, 88), top, monitor, monitor, 300, 200, 10, 1.75).Top, "below at 175%");
            Assert.Equal(10, TooltipPainter.Gap, "tooltip gap (6.4)");
            Assert.Equal(10, PanelPainter.Gap, "panel gap (6.7)");
        }

        // 툴팁 자리(10단계 Step 3): 카드·그림자는 모니터 배율 × 1.3, 작업표시줄 간격은 모니터 배율로만 잰다(6장 앞, 6.4).
        [Test]
        public static void TooltipPlaceZoomsTheCardNotTheGap()
        {
            var monitor = new PxRect(0, 0, 2560, 1440);
            var bottomBar = new PxRect(0, 1352, 2560, 1440);
            var topBar = new PxRect(0, 0, 2560, 88);
            Check(bottomBar, new PxRect(0, 0, 2560, 1352), new PxRect(2000, 1352, 2200, 1440), 1.0, 10, true);
            Check(bottomBar, new PxRect(0, 0, 2560, 1352), new PxRect(2000, 1352, 2200, 1440), 1.5, 15, true);
            Check(topBar, new PxRect(0, 88, 2560, 1440), new PxRect(2000, 0, 2200, 88), 1.75, 18, false);
        }

        private static void Check(PxRect taskbar, PxRect work, PxRect anchor, double monitorScale, int gap, bool atBottom)
        {
            foreach (bool light in new[] { false, true })
            {
                var target = new TipTarget();
                target.Content = SampleTip();
                target.Theme = light ? BarTheme.Light : BarTheme.Dark;
                target.Scale = monitorScale;
                target.Anchor = anchor;
                target.Taskbar = taskbar;
                target.Monitor = new PxRect(0, 0, 2560, 1440);
                target.Work = work;
                double scale;
                PxRect card;
                PxRect window = TooltipPainter.Place(target, out scale, out card);
                string at = monitorScale + (light ? " light" : " dark");
                Assert.True(Math.Abs(scale - PopupLayout.ZoomedScale(monitorScale)) < 1e-9, "drawn at x 1.3: " + at);
                Size size = TooltipPainter.Measure(target.Content, PopupLayout.ZoomedScale(monitorScale));
                Assert.Equal(size.Width, card.Width, "card width at x 1.3: " + at);
                Assert.Equal(size.Height, card.Height, "card height at x 1.3: " + at);
                if (atBottom) Assert.Equal(taskbar.Top - gap, card.Bottom, "gap above the taskbar: " + at);
                else Assert.Equal(taskbar.Bottom + gap, card.Top, "gap below the taskbar: " + at);
                Assert.Equal(anchor.Right, card.Right, "right edges aligned: " + at);
                Padding margin = PopupPainter.ShadowMargin(PopupStyle.Tooltip(light), PopupLayout.ZoomedScale(monitorScale));
                Assert.Equal(new PxRect(card.Left - margin.Left, card.Top - margin.Top, card.Right + margin.Right, card.Bottom + margin.Bottom), window,
                    "window = card + shadow at x 1.3: " + at);
            }
        }

        private static TooltipContent SampleTip()
        {
            var content = new TooltipContent();
            var row = new TipRow();
            row.Kind = TipRowKind.Limit;
            row.FiveHour = true;
            row.Level = BarLevel.Normal;
            row.Label = "5시간 한도";
            row.Value = "68% (1h20m)";
            content.Rows.Add(row);
            content.Footer.Add("마지막 갱신: 3분 전");
            return content;
        }

        [Test]
        public static void ImageCacheKeepsOnePicturePerKey()   // 6.8, 전체 검토 F1: 패널은 열기 장면·열림 끝·닫기 장면에 이 캐시의 같은 그림을 쓴다
        {
            int painted = 0;
            Func<Bitmap> paint = () => { painted++; return new Bitmap(40, 30); };
            using (var cache = new PopupImageCache())
            {
                // 열기 움직임: 장면마다 같은 key → 한 번만 그린다
                Bitmap first = cache.Get("k", paint);
                for (int i = 0; i < 12; i++) Assert.True(cache.Get("k", paint) == first, "same bitmap while opening");
                Assert.Equal(1, painted, "painted once while opening");
                // 열림 끝: PopupWindow.Show가 쓰고 버릴 사본. 버려도 보관한 그림은 그대로다
                first.SetPixel(3, 2, Color.FromArgb(200, 10, 20, 30));
                using (Bitmap copy = PopupImageCache.CopyOf(cache.Get("k", paint)))
                {
                    Assert.False(copy == first, "a separate copy");
                    Assert.Equal(first.Size, copy.Size, "copy size");
                    Assert.Equal(first.GetPixel(3, 2), copy.GetPixel(3, 2), "copy has the same pixels");
                }
                Assert.Equal(40, first.Width, "kept bitmap still usable after the copy is disposed");
                // 닫기 움직임: 다시 그리지 않는다
                for (int i = 0; i < 12; i++) cache.Get("k", paint);
                Assert.Equal(1, painted, "painted once for open + close");
                // 열린 동안 내용이 바뀌면 다시 그려 보관하고, 닫을 때 그 그림을 쓴다
                using (PopupImageCache.CopyOf(cache.Get("k2", paint))) { }
                Assert.Equal(2, painted, "repainted for new content");
                cache.Get("k2", paint);
                Assert.Equal(2, painted, "closing uses the new picture");
                // 버리면(Vanish) 다음 열기에서 다시 그린다
                cache.Drop();
                cache.Get("k2", paint);
                Assert.Equal(3, painted, "painted again after drop");
                // 그리다 실패하면 아무것도 남기지 않고(예전 그림도 버림), 다음에 같은 key로 다시 그린다
                bool threw = false;
                try { cache.Get("k3", () => { throw new InvalidOperationException("paint failed"); }); }
                catch (InvalidOperationException) { threw = true; }
                Assert.True(threw, "paint failure goes to the caller");
                cache.Get("k3", paint);
                Assert.Equal(4, painted, "painted again after a failure");
            }
        }

        [Test]
        public static void ShadowRectWrapsTheCard()   // 그림자 창 = 카드 + ShadowMargin, 카드 창 = 카드 사각형
        {
            var card = new PxRect(1000, 500, 1404, 820);
            Padding m = PopupPainter.ShadowMargin(PopupStyle.MenuDark, 1.5);
            PxRect rect = ShadowedPopup.ShadowRect(card, PopupStyle.MenuDark, 1.5);
            Assert.Equal(new PxRect(1000 - m.Left, 500 - m.Top, 1404 + m.Right, 820 + m.Bottom), rect, "card plus margin");
        }

        [Test]
        public static void SplitPaintMatchesOnePiece()   // 그림자 비트맵 위에 카드 비트맵을 겹치면 한 장으로 그린 것(Paint)과 같다
        {
            var size = new Size(186, 120);
            foreach (PopupStyle style in new[] { PopupStyle.MenuDark, PopupStyle.TooltipLight })
            {
                Padding m = PopupPainter.ShadowMargin(style, 1.25);
                using (Bitmap whole = PopupPainter.Paint(size, style, 1.25, null))
                using (Bitmap shadow = PopupPainter.PaintShadow(size, style, 1.25))
                using (Bitmap card = PopupPainter.PaintCard(size, style, 1.25, null))
                {
                    Assert.Equal(whole.Size, shadow.Size, "shadow bitmap = card + margin");
                    Assert.Equal(size, card.Size, "card bitmap = card only");
                    Assert.Equal(0, shadow.GetPixel(m.Left + size.Width / 2, m.Top + size.Height / 2).A, "shadow leaves the card clear");
                    Assert.Equal(whole.GetPixel(m.Left + size.Width / 2, m.Top + size.Height + 8), shadow.GetPixel(m.Left + size.Width / 2, m.Top + size.Height + 8), "below the card: shadow only");
                    // 반투명 배경은 GDI+가 겹칠 때 미리 곱한 알파로 한 번 반올림해 1 차이가 날 수 있다
                    Color a = whole.GetPixel(m.Left + size.Width / 2, m.Top + size.Height / 2), b = card.GetPixel(size.Width / 2, size.Height / 2);
                    Assert.True(Math.Abs(a.A - b.A) <= 1 && Math.Abs(a.R - b.R) <= 1 && Math.Abs(a.G - b.G) <= 1 && Math.Abs(a.B - b.B) <= 1, "card center: card only " + a + " " + b);
                    Assert.Equal(0, card.GetPixel(0, 0).A, "rounded corner of the card bitmap is clear");
                }
            }
        }
    }
}
