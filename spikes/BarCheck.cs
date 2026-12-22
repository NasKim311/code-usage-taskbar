using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
using UsageBar;

namespace UsageBarSpikes
{
    // T4: 실제 BarWindow로 작업표시줄마다 미니 창을 띄운다(예시 값 81%/59%, 시작할 때 한 번 읽은 자리).
    // 우클릭 → "종료". 10분 뒤(--seconds N이면 N초 뒤) 스스로 끝난다. 기록: bin\BarCheck.log
    // 인자: --overlay(겹침 방식으로 띄움), --form W|M|N(넓음·보통·좁음을 강제하고 기준선에 맞춰 둔다), --seconds N,
    //       --five P·--seven P(사용률, 기본 81.4·59), --hover(호버 배경으로 그림)
    internal static class BarCheck
    {
        private static StreamWriter log;

        [STAThread]
        private static int Main(string[] args)
        {
            bool overlay = Array.IndexOf(args, "--overlay") >= 0;
            int formIndex = Array.IndexOf(args, "--form");
            string forced = formIndex >= 0 && formIndex + 1 < args.Length ? args[formIndex + 1].ToUpperInvariant() : null;
            int secondsIndex = Array.IndexOf(args, "--seconds");
            int seconds = secondsIndex >= 0 && secondsIndex + 1 < args.Length ? int.Parse(args[secondsIndex + 1], CultureInfo.InvariantCulture) : 600;
            log = new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BarCheck.log"), false, new UTF8Encoding(false));
            log.AutoFlush = true;
            log.WriteLine("start " + DateTime.Now.ToString("s", CultureInfo.InvariantCulture) + " overlay=" + overlay + " form=" + (forced ?? "-"));

            UsageBar.Native.InitCommonControls();
            var owner = new OwnerWindow();
            long now = UnixTime.Now();
            var snapshot = new UsageSnapshot();
            snapshot.UpdatedAt = now - 180;
            snapshot.Available = true;
            snapshot.FiveHour = new LimitWindow(Number(args, "--five", 81.4), now + 4800);
            snapshot.SevenDay = new LimitWindow(Number(args, "--seven", 59), now + 3 * 86400 + 4 * 3600);
            BarModel model = BarModel.From(snapshot, now, 80, 30);
            bool hover = Array.IndexOf(args, "--hover") >= 0;
            bool light = IsLight();
            BarTheme theme = BarTheme.For(light);
            var menu = new MenuWindow(owner);   // 6.5 직접 그린 메뉴(D5)

            var bars = new List<BarWindow>();
            foreach (IntPtr taskbar in Native.FindTaskbars())
            {
                bool primary = Native.GetClassName(taskbar) == "Shell_TrayWnd";
                var bar = new BarWindow(taskbar, overlay);
                TaskbarScan scan = TaskbarScanner.Scan(taskbar, primary, bar.Handle);
                PxRect rect = UsageBar.Native.WindowRect(taskbar);
                double scale = UsageBar.Native.GetDpiForWindow(taskbar) / 96.0;
                var input = new PlacementInput();
                input.Taskbar = rect;
                input.Scale = scale;
                input.BaselineX = scan.BaselineX;
                input.Obstacles = scan.Obstacles;
                Placement placement = BarPlacement.Compute(input);
                if (forced != null && scan.BaselineX.HasValue)
                {
                    placement.Form = forced == "M" ? BarForm.Medium : forced == "N" ? BarForm.Narrow : BarForm.Wide;
                    int right = scan.BaselineX.Value - BarSizes.Scaled(BarPlacement.Margin, scale);
                    // 낮은 작업표시줄이면 보통은 예전 폭(6.1). 그림(BarPainter)과 같은 판정을 쓴다.
                    bool low = BarSizes.IsLowTaskbar(rect.Height, scale);
                    placement.Window = new PxRect(right - BarSizes.Scaled(BarSizes.Width(placement.Form, model.Lock, low), scale), rect.Top, right, rect.Bottom);
                }
                log.WriteLine("taskbar primary=" + primary + " rect=" + rect + " scale=" + scale.ToString("0.00", CultureInfo.InvariantCulture)
                    + " attached=" + bar.Attached + " source=" + scan.Source + " baseline=" + scan.BaselineX + " obstacles=" + scan.Obstacles.Count
                    + " free=" + placement.FreeWidth + " form=" + placement.Form + " window=" + placement.Window + " scanMs=" + scan.ElapsedMs);
                if (placement.Form != BarForm.Hidden)
                {
                    BarForm form = placement.Form;
                    PxRect window = placement.Window;
                    bar.Show(window, rect, "check", () => BarPainter.Paint(form, model, theme, scale, window.Width, window.Height, hover));
                }
                bar.Pressed += delegate { menu.Close(); };
                bar.RightClick += async delegate
                {
                    var items = new List<MenuRow>();
                    items.Add(new MenuRow(1, "종료", false));
                    int command = await menu.ShowAsync(items, light);
                    log.WriteLine("menu command=" + command);
                    if (command == 1) Application.Exit();
                };
                bars.Add(bar);
            }
            var stop = new Timer();
            stop.Interval = seconds * 1000;
            stop.Tick += delegate { Application.Exit(); };
            stop.Start();
            Application.Run();
            menu.Dispose();
            foreach (BarWindow bar in bars) bar.Dispose();
            owner.Dispose();
            log.WriteLine("exit");
            log.Dispose();
            return 0;
        }

        private static bool IsLight()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                return value is int && (int)value == 1;
            }
        }

        // "--five 100"처럼 이름 뒤의 숫자. 없으면 기본값.
        private static double Number(string[] args, string name, double fallback)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? double.Parse(args[i + 1], CultureInfo.InvariantCulture) : fallback;
        }
    }
}
