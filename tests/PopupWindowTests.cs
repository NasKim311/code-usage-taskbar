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
