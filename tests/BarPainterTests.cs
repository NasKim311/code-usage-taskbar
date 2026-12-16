using System;
using System.Drawing;

namespace UsageBar.Tests
{
    public static class BarPainterTests
    {
        private const long Now = 1796955210;
        private const int TaskbarHeight = 48;

        private static UsageSnapshot Snapshot(double five, double seven)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 60;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + 4800);
            s.SevenDay = new LimitWindow(seven, Now + 3 * 86400);
            return s;
        }

        private static BarModel Model(UsageSnapshot snapshot)
        {
            return BarModel.From(snapshot, Now, 50, 80, 30);
        }

        private static Bitmap Paint(BarForm form, BarModel model, BarTheme theme)
        {
            return BarPainter.Paint(form, model, theme, 1.0, BarSizes.Width(form), TaskbarHeight);
        }

        private static bool Near(Color actual, Color expected)
        {
            return actual.A == 255 && Math.Abs(actual.R - expected.R) <= 2 && Math.Abs(actual.G - expected.G) <= 2 && Math.Abs(actual.B - expected.B) <= 2;
        }

        private static int FindColumn(Bitmap bitmap, int y, Color color)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (Near(bitmap.GetPixel(x, y), color)) return x;
            }
            return -1;
        }

        [Test]
        public static void SizesScaleWithDpi()
        {
            Assert.Equal(104, BarSizes.Scaled(BarSizes.WidthA, 1.0), "100%");
            Assert.Equal(130, BarSizes.Scaled(BarSizes.WidthA, 1.25), "125% (13장 5 실측 130)");
            Assert.Equal(156, BarSizes.Scaled(BarSizes.WidthA, 1.5), "150%");
            Assert.Equal(8, BarSizes.Scaled(6, 1.25), "7.5 rounds up");
            Assert.Equal(40, BarSizes.Height(BarForm.A), "A height");
            Assert.Equal(13, BarSizes.Height(BarForm.B), "B height");
            Assert.Equal(26, BarSizes.Height(BarForm.E), "E height");
            Assert.Equal(0, BarSizes.Width(BarForm.Hidden), "hidden");
        }

        [Test]
        public static void ThemeColorsFollowSpec()   // 6.1, 6.3
        {
            Assert.Equal(Color.FromArgb(0x58, 0xA6, 0xFF).ToArgb(), BarTheme.Dark.Normal.ToArgb(), "dark blue");
            Assert.Equal(Color.FromArgb(0x09, 0x69, 0xDA).ToArgb(), BarTheme.Light.Normal.ToArgb(), "light blue");
            Assert.Equal(Color.FromArgb(0xE3, 0xB3, 0x41).ToArgb(), BarTheme.Dark.Warn.ToArgb(), "dark amber");
            Assert.Equal(Color.FromArgb(0x9A, 0x67, 0x00).ToArgb(), BarTheme.Light.Warn.ToArgb(), "light amber");
            Assert.Equal(Color.FromArgb(0xFF, 0x6A, 0x69).ToArgb(), BarTheme.Dark.Danger.ToArgb(), "dark red");
            Assert.Equal(Color.FromArgb(0xCF, 0x22, 0x2E).ToArgb(), BarTheme.Light.Danger.ToArgb(), "light red");
            Assert.Equal(Color.FromArgb(0x8B, 0x94, 0x9E).ToArgb(), BarTheme.Dark.Muted.ToArgb(), "dark gray");
            Assert.Equal(Color.FromArgb(0x6E, 0x77, 0x81).ToArgb(), BarTheme.Light.Muted.ToArgb(), "light gray");
            Assert.Equal(46, (int)BarTheme.Dark.Track.A, "dark track 0.18");
            Assert.Equal(31, (int)BarTheme.Light.Track.A, "light track 0.12");
            Assert.Equal(Color.White.ToArgb(), BarTheme.Dark.Text.ToArgb(), "dark text white");
            Assert.Equal(Color.FromArgb(0x1B, 0x1B, 0x1B).ToArgb(), BarTheme.Light.Text.ToArgb(), "light text black");
            Assert.Equal(BarTheme.Light.Text.ToArgb(), BarTheme.Light.LevelColor(BarLevel.None).ToArgb(), "no data uses text color");
        }

        [Test]
        public static void EveryPixelKeepsAlphaOne()   // 6.1: 알파 0인 픽셀은 마우스가 작업표시줄로 빠진다
        {
            UsageSnapshot stale = Snapshot(81.4, 59);
            stale.UpdatedAt = Now - 3600;
            BarModel[] models = { Model(Snapshot(81.4, 59)), Model(null), Model(stale) };
            foreach (BarTheme theme in new[] { BarTheme.Dark, BarTheme.Light })
            {
                foreach (BarForm form in new[] { BarForm.A, BarForm.B, BarForm.E })
                {
                    foreach (BarModel model in models)
                    {
                        using (Bitmap bitmap = Paint(form, model, theme))
                        {
                            for (int y = 0; y < bitmap.Height; y++)
                            {
                                for (int x = 0; x < bitmap.Width; x++)
                                {
                                    if (bitmap.GetPixel(x, y).A < 1) Assert.True(false, form + " " + model.Key + " pixel " + x + "," + y + " is fully transparent");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public static void ABarsFillByPercentWithLevelColor()
        {
            // 창 104×48, 내용 40을 세로 가운데 → 위 4px. 막대1은 19~21줄, 막대2는 41~43줄(100%).
            using (Bitmap bitmap = Paint(BarForm.A, Model(Snapshot(81.4, 32)), BarTheme.Dark))
            {
                Assert.True(Near(bitmap.GetPixel(40, 20), BarTheme.Dark.Danger), "5h bar is red at 81%");
                Color track = bitmap.GetPixel(100, 20);   // 81% = 84px 뒤는 바탕
                Assert.True(track.A > 30 && track.A < 70, "5h track after the fill: " + track);
                Assert.True(Near(bitmap.GetPixel(20, 42), BarTheme.Dark.Normal), "7d bar is blue at 32%");
                Assert.True(bitmap.GetPixel(60, 42).A < 70, "7d track after 33px");
            }
        }

        [Test]
        public static void StaleHalvesContentOnly()   // 8장
        {
            UsageSnapshot snapshot = Snapshot(81.4, 59);
            using (Bitmap fresh = Paint(BarForm.A, Model(snapshot), BarTheme.Dark))
            {
                snapshot.UpdatedAt = Now - 31 * 60;
                using (Bitmap stale = Paint(BarForm.A, Model(snapshot), BarTheme.Dark))
                {
                    Assert.Equal(255, (int)fresh.GetPixel(40, 20).A, "fresh bar opaque");
                    int half = stale.GetPixel(40, 20).A;
                    Assert.True(half >= 120 && half <= 135, "stale bar about half: " + half);
                    Assert.Equal(1, (int)stale.GetPixel(0, 0).A, "background stays alpha 1");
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
                using (Bitmap bitmap = Paint(BarForm.A, model, BarTheme.Dark))
                {
                    Assert.True(bitmap.GetPixel(40, 20).A < 70, "5h bar empty: " + model.Key);
                }
            }
        }

        [Test]
        public static void EBarsFillFromBottom()
        {
            // 내용 26을 세로 가운데 → 위 11px, 막대는 11~36줄. 50%면 아래 13줄(24~36)이 채워진다.
            using (Bitmap bitmap = Paint(BarForm.E, Model(Snapshot(50, 10)), BarTheme.Light))
            {
                int x = FindColumn(bitmap, 33, BarTheme.Light.Warn);
                Assert.True(x >= 0, "5h bar (50%, amber) found near the bottom");
                Assert.True(bitmap.GetPixel(x, 13).A < 70, "top of the 5h bar is empty track");
            }
        }

        [Test]
        public static void TextColorsFollowStateTable()   // 8장
        {
            UsageSnapshot expired = Snapshot(81.4, 59);
            expired.FiveHour = new LimitWindow(81.4, Now - 1);
            BarModel model = Model(expired);
            BarTheme t = BarTheme.Dark;
            Assert.Equal(t.Muted.ToArgb(), BarPainter.LineColor(model.Five, t).ToArgb(), "expired line gray");
            Assert.Equal(t.Text.ToArgb(), BarPainter.LineColor(model.Seven, t).ToArgb(), "normal line text color");
            Assert.Equal(t.Muted.ToArgb(), BarPainter.PercentColorB(model.Five, t).ToArgb(), "B expired percent gray");
            Assert.Equal(t.Warn.ToArgb(), BarPainter.PercentColorB(model.Seven, t).ToArgb(), "B 59% amber");
            Assert.False(BarPainter.HasFill(model.Five), "expired bar empty");
            Assert.True(BarPainter.HasFill(model.Seven), "normal bar filled");
            BarModel none = Model(null);
            Assert.Equal(t.Text.ToArgb(), BarPainter.LineColor(none.Five, t).ToArgb(), "no data text color");
            Assert.Equal(t.Text.ToArgb(), BarPainter.PercentColorB(none.Five, t).ToArgb(), "B no data text color");
            Assert.False(BarPainter.HasFill(none.Five), "no data bar empty");
            BarModel unavailable = Model(new UsageSnapshot());
            Assert.Equal(t.Text.ToArgb(), BarPainter.PercentColorB(unavailable.Five, t).ToArgb(), "B N/A text color");
            Assert.False(BarPainter.HasFill(unavailable.Five), "N/A bar empty");
        }

        [Test]
        public static void ModelKeyChangesOnlyWithDrawnValues()
        {
            Assert.Equal(Model(Snapshot(81.4, 59)).Key, Model(Snapshot(81.9, 59)).Key, "same display integer, same picture");
            Assert.False(Model(Snapshot(81.4, 59)).Key == Model(Snapshot(82, 59)).Key, "percent changed");
            UsageSnapshot stale = Snapshot(81.4, 59);
            stale.UpdatedAt = Now - 31 * 60;
            Assert.False(Model(stale).Key == Model(Snapshot(81.4, 59)).Key, "stale changes the picture");
            Assert.False(BarModel.From(Snapshot(81.4, 59), Now + 60, 50, 80, 30).Key == Model(Snapshot(81.4, 59)).Key, "remaining time a minute later");
        }
    }
}
