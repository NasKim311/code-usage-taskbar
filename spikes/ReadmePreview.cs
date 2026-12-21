using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using UsageBar;

namespace UsageBarSpikes
{
    // R1: README 예시 그림. 실제 사용량·화면 캡처가 아니라 예시 값을 제품 그리기 코드(BarPainter)로 그린다.
    // 화면에 창을 띄우지 않는다. 사용법: ReadmePreview.exe <출력 파일>(예: 레포 루트에서 docs\images\preview.png).
    // 결과: 왼쪽 다크·오른쪽 라이트 작업표시줄에 넓음 형태 미니 창, 배율 200%.
    internal static class ReadmePreview
    {
        private const long Now = 1796955210;
        private const double Scale = 2.0;
        private static readonly Color DarkTaskbar = Color.FromArgb(0x20, 0x20, 0x20);
        private static readonly Color LightTaskbar = Color.FromArgb(0xF3, 0xF3, 0xF3);

        private static UsageSnapshot Snap(double five, long fiveIn, double seven, long sevenIn)
        {
            var s = new UsageSnapshot();
            s.UpdatedAt = Now - 60;
            s.Available = true;
            s.FiveHour = new LimitWindow(five, Now + fiveIn);
            s.SevenDay = new LimitWindow(seven, Now + sevenIn);
            return s;
        }

        private static int Main(string[] args)
        {
            // 기본 경로를 두지 않는다. 실행한 폴더에 따라 레포 밖에 쓰는 일이 없게 출력 파일을 꼭 받는다(R1 검토 9).
            if (args.Length != 1)
            {
                Console.Error.WriteLine("usage: ReadmePreview.exe <output.png>");
                return 2;
            }
            string outPath = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));

            // 다크: 81%(위험, 호박)·59%(평소, 초록), 라이트: 32%·12%(평소, 파랑·초록). 위험 경계는 기본값 80(9장).
            BarModel dark = BarModel.From(Snap(81.4, 4800, 59, 3 * 86400 + 4 * 3600), Now, 80, 30);
            BarModel light = BarModel.From(Snap(32, 3 * 3600 + 5 * 60, 12, 5 * 86400 + 2 * 3600), Now, 80, 30);

            int width = BarSizes.Scaled(BarSizes.Width(BarForm.Wide, false), Scale);
            int height = BarSizes.Scaled(48, Scale);
            int pad = BarSizes.Scaled(16, Scale);
            int panel = width + pad * 2;

            using (var image = new Bitmap(panel * 2, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(image))
            {
                using (var darkBrush = new SolidBrush(DarkTaskbar))
                using (var lightBrush = new SolidBrush(LightTaskbar))
                {
                    g.FillRectangle(darkBrush, 0, 0, panel, height);
                    g.FillRectangle(lightBrush, panel, 0, panel, height);
                }
                using (Bitmap bar = BarPainter.Paint(BarForm.Wide, dark, BarTheme.For(false), Scale, width, height, false))
                {
                    g.DrawImage(bar, new Rectangle(pad, 0, width, height), 0, 0, width, height, GraphicsUnit.Pixel);
                }
                using (Bitmap bar = BarPainter.Paint(BarForm.Wide, light, BarTheme.For(true), Scale, width, height, false))
                {
                    g.DrawImage(bar, new Rectangle(panel + pad, 0, width, height), 0, 0, width, height, GraphicsUnit.Pixel);
                }
                image.Save(outPath, ImageFormat.Png);
            }
            Console.WriteLine("saved " + outPath);
            return 0;
        }
    }
}
