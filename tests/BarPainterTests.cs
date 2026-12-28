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
            // 창 폭은 배치와 같게 작업표시줄 높이로 고른다(낮으면 보통이 예전 폭, 6.1).
            return BarPainter.Paint(form, model, theme, 1.0, BarSizes.Width(form, model.Lock, BarSizes.IsLowTaskbar(taskbarHeight, 1.0)), taskbarHeight, hover);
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
            // 2026-12-22 글자 크기 키움(6장 앞). 낮은 작업표시줄(40px × 배율 미만)은 보통만 예전 폭.
            Assert.Equal(205, BarSizes.Width(BarForm.Wide, false), "wide");
            Assert.Equal(225, BarSizes.Width(BarForm.Wide, true), "wide with lock (+13 +7)");
            Assert.Equal(146, BarSizes.Width(BarForm.Medium, false), "medium");
            Assert.Equal(164, BarSizes.Width(BarForm.Medium, true), "medium with lock (+12 +6)");
            Assert.Equal(67, BarSizes.Width(BarForm.Narrow, false), "narrow");
            Assert.Equal(67, BarSizes.Width(BarForm.Narrow, true), "narrow has no lock");
            Assert.Equal(0, BarSizes.Width(BarForm.Hidden, false), "hidden");
            Assert.Equal(122, BarSizes.Width(BarForm.Medium, false, true), "low taskbar: small medium");
            Assert.Equal(140, BarSizes.Width(BarForm.Medium, true, true), "low taskbar: small medium with lock");
            Assert.Equal(205, BarSizes.Width(BarForm.Wide, false, true), "low taskbar: wide unchanged");
            Assert.Equal(67, BarSizes.Width(BarForm.Narrow, false, true), "low taskbar: narrow unchanged");
            Assert.True(BarSizes.IsLowTaskbar(39, 1.0) && !BarSizes.IsLowTaskbar(40, 1.0), "low below 40px");
            Assert.True(BarSizes.IsLowTaskbar(59, 1.5) && !BarSizes.IsLowTaskbar(60, 1.5), "low below 40px x 150%");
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

        // 6.3 표(막대와 라벨 색, 글자색, 막대 바탕, 알약 배경·테두리, 호버)와 6.1 구분선을 칸마다 옮긴 것이다.
        // 설계서 표가 바뀌면 이 표도 함께 바꾼다. 알파는 설계서의 CSS rgba 값을 그대로 적는다(0~255 변환은 Rgba가 한다).
        [Test]
        public static void ThemeColorsFollowSpec()   // 6.3, 6.1
        {
            BarTheme d = BarTheme.Dark;
            BarTheme l = BarTheme.Light;

            // 막대와 라벨 색: 다크 막대(시작 → 끝), 라이트 막대(시작 → 끝), 다크 라벨·강조, 라이트 라벨·강조
            LimitRow("5h normal", d.Five, l.Five, 0x0078D4, 0x60CDFF, 0x0067C0, 0x2B88D8, 0x60CDFF, 0x0067C0);
            LimitRow("7d normal", d.Seven, l.Seven, 0x3A9634, 0x6CCB5F, 0x107C10, 0x2D9C2D, 0x6CCB5F, 0x107C10);
            LimitRow("danger", d.Danger, l.Danger, 0xD98A16, 0xF7B93E, 0xC77E00, 0xF2B705, 0xF7B93E, 0x9D5D00);
            LimitRow("limit", d.Limit, l.Limit, 0xD9383A, 0xFF6B6B, 0xC42B1C, 0xE04B3D, 0xFF6B6B, 0xC42B1C);

            // 글자색: 다크, 라이트. 흐림은 추정값·값 없음의 라벨 색이기도 하다(막대와 라벨 색 표의 회색 줄).
            TextRow("text", d.Text, l.Text, 0xFFFFFF, 0x1A1A1A);
            TextRow("secondary", d.Secondary, l.Secondary, 0xC5C5C5, 0x5C5C5C);
            TextRow("muted", d.Muted, l.Muted, 0x8A8A8A, 0x767676);
            TextRow("danger percent", d.DangerText, l.DangerText, 0xFFE4A3, 0x9D5D00);
            TextRow("limit percent", d.LimitText, l.LimitText, 0xFFD1D1, 0xC42B1C);

            // 막대 바탕(좁음의 세로 막대는 라이트만 0.12), 구분선(6.1)
            SameColor(Rgba(255, 255, 255, 0.14), d.Track, "dark track");
            SameColor(Rgba(0, 0, 0, 0.11), l.Track, "light track");
            SameColor(Rgba(255, 255, 255, 0.14), d.NarrowTrack, "dark narrow track");
            SameColor(Rgba(0, 0, 0, 0.12), l.NarrowTrack, "light narrow track");
            SameColor(Rgba(255, 255, 255, 0.14), d.Divider, "dark divider");
            SameColor(Rgba(0, 0, 0, 0.12), l.Divider, "light divider");

            // 알약 배경 / 테두리
            PillRow(d, PillLevel.Normal, Rgba(96, 205, 255, 0.13), Rgba(96, 205, 255, 0.30), "dark normal");
            PillRow(d, PillLevel.Danger, Rgba(247, 185, 62, 0.15), Rgba(247, 185, 62, 0.45), "dark danger");
            PillRow(d, PillLevel.Limit, Rgba(255, 107, 107, 0.16), Rgba(255, 107, 107, 0.48), "dark limit");
            PillRow(d, PillLevel.Gray, Rgba(255, 255, 255, 0.06), Rgba(255, 255, 255, 0.14), "dark gray");
            PillRow(l, PillLevel.Normal, Rgba(0, 103, 192, 0.09), Rgba(0, 103, 192, 0.25), "light normal");
            PillRow(l, PillLevel.Danger, Rgba(255, 244, 206, 0.85), Rgba(157, 93, 0, 0.35), "light danger");
            PillRow(l, PillLevel.Limit, Rgba(253, 231, 233, 0.90), Rgba(196, 43, 28, 0.35), "light limit");
            PillRow(l, PillLevel.Gray, Rgba(0, 0, 0, 0.04), Rgba(0, 0, 0, 0.12), "light gray");

            // 호버·패널 열림: 평소는 시안 값, 다른 단계는 배경 알파 + 0.08
            SameColor(Rgba(96, 205, 255, 0.21), d.PillBackground(PillLevel.Normal, true), "dark normal hover");
            SameColor(Rgba(247, 185, 62, 0.15 + 0.08), d.PillBackground(PillLevel.Danger, true), "dark danger hover");
            SameColor(Rgba(255, 107, 107, 0.16 + 0.08), d.PillBackground(PillLevel.Limit, true), "dark limit hover");
            SameColor(Rgba(255, 255, 255, 0.06 + 0.08), d.PillBackground(PillLevel.Gray, true), "dark gray hover");
            SameColor(Rgba(0, 103, 192, 0.15), l.PillBackground(PillLevel.Normal, true), "light normal hover");
            SameColor(Rgba(255, 244, 206, 0.85 + 0.08), l.PillBackground(PillLevel.Danger, true), "light danger hover");
            SameColor(Rgba(253, 231, 233, 0.90 + 0.08), l.PillBackground(PillLevel.Limit, true), "light limit hover");
            SameColor(Rgba(0, 0, 0, 0.04 + 0.08), l.PillBackground(PillLevel.Gray, true), "light gray hover");

            // 알파 변환(0~1 → 0~255, 0.5는 올림)은 숫자로도 확인한다: 0.30 → 76.5 → 77, 0.85 → 216.75 → 217
            SameColor(Color.FromArgb(77, 96, 205, 255), d.PillBorder(PillLevel.Normal), "0.30 -> 77");
            SameColor(Color.FromArgb(217, 255, 244, 206), l.PillBackground(PillLevel.Danger, false), "0.85 -> 217");
        }

        private static void LimitRow(string name, LimitColors dark, LimitColors light, int darkStart, int darkEnd, int lightStart, int lightEnd, int darkAccent, int lightAccent)
        {
            SameColor(Rgb(darkStart), dark.BarStart, "dark " + name + " bar start");
            SameColor(Rgb(darkEnd), dark.BarEnd, "dark " + name + " bar end");
            SameColor(Rgb(lightStart), light.BarStart, "light " + name + " bar start");
            SameColor(Rgb(lightEnd), light.BarEnd, "light " + name + " bar end");
            SameColor(Rgb(darkAccent), dark.Accent, "dark " + name + " accent");
            SameColor(Rgb(lightAccent), light.Accent, "light " + name + " accent");
        }

        private static void TextRow(string name, Color dark, Color light, int darkRgb, int lightRgb)
        {
            SameColor(Rgb(darkRgb), dark, "dark " + name);
            SameColor(Rgb(lightRgb), light, "light " + name);
        }

        private static void PillRow(BarTheme theme, PillLevel level, Color background, Color border, string name)
        {
            SameColor(background, theme.PillBackground(level, false), name + " pill background");
            SameColor(border, theme.PillBorder(level), name + " pill border");
        }

        // 설계서의 CSS rgba(r, g, b, a)
        private static Color Rgba(int r, int g, int b, double alpha)
        {
            return Color.FromArgb((int)Math.Round(alpha * 255, MidpointRounding.AwayFromZero), r, g, b);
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
                            // 13단계(전체 검토 D4): 다른 배율과 낮은 작업표시줄(가장 낮은 높이, 40px 경계)에서도 배치와 같은 창 크기로 본다.
                            foreach (double scale in new[] { 1.25, 1.75 })
                            {
                                foreach (int height in new[] { BarSizes.MinTaskbarHeightAt(scale), BarSizes.Scaled(40, scale), BarSizes.Scaled(TaskbarHeight, scale) })
                                {
                                    int width = BarSizes.Scaled(BarSizes.Width(form, model.Lock, BarSizes.IsLowTaskbar(height, scale)), scale);
                                    using (Bitmap bitmap = BarPainter.Paint(form, model, theme, scale, width, height, hover))
                                    {
                                        Assert.True(MinAlpha(bitmap) >= 1, form + " " + model.Key + " hover " + hover + " at " + scale + " height " + height + " has a fully transparent pixel");
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public static void WideBarsUseLimitGradients()   // 6.1 넓음, 6.3
        {
            // 5h 열 x 10~114(68% → 10~80.7), 구분선 x 122, 7d 열 x 131~195(41% → 131~157.2), 막대 y 31~34(열 위 13.25 + 14 + 3.5).
            using (Bitmap bitmap = Paint(BarForm.Wide, Model(Snapshot(68, 41)), BarTheme.Dark))
            {
                Assert.Equal(205, bitmap.Width, "wide width");
                Assert.True(Near(bitmap.GetPixel(12, 32), Rgb(0x0078D4), 10), "5h fill starts dark blue: " + bitmap.GetPixel(12, 32));
                Assert.True(Near(bitmap.GetPixel(78, 32), Rgb(0x60CDFF), 10), "5h fill ends light blue: " + bitmap.GetPixel(78, 32));
                Color track = bitmap.GetPixel(100, 32);
                Assert.True(track.A > 30 && track.A < 120, "5h track after the fill: " + track);
                Assert.True(Near(bitmap.GetPixel(133, 32), Rgb(0x3A9634), 10), "7d fill starts dark green: " + bitmap.GetPixel(133, 32));
                Assert.True(bitmap.GetPixel(180, 32).A < 120, "7d track after the fill");
                Color divider = bitmap.GetPixel(122, 24);
                Assert.True(divider.A > bitmap.GetPixel(126, 24).A, "divider at x 122 is drawn over the pill: " + divider);
            }
        }

        // 넓음 5h 열(x 10~114)의 윗줄(y 13~28)에서 글자 픽셀이 있는 가장 오른쪽 x.
        // 글자는 소수 위치에 그려 `--`의 가로줄이 두 줄에 반씩 걸칠 수 있어(14px) 알파 60 초과를 글자로 본다. 알약 배경은 40 이하다.
        private static int RightmostText(Bitmap bitmap)
        {
            for (int x = 114; x >= 10; x--)
            {
                for (int y = 13; y <= 28; y++)
                {
                    if (bitmap.GetPixel(x, y).A > 60) return x;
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
                    Assert.True(right >= 108, model.Five.PercentText + " reaches the column end: " + right);
                }
            }
        }

        [Test]
        public static void DangerAndLimitRecolorOnlyThatLimit()   // 6.3, 8장
        {
            using (Bitmap bitmap = Paint(BarForm.Wide, Model(Snapshot(86, 48)), BarTheme.Dark))
            {
                Assert.True(Near(bitmap.GetPixel(12, 32), Rgb(0xD98A16), 10), "5h danger amber: " + bitmap.GetPixel(12, 32));
                Assert.True(Near(bitmap.GetPixel(133, 32), Rgb(0x3A9634), 12), "7d stays green: " + bitmap.GetPixel(133, 32));
            }
        }

        [Test]
        public static void LockWidensTheWideForm()   // 6.1 아이콘
        {
            using (Bitmap normal = Paint(BarForm.Wide, Model(Snapshot(68, 41)), BarTheme.Dark))
            using (Bitmap limit = Paint(BarForm.Wide, Model(Snapshot(100, 54)), BarTheme.Dark))
            {
                Assert.Equal(225, limit.Width, "lock width");
                Assert.True(HasReddish(limit, new Rectangle(10, 17, 14, 15)), "red lock in the 13px box after the padding");
                Assert.False(HasReddish(normal, new Rectangle(10, 17, 14, 15)), "no lock below 100%");
                // 자물쇠 13 + 간격 7만큼 5h 열이 오른쪽으로 간다(x 30부터). 100%는 빨강 그라데이션.
                Assert.True(Near(limit.GetPixel(32, 32), Rgb(0xD9383A), 12), "5h column starts at 30 in red: " + limit.GetPixel(32, 32));
            }
        }

        [Test]
        public static void MediumRowsAndLock()   // 6.1 보통
        {
            // 두 줄 묶음 y 10~38(줄 12.5 + 3 + 12.5). 줄1 막대 x 31~67·y 14.5~18, 줄2 막대 y 30~33.5. 68% → x 31~55.5.
            using (Bitmap bitmap = Paint(BarForm.Medium, Model(Snapshot(68, 41)), BarTheme.Dark))
            {
                Assert.Equal(146, bitmap.Width, "medium width");
                Assert.True(Near(bitmap.GetPixel(33, 16), Rgb(0x0078D4), 12), "5h bar: " + bitmap.GetPixel(33, 16));
                Assert.True(Near(bitmap.GetPixel(33, 31), Rgb(0x3A9634), 12), "7d bar: " + bitmap.GetPixel(33, 31));
                Assert.True(bitmap.GetPixel(63, 16).A < 120, "5h track after 68%");
            }
            using (Bitmap bitmap = Paint(BarForm.Medium, Model(Snapshot(100, 41)), BarTheme.Dark))
            {
                Assert.Equal(164, bitmap.Width, "medium width with lock");
                Assert.True(HasReddish(bitmap, new Rectangle(9, 17, 13, 14)), "red lock in the 12px box");
                Assert.True(Near(bitmap.GetPixel(51, 16), Rgb(0xD9383A), 12), "rows move right by 12 + 6: " + bitmap.GetPixel(51, 16));
            }
        }

        [Test]
        public static void LowTaskbarDrawsTheSmallMedium()   // 6.1: 작업표시줄이 40px × 배율보다 낮으면 보통은 예전 크기(2026-12-22 결정)
        {
            // 30px: 알약 y 3~27, 가운데 15. 예전 두 줄 묶음(줄 10 + 3 + 10) y 3.5~26.5, 줄1 막대 x 28~58·y 6.75~10.25. 68% → x 28~48.4.
            using (Bitmap bitmap = Paint(BarForm.Medium, Model(Snapshot(68, 41)), BarTheme.Dark, 30, false))
            {
                Assert.Equal(122, bitmap.Width, "small medium width");
                Assert.True(Near(bitmap.GetPixel(29, 8), Rgb(0x0078D4), 12), "5h bar starts at x 28: " + bitmap.GetPixel(29, 8));
                Assert.True(bitmap.GetPixel(54, 8).A < 120, "5h track after 68% of 30px");
            }
            using (Bitmap bitmap = Paint(BarForm.Medium, Model(Snapshot(68, 41)), BarTheme.Dark, 40, false))
            {
                Assert.Equal(146, bitmap.Width, "40px keeps the large medium");
            }
        }

        [Test]
        public static void NarrowBarsFillFromTheBottom()   // 6.1 좁음, D2 결정(라벨·강조 색)
        {
            // 세로 막대 y 14~33(20px), 5h x 9~12, 7d x 16~19. 50%면 아래 10px(24~33)이 채워진다.
            using (Bitmap bitmap = Paint(BarForm.Narrow, Model(Snapshot(50, 10)), BarTheme.Light))
            {
                Assert.Equal(67, bitmap.Width, "narrow width");
                Assert.True(Near(bitmap.GetPixel(10, 31), Rgb(0x0067C0), 10), "5h fill in the light label blue: " + bitmap.GetPixel(10, 31));
                Assert.True(bitmap.GetPixel(10, 16).A < 120, "top half of the 5h bar is track");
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
                    Assert.Equal(255, (int)fresh.GetPixel(12, 32).A, "fresh bar opaque");
                    int half = stale.GetPixel(12, 32).A;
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
                    Assert.True(wide.GetPixel(12, 32).A < 120, "wide 5h bar empty: " + model.Key);
                    Assert.True(medium.GetPixel(33, 16).A < 120, "medium 5h bar empty: " + model.Key);
                    Assert.True(narrow.GetPixel(10, 31).A < 120, "narrow 5h bar empty: " + model.Key);
                }
            }
        }

        [Test]
        public static void TextFitsItsColumn()   // 6.1, 12.2: 100%·N/A·남은 시간이 칸을 넘지 않는다(넓음·좁음·키운 보통)
        {
            UsageSnapshot worst = Snapshot(100, 100);
            worst.FiveHour = new LimitWindow(100, Now + 4 * 3600 + 59 * 60);   // 4h59m
            UsageSnapshot estimated = Snapshot(100, 100);
            estimated.FiveHour = new LimitWindow(100, Now - 60);   // 초기화 시각이 지난 추정값(0%·—, 8장)
            Assert.True(Model(estimated).Five.Status == WindowStatus.Expired, "the 5h window is an estimate");
            Assert.Equal("—", Model(estimated).Five.Remaining, "the estimate shows —");
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 1.75 })
            {
                // 13단계(전체 검토 D5): 넓음·보통의 추정값, 좁음의 N/A
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Wide, Model(estimated), scale) <= 0, "wide estimated at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Medium, Model(estimated), scale) <= 0, "large medium estimated at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Medium, Model(estimated), scale, true) <= 0, "small medium estimated at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Narrow, Model(new UsageSnapshot()), scale) <= 0, "narrow N/A at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Wide, Model(worst), scale) <= 0, "wide 100% / 4h59m at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Wide, Model(new UsageSnapshot()), scale) <= 0, "wide N/A at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Narrow, Model(worst), scale) <= 0, "narrow 100% at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Medium, Model(Snapshot(68, 41)), scale) <= 0, "medium 68% / 1h20m at " + scale);
                // 키운 보통은 100% / 4h59m도 두 줄 묶음(128) 안에 든다. 낮은 작업표시줄의 보통은 예전처럼 68%만 본다(6.1 넘침 두 곳은 그대로).
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Medium, Model(worst), scale) <= 0, "large medium 100% / 4h59m at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Medium, Model(new UsageSnapshot()), scale) <= 0, "large medium N/A at " + scale);
                Assert.True(BarPainter.HorizontalOverflow(BarForm.Medium, Model(Snapshot(68, 41)), scale, true) <= 0, "small medium 68% / 1h20m at " + scale);
                Assert.True(BarPainter.VerticalOverflow(BarForm.Medium, scale, BarSizes.Scaled(40, scale)) <= 0, "large medium fits a 40px taskbar at " + scale);
                Assert.True(BarPainter.VerticalOverflow(BarForm.Wide, scale, BarSizes.Scaled(40, scale)) <= 0, "wide fits a 40px taskbar at " + scale);
                // 가장 낮은 작업표시줄은 30px × 배율을 내린 값이다(7.2.2). 넓음은 125%·175%에서 계산상 0.375·0.125px 큰 것을 기록하고 둔다
                // (6장 앞 글자 크기 키움 3, 테두리를 1px로 그려 실제로는 겹치지 않음). 그보다 커지면 실패한다.
                int lowest = BarSizes.MinTaskbarHeightAt(scale);
                double wideLimit = scale == 1.25 ? 0.375 : scale == 1.75 ? 0.125 : 0;
                Assert.True(BarPainter.VerticalOverflow(BarForm.Wide, scale, lowest) <= wideLimit + 1e-4, "wide on the lowest taskbar at " + scale + ": " + BarPainter.VerticalOverflow(BarForm.Wide, scale, lowest));
                Assert.True(BarPainter.VerticalOverflow(BarForm.Narrow, scale, lowest) <= 0, "narrow fits the lowest taskbar at " + scale);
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
