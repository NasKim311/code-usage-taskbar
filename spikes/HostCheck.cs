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
    // T5: TaskbarHost로 작업표시줄마다 미니 창을 띄우고(예시 값), 다시 계산한 때와 결과를 bin\HostCheck.log에 남긴다.
    // 앱 열고 닫기, 탐색기 다시 시작, 모니터·배율 바꾸기를 해 보며 미니 창이 따라오는지 본다. 우클릭 → "종료". 30분 뒤 끝남.
    // 인자: --overlay(겹침 방식), --seconds N
    // D3: 우클릭 메뉴 "5h 100% (자물쇠)"(체크로 켜고 끔)로 자물쇠 폭 변화와 다시 배치를, 마우스 올림으로 호버를 본다. 왼쪽 클릭은 기록에 남는다.
    internal static class HostCheck
    {
        private static StreamWriter log;
        private static bool limit;   // 5h를 100%로(자물쇠)

        [STAThread]
        private static int Main(string[] args)
        {
            bool overlay = Array.IndexOf(args, "--overlay") >= 0;
            int secondsIndex = Array.IndexOf(args, "--seconds");
            int seconds = secondsIndex >= 0 && secondsIndex + 1 < args.Length ? int.Parse(args[secondsIndex + 1], CultureInfo.InvariantCulture) : 1800;
            System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());   // 실제 앱(GuiApp.Run)과 같은 조건
            log = new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HostCheck.log"), false, new UTF8Encoding(false));
            log.AutoFlush = true;
            Write("start overlay=" + overlay);

            UsageBar.Native.InitCommonControls();
            var owner = new OwnerWindow();
            var host = new TaskbarHost(owner, overlay);
            host.Traced += Write;
            host.RightClick += delegate
            {
                var items = new List<PopupMenu.Item>();
                items.Add(new PopupMenu.Item(2, "5h 100% (자물쇠)", limit));
                items.Add(PopupMenu.Item.Line());
                items.Add(new PopupMenu.Item(1, "종료", false));
                int picked = PopupMenu.Show(owner, items);
                if (picked == 1) Application.Exit();
                if (picked == 2)
                {
                    limit = !limit;
                    Write("limit " + limit);
                    host.SetState(Sample());
                }
            };
            host.LeftClick += delegate { Write("left click"); };
            host.Start();
            host.SetState(Sample());
            var minute = new Timer();
            minute.Interval = 60 * 1000;
            minute.Tick += delegate { host.SetState(Sample()); };
            minute.Start();
            var stop = new Timer();
            stop.Interval = seconds * 1000;
            stop.Tick += delegate { Application.Exit(); };
            stop.Start();
            Application.Run();
            host.Dispose();
            owner.Dispose();
            Write("exit");
            log.Dispose();
            return 0;
        }

        private static BarState Sample()
        {
            long now = UnixTime.Now();
            var snapshot = new UsageSnapshot();
            snapshot.UpdatedAt = now - 180;
            snapshot.Available = true;
            snapshot.FiveHour = new LimitWindow(limit ? 100 : 81.4, now + 4800);
            snapshot.SevenDay = new LimitWindow(59, now + 3 * 86400 + 4 * 3600);
            string tooltip = UsageFormatter.Tooltip(snapshot, ConnectionState.Connected, now,
                Localization.Resolve("auto", CultureInfo.CurrentUICulture), CultureInfo.CurrentCulture, TimeZoneInfo.Local);
            return new BarState(BarModel.From(snapshot, now, 80, 30), BarTheme.For(IsLight()), tooltip, 0);
        }

        private static bool IsLight()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                return value is int && (int)value == 1;
            }
        }

        private static void Write(string text)
        {
            log.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + text);
        }
    }
}
