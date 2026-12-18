using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace UsageBar.Tests
{
    // 설계서 6.1 미니 창 3종(넓음·보통·좁음), 6.3 색, 8장 상태.
    // 픽셀 위치는 100% 배율·작업표시줄 48px 기준이다: 알약 높이 34px, 위 7px(y 7~40), 세로 가운데 y 24.
    public static class BarPainterTests
    {
        private const long Now = 1796955210;
        private const int TaskbarHeight = 48;

        private static UsageSnapshot Snapshot(double five, double seven)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 60;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + 4800);          // 1h20m
            s.SevenDay = new LimitWindow(seven, Now + 3 * 86400);   // 3d0h
            return s;
        }

        private static BarModel Model(UsageSnapshot snapshot)
        {
            return BarModel.From(snapshot, Now, 80, 30);
        }

        private static Bitmap Paint(BarForm form, BarModel model, BarTheme theme)
        {
            return Paint(form, model, theme, TaskbarHeight, false);
        }

        private static Bitmap Paint(BarForm form, BarModel model, BarTheme theme, int taskbarHeight, bool hover)
        {
            return BarPainter.Paint(form, model, theme, 1.0, BarSizes.Width(form, model.Lock), taskbarHeight, hover);
        }

        private static Color Rgb(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        private static void SameColor(Color expected, Color actual, string message)
        {
            Assert.Equal(expected.ToArgb().ToString("X8"), actual.ToArgb().ToString("X8"), message);
        }

        private static bool Near(Color actual, Color expected, int tolerance)
        {
            return actual.A == 255 && Math.Abs(actual.R - expected.R) <= tolerance
                && Math.Abs(actual.G - expected.G) <= tolerance && Math.Abs(actual.B - expected.B) <= tolerance;
        }

        // 빨간 자물쇠 선(안티에일리어싱이라 덜 진한 픽셀도 있다)을 찾는다.
        private static bool HasReddish(Bitmap bitmap, Rectangle area)
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                for (int x = area.Left; x < area.Right; x++)
                {
                    Color c = bitmap.GetPixel(x, y);
                    if (c.A >= 150 && c.R > 200 && c.G < 150 && c.B < 150) return true;
                }
            }
            return false;
        }

        private static int MinAlpha(Bitmap bitmap)
        {
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int min = 255;
                var row = new byte[data.Width * 4];
                for (int y = 0; y < data.Height; y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                    for (int i = 3; i < row.Length; i += 4)
                    {
                        if (row[i] < min) min = row[i];
                    }
                }
                return min;
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        [Test]
        public static void SizesFollowSpec()   // 6.1, 7.2.2
        {
            Assert.Equal(171, BarSizes.Width(BarForm.Wide, false), "wide");
            Assert.Equal(191, BarSizes.Width(BarForm.Wide, true), "wide with lock (+13 +7)");
            Assert.Equal(122, BarSizes.Width(BarForm.Medium, false), "medium");
            Assert.Equal(140, BarSizes.Width(BarForm.Medium, true), "medium with lock (+12 +6)");
            Assert.Equal(61, BarSizes.Width(BarForm.Narrow, false), "narrow");
            Assert.Equal(61, BarSizes.Width(BarForm.Narrow, true), "narrow has no lock");
            Assert.Equal(0, BarSizes.Width(BarForm.Hidden, false), "hidden");
            Assert.Equal(214, BarSizes.Scaled(171, 1.25), "213.75 rounds to 214");
            Assert.Equal(8, BarSizes.Scaled(6, 1.25), "7.5 rounds up");
            Assert.Equal(30, BarSizes.MinTaskbarHeight, "7.2.2: forms need a 30px taskbar");
            Assert.True(BarForm.Hidden < BarForm.Narrow && BarForm.Narrow < BarForm.Medium && BarForm.Medium < BarForm.Wide, "small to big (7.2.2 return slack)");
        }

        [Test]
        public static void PillHeightShrinksOnLowTaskbars()   // 6.1 결정 10
        {
            Assert.Equal(34, BarSizes.PillHeight(48, 1.0), "48px taskbar");
            Assert.Equal(34, BarSizes.PillHeight(40, 1.0), "40px taskbar keeps 34");
            Assert.Equal(33, BarSizes.PillHeight(39, 1.0), "39px: taskbar - 6");
            Assert.Equal(24, BarSizes.PillHeight(30, 1.0), "30px: Windows 10 small buttons");
            Assert.Equal(51, BarSizes.PillHeight(72, 1.5), "150%: 34 x 1.5");
            Assert.Equal(51, BarSizes.PillHeight(60, 1.5), "150%: 60 = 40 x 1.5 keeps full height");
            Assert.Equal(50, BarSizes.PillHeight(59, 1.5), "150%: 59 - 9");
        }

        [Test]
        public static void PillFollowsTheWorseLimit()   // 6.3, D2 결정
        {
            Assert.Equal(PillLevel.Normal, Model(Snapshot(68, 41)).Pill, "both normal: blue");
            Assert.Equal(PillLevel.Normal, Model(Snapshot(79.6, 41)).Pill, "79.6 -> 79 stays normal");
            Assert.Equal(PillLevel.Danger, Model(Snapshot(86, 48)).Pill, "5h danger");
            Assert.Equal(PillLevel.Danger, Model(Snapshot(20, 80)).Pill, "7d danger");
            Assert.Equal(PillLevel.Limit, Model(Snapshot(86, 100)).Pill, "limit beats danger");
            Assert.True(Model(Snapshot(86, 100)).Lock, "lock when a limit is at 100%");
            Assert.False(Model(Snapshot(99.9, 41)).Lock, "99.9 -> 99 has no lock");
            Assert.Equal(PillLevel.Gray, Model(null).Pill, "not connected or no data");
            Assert.Equal(PillLevel.Gray, Model(new UsageSnapshot()).Pill, "N/A");
            UsageSnapshot empty = Snapshot(1, 1);
            empty.FiveHour = null;
            empty.SevenDay = null;
            Assert.Equal(PillLevel.Gray, Model(empty).Pill, "both windows empty");
            UsageSnapshot oneEmpty = Snapshot(68, 1);
            oneEmpty.SevenDay = null;
            Assert.Equal(PillLevel.Normal, Model(oneEmpty).Pill, "one window empty follows the other");
            UsageSnapshot expired = Snapshot(81, 41);
            expired.FiveHour = new LimitWindow(81, Now - 1);
            expired.SevenDay = null;
            Assert.Equal(PillLevel.Normal, Model(expired).Pill, "expired + no data is blue (D2 결정)");
            expired.SevenDay = new LimitWindow(100, Now - 1);
            Assert.Equal(PillLevel.Normal, Model(expired).Pill, "both expired is blue");
            Assert.False(Model(expired).Lock, "an expired 100% has no lock");
        }

        [Test]
        public static void ThemeColorsFollowSpec()   // 6.3
        {
            BarTheme d = BarTheme.Dark;
            BarTheme l = BarTheme.Light;
            SameColor(Rgb(0x0078D4), d.Five.BarStart, "dark 5h bar start");
            SameColor(Rgb(0x60CDFF), d.Five.BarEnd, "dark 5h bar end");
            SameColor(Rgb(0x60CDFF), d.Five.Accent, "dark 5h accent");
            SameColor(Rgb(0x3A9634), d.Seven.BarStart, "dark 7d bar start");
            SameColor(Rgb(0x6CCB5F), d.Seven.Accent, "dark 7d accent");
            SameColor(Rgb(0xD98A16), d.Danger.BarStart, "dark danger bar start");
            SameColor(Rgb(0xF7B93E), d.Danger.Accent, "dark danger accent");
            SameColor(Rgb(0xD9383A), d.Limit.BarStart, "dark limit bar start");
            SameColor(Rgb(0xFF6B6B), d.Limit.Accent, "dark limit accent");
            SameColor(Rgb(0x0067C0), l.Five.BarStart, "light 5h bar start");
            SameColor(Rgb(0x2B88D8), l.Five.BarEnd, "light 5h bar end");
            SameColor(Rgb(0x0067C0), l.Five.Accent, "light 5h accent");
            SameColor(Rgb(0x2D9C2D), l.Seven.BarEnd, "light 7d bar end");
            SameColor(Rgb(0x107C10), l.Seven.Accent, "light 7d accent");
            SameColor(Rgb(0xF2B705), l.Danger.BarEnd, "light danger bar end");
            SameColor(Rgb(0x9D5D00), l.Danger.Accent, "light danger accent");
            SameColor(Rgb(0xE04B3D), l.Limit.BarEnd, "light limit bar end");
            SameColor(Rgb(0xC42B1C), l.Limit.Accent, "light limit accent");

            SameColor(Rgb(0xFFFFFF), d.Text, "dark text");
            SameColor(Rgb(0xC5C5C5), d.Secondary, "dark secondary");
            SameColor(Rgb(0x8A8A8A), d.Muted, "dark muted");
            SameColor(Rgb(0x1A1A1A), l.Text, "light text");
            SameColor(Rgb(0x5C5C5C), l.Secondary, "light secondary");
            SameColor(Rgb(0x767676), l.Muted, "light muted");

            SameColor(Color.FromArgb(36, 255, 255, 255), d.Track, "dark track 0.14");
            SameColor(Color.FromArgb(28, 0, 0, 0), l.Track, "light track 0.11");
            SameColor(Color.FromArgb(31, 0, 0, 0), l.NarrowTrack, "light narrow track 0.12");
            SameColor(Color.FromArgb(36, 255, 255, 255), d.Divider, "dark divider 0.14");
            SameColor(Color.FromArgb(31, 0, 0, 0), l.Divider, "light divider 0.12");

            SameColor(Color.FromArgb(33, 96, 205, 255), d.PillBackground(PillLevel.Normal, false), "dark blue pill 0.13");
            SameColor(Color.FromArgb(77, 96, 205, 255), d.PillBorder(PillLevel.Normal), "dark blue border 0.30");
            SameColor(Color.FromArgb(54, 96, 205, 255), d.PillBackground(PillLevel.Normal, true), "dark blue hover 0.21");
            SameColor(Color.FromArgb(38, 0, 103, 192), l.PillBackground(PillLevel.Normal, true), "light blue hover 0.15");
            SameColor(Color.FromArgb(38, 247, 185, 62), d.PillBackground(PillLevel.Danger, false), "dark amber pill 0.15");
            SameColor(Color.FromArgb(59, 247, 185, 62), d.PillBackground(PillLevel.Danger, true), "dark amber hover 0.15 + 0.08");
            SameColor(Color.FromArgb(122, 255, 107, 107), d.PillBorder(PillLevel.Limit), "dark red border 0.48");
            SameColor(Color.FromArgb(217, 255, 244, 206), l.PillBackground(PillLevel.Danger, false), "light amber pill 0.85");
            SameColor(Color.FromArgb(237, 255, 244, 206), l.PillBackground(PillLevel.Danger, true), "light amber hover 0.93");
            SameColor(Color.FromArgb(230, 253, 231, 233), l.PillBackground(PillLevel.Limit, false), "light red pill 0.90");
            SameColor(Color.FromArgb(15, 255, 255, 255), d.PillBackground(PillLevel.Gray, false), "dark gray pill 0.06");
            SameColor(Color.FromArgb(36, 255, 255, 255), d.PillBorder(PillLevel.Gray), "dark gray border 0.14");
            SameColor(Color.FromArgb(10, 0, 0, 0), l.PillBackground(PillLevel.Gray, false), "light gray pill 0.04");
            SameColor(Color.FromArgb(31, 0, 0, 0), l.PillBorder(PillLevel.Gray), "light gray border 0.12");
        }

        [Test]
        public static void TextColorsFollowStateTable()   // 6.1, 6.3, 8장, D2 결정
        {
            BarTheme d = BarTheme.Dark;
            BarTheme l = BarTheme.Light;
            SameColor(d.Five.Accent, d.LabelColor(true, BarLevel.Normal), "5h label blue");
            SameColor(d.Seven.Accent, d.LabelColor(false, BarLevel.Normal), "7d label green");
            SameColor(d.Danger.Accent, d.LabelColor(false, BarLevel.Danger), "danger label amber");
            SameColor(d.Limit.Accent, d.LabelColor(true, BarLevel.Limit), "limit label red");
            SameColor(d.Muted, d.LabelColor(true, BarLevel.None), "no data label gray");
            SameColor(d.Muted, d.LabelColor(false, BarLevel.Muted), "expired label gray");

            SameColor(d.Text, d.PercentColor(BarLevel.Normal), "normal percent");
            SameColor(Rgb(0xFFE4A3), d.PercentColor(BarLevel.Danger), "dark danger percent");
            SameColor(Rgb(0xFFD1D1), d.PercentColor(BarLevel.Limit), "dark limit percent");
            SameColor(Rgb(0x9D5D00), l.PercentColor(BarLevel.Danger), "light danger percent");
            SameColor(Rgb(0xC42B1C), l.PercentColor(BarLevel.Limit), "light limit percent");
            SameColor(d.Muted, d.PercentColor(BarLevel.None), "-- and N/A gray");
            SameColor(d.Muted, d.PercentColor(BarLevel.Muted), "expired 0% gray");

            SameColor(d.Secondary, d.WideTimeColor(BarLevel.Normal), "wide time secondary");
            SameColor(d.Secondary, d.WideTimeColor(BarLevel.Danger), "danger keeps secondary");
            SameColor(Rgb(0xFFD1D1), d.WideTimeColor(BarLevel.Limit), "dark limit time light red (D2 결정)");
            SameColor(l.Secondary, l.WideTimeColor(BarLevel.Limit), "light limit time stays secondary");
            SameColor(d.Muted, d.WideTimeColor(BarLevel.Muted), "expired dash gray");

            SameColor(d.Five.Accent, d.MediumTimeColor(true, BarLevel.Normal), "medium time in the limit color");
            SameColor(d.Danger.Accent, d.MediumTimeColor(true, BarLevel.Danger), "medium time amber");
            SameColor(d.Muted, d.MediumTimeColor(true, BarLevel.Muted), "medium expired dash gray");

            SameColor(Rgb(0x0067C0), l.ColorsFor(true, BarLevel.Normal).Accent, "narrow bar uses the label color (D2 결정)");
            Assert.Null(d.ColorsFor(true, BarLevel.None), "no fill colors for no data");
            Assert.Null(d.ColorsFor(true, BarLevel.Muted), "no fill colors for expired");
        }

        [Test]
        public static void EveryPixelKeepsAlphaOne()   // 6.1: 알파 0인 픽셀은 마우스 입력이 작업표시줄로 빠진다
        {
            UsageSnapshot stale = Snapshot(68, 41);
            stale.UpdatedAt = Now - 3600;
            BarModel[] models = { Model(Snapshot(68, 41)), Model(Snapshot(100, 86)), Model(null), Model(new UsageSnapshot()), Model(stale) };
            foreach (BarTheme theme in new[] { BarTheme.Dark, BarTheme.Light })
            {
                foreach (BarForm form in new[] { BarForm.Wide, BarForm.Medium, BarForm.Narrow })
                {
                    foreach (BarModel model in models)
                    {
                        foreach (bool hover in new[] { false, true })
                        {
                            using (Bitmap bitmap = Paint(form, model, theme, TaskbarHeight, hover))
                            {
                                Assert.True(MinAlpha(bitmap) >= 1, form + " " + model.Key + " hover " + hover + " has a fully transparent pixel");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public static void WideBarsUseLimitGradients()   // 6.1 넓음, 6.3
        {
            // 5h 열 x 10~92(68% → 10~65.8), 7d 열 x 109~161(41% → 109~130.3), 막대 y 29~32.
            using (Bitmap bitmap = Paint(BarForm.Wide, Model(Snapshot(68, 41)), BarTheme.Dark))
            {
                Assert.Equal(171, bitmap.Width, "wide width");
                Assert.True(Near(bitmap.GetPixel(12, 30), Rgb(0x0078D4), 10), "5h fill starts dark blue: " + bitmap.GetPixel(12, 30));
                Assert.True(Near(bitmap.GetPixel(63, 30), Rgb(0x60CDFF), 10), "5h fill ends light blue: " + bitmap.GetPixel(63, 30));
                Color track = bitmap.GetPixel(80, 30);
                Assert.True(track.A > 30 && track.A < 120, "5h track after the fill: " + track);
                Assert.True(Near(bitmap.GetPixel(111, 30), Rgb(0x3A9634), 10), "7d fill starts dark green: " + bitmap.GetPixel(111, 30));
                Assert.True(bitmap.GetPixel(140, 30).A < 120, "7d track after the fill");
                Color divider = bitmap.GetPixel(100, 24);
                Assert.True(divider.A > bitmap.GetPixel(104, 24).A, "divider at x 100 is drawn over the pill: " + divider);
            }
        }

        // 넓음 5h 열(x 10~92)의 윗줄(y 14~26)에서 글자 픽셀이 있는 가장 오른쪽 x.
        private static int RightmostText(Bitmap bitmap)
        {
            for (int x = 92; x >= 10; x--)
            {
                for (int y = 14; y <= 26; y++)
                {
                    if (bitmap.GetPixel(x, y).A > 120) return x;
                }
            }
            return -1;
        }

        [Test]
        public static void NoValueSitsAtTheColumnEnd()   // 6.1: 남은 시간이 없는 값 없음·N/A는 5h도 7d처럼 값을 오른쪽 끝에(시안 3_1·4_n_a)
        {
            foreach (BarModel model in new[] { Model(null), Model(new UsageSnapshot()), Model(Snapshot(68, 41)) })
            {
                using (Bitmap bitmap = Paint(BarForm.Wide, model, BarTheme.Dark))
                {
                    int right = RightmostText(bitmap);
                    Assert.True(right >= 86, model.Five.PercentText + " reaches the column end: " + right);
                }
            }
        }

        [Test]
        public static void DangerAndLimitRecolorOnlyThatLimit()   // 6.3, 8장
        {
            using (Bitmap bitmap = Paint(BarForm.Wide, Model(Snapshot(86, 48)), BarTheme.Dark))
            {
                Assert.True(Near(bitmap.GetPixel(12, 30), Rgb(0xD98A16), 10), "5h danger amber: " + bitmap.GetPixel(12, 30));
                Assert.True(Near(bitmap.GetPixel(111, 30), Rgb(0x3A9634), 12), "7d stays green: " + bitmap.GetPixel(111, 30));
            }
        }

        [Test]
        public static void LockWidensTheWideForm()   // 6.1 아이콘
        {
            using (Bitmap normal = Paint(BarForm.Wide, Model(Snapshot(68, 41)), BarTheme.Dark))
            using (Bitmap limit = Paint(BarForm.Wide, Model(Snapshot(100, 54)), BarTheme.Dark))
            {
                Assert.Equal(191, limit.Width, "lock width");
                Assert.True(HasReddish(limit, new Rectangle(10, 17, 14, 15)), "red lock in the 13px box after the padding");
                Assert.False(HasReddish(normal, new Rectangle(10, 17, 14, 15)), "no lock below 100%");
                // 자물쇠 13 + 간격 7만큼 5h 열이 오른쪽으로 간다(x 30부터). 100%는 빨강 그라데이션.
                Assert.True(Near(limit.GetPixel(32, 30), Rgb(0xD9383A), 12), "5h column starts at 30 in red: " + limit.GetPixel(32, 30));
            }
        }

        [Test]
        public static void MediumRowsAndLock()   // 6.1 보통
        {
            // 두 줄 묶음 y 12.5~35.5. 줄1 막대 x 28~58·y 16~19, 줄2 막대 y 29~32.
            using (Bitmap bitmap = Paint(BarForm.Medium, Model(Snapshot(68, 41)), BarTheme.Dark))
            {
                Assert.Equal(122, bitmap.Width, "medium width");
                Assert.True(Near(bitmap.GetPixel(29, 17), Rgb(0x0078D4), 12), "5h bar: " + bitmap.GetPixel(29, 17));
                Assert.True(Near(bitmap.GetPixel(29, 30), Rgb(0x3A9634), 12), "7d bar: " + bitmap.GetPixel(29, 30));
                Assert.True(bitmap.GetPixel(55, 17).A < 120, "5h track after 68%");
            }
            using (Bitmap bitmap = Paint(BarForm.Medium, Model(Snapshot(100, 41)), BarTheme.Dark))
            {
                Assert.Equal(140, bitmap.Width, "medium width with lock");
                Assert.True(HasReddish(bitmap, new Rectangle(9, 17, 13, 14)), "red lock in the 12px box");
                Assert.True(Near(bitmap.GetPixel(47, 17), Rgb(0xD9383A), 12), "rows move right by 12 + 6: " + bitmap.GetPixel(47, 17));
            }
        }

        [Test]
        public static void NarrowBarsFillFromTheBottom()   // 6.1 좁음, D2 결정(라벨·강조 색)
        {
            // 세로 막대 y 16~31(16px), 5h x 9~12, 7d x 16~19. 50%면 아래 8px(24~31)이 채워진다.
            using (Bitmap bitmap = Paint(BarForm.Narrow, Model(Snapshot(50, 10)), BarTheme.Light))
            {
                Assert.Equal(61, bitmap.Width, "narrow width");
                Assert.True(Near(bitmap.GetPixel(10, 29), Rgb(0x0067C0), 10), "5h fill in the light label blue: " + bitmap.GetPixel(10, 29));
                Assert.True(bitmap.GetPixel(10, 18).A < 120, "top half of the 5h bar is track");
                Assert.True(bitmap.GetPixel(17, 20).A < 120, "7d at 10% leaves most of its bar empty");
            }
        }

        [Test]
        public static void PillBackgroundFollowsLevelAndHover()   // 6.3 알약 배경·호버
        {
            // 알약 안 빈 곳(왼쪽 여백 x 4, 세로 가운데 y 24)과 알약 밖(y 2).
            using (Bitmap normal = Paint(BarForm.Wide, Model(Snapshot(68, 41)), BarTheme.Dark))
            using (Bitmap hover = Paint(BarForm.Wide, Model(Snapshot(68, 41)), BarTheme.Dark, TaskbarHeight, true))
            using (Bitmap gray = Paint(BarForm.Wide, Model(null), BarTheme.Dark))
            using (Bitmap danger = Paint(BarForm.Wide, Model(Snapshot(86, 48)), BarTheme.Dark))
            {
                Color n = normal.GetPixel(4, 24);
                Assert.True(n.A >= 30 && n.A <= 40 && n.B > n.R, "blue pill about 0.13: " + n);
                Color h = hover.GetPixel(4, 24);
                Assert.True(h.A > n.A + 15, "hover is stronger: " + h);
                Color g = gray.GetPixel(4, 24);
                Assert.True(g.A >= 12 && g.A <= 20 && Math.Abs(g.R - g.B) < 12, "gray pill about 0.06: " + g);
                Color a = danger.GetPixel(4, 24);
                Assert.True(a.R > a.B, "amber pill: " + a);
                Assert.Equal(1, (int)normal.GetPixel(4, 2).A, "outside the pill keeps alpha 1");
            }
        }

        [Test]
        public static void LowTaskbarShrinksThePill()   // 6.1 결정 10: 30px → 알약 24px
        {
            using (Bitmap bitmap = Paint(BarForm.Wide, Model(Snapshot(68, 41)), BarTheme.Dark, 30, false))
            {
                Assert.Equal(1, (int)bitmap.GetPixel(4, 1).A, "above the pill (top 3)");
                Assert.True(bitmap.GetPixel(4, 4).A > 20, "pill starts at y 3");
                Assert.True(bitmap.GetPixel(4, 25).A > 20, "pill ends at y 26");
                Assert.Equal(1, (int)bitmap.GetPixel(4, 28).A, "below the pill");
            }
        }

        [Test]
        public static void StaleHalvesContentOnly()   // 8장
        {
            UsageSnapshot snapshot = Snapshot(68, 41);
            using (Bitmap fresh = Paint(BarForm.Wide, Model(snapshot), BarTheme.Dark))
            {
                snapshot.UpdatedAt = Now - 31 * 60;
                using (Bitmap stale = Paint(BarForm.Wide, Model(snapshot), BarTheme.Dark))
                {
                    Assert.Equal(255, (int)fresh.GetPixel(12, 30).A, "fresh bar opaque");
                    int half = stale.GetPixel(12, 30).A;
                    Assert.True(half >= 120 && half <= 135, "stale bar about half: " + half);
                    Assert.Equal(1, (int)stale.GetPixel(4, 2).A, "background stays alpha 1");
                }
            }
        }

        [Test]
        public static void ExpiredNoDataAndNotAvailableLeaveBarsEmpty()   // 8장
        {
            UsageSnapshot expired = Snapshot(81.4, 59);
            expired.FiveHour = new LimitWindow(81.4, Now - 1);
            foreach (BarModel model in new[] { Model(expired), Model(null), Model(new UsageSnapshot()) })
            {
                using (Bitmap wide = Paint(BarForm.Wide, model, BarTheme.Dark))
                using (Bitmap medium = Paint(BarForm.Medium, model, BarTheme.Dark))
                using (Bitmap narrow = Paint(BarForm.Narrow, model, BarTheme.Dark))
                {
                    Assert.True(wide.GetPixel(12, 30).A < 120, "wide 5h bar empty: " + model.Key);
                    Assert.True(medium.GetPixel(29, 17).A < 120, "medium 5h bar empty: " + model.Key);
                    Assert.True(narrow.GetPixel(10, 29).A < 120, "narrow 5h bar empty: " + model.Key);
                }
            }
        }

        [Test]
        public static void TextFitsItsColumn()   // 6.1, 12.2: 100%·N/A·남은 시간이 칸을 넘지 않는다(넓음·좁음)
        {
            UsageSnapshot worst = Snapshot(100, 100);
            worst.FiveHour = new LimitWindow(100, Now + 4 * 3600 + 59 * 60);   // 4h59m
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Wide, Model(worst), scale) <= 0, "wide 100% / 4h59m at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Wide, Model(new UsageSnapshot()), scale) <= 0, "wide N/A at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Narrow, Model(worst), scale) <= 0, "narrow 100% at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Medium, Model(Snapshot(68, 41)), scale) <= 0, "medium 68% / 1h20m at " + scale);
                Assert.True(BarPainter.VerticalOverflow(BarForm.Wide, scale, BarSizes.Scaled(30, scale)) <= 0, "wide fits a 30px taskbar at " + scale);
                Assert.True(BarPainter.VerticalOverflow(BarForm.Narrow, scale, BarSizes.Scaled(30, scale)) <= 0, "narrow fits a 30px taskbar at " + scale);
            }
        }

        [Test]
        public static void ModelKeyChangesOnlyWithDrawnValues()   // 7.2.3 결과가 같으면 다시 그리지 않음
        {
            Assert.Equal(Model(Snapshot(81.4, 59)).Key, Model(Snapshot(81.9, 59)).Key, "same display integer, same picture");
            Assert.False(Model(Snapshot(81.4, 59)).Key == Model(Snapshot(82, 59)).Key, "percent changed");
            UsageSnapshot stale = Snapshot(81.4, 59);
            stale.UpdatedAt = Now - 31 * 60;
            Assert.False(Model(stale).Key == Model(Snapshot(81.4, 59)).Key, "stale changes the picture");
            Assert.False(BarModel.From(Snapshot(81.4, 59), Now + 60, 80, 30).Key == Model(Snapshot(81.4, 59)).Key, "remaining time a minute later");
            Assert.False(BarModel.From(Snapshot(81.4, 59), Now, 90, 30).Key == Model(Snapshot(81.4, 59)).Key, "danger boundary changes the color");
        }
    }
}
