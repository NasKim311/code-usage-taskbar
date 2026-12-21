using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using UsageBar;

namespace UsageBarSpikes
{
    // T5: TaskbarHost로 작업표시줄마다 미니 창을 띄우고(예시 값), 다시 계산한 때와 결과를 bin\HostCheck.log에 남긴다.
    // 앱 열고 닫기, 탐색기 다시 시작, 모니터·배율 바꾸기를 해 보며 미니 창이 따라오는지 본다. 우클릭 → "종료". 30분 뒤 끝남.
    // 인자: --overlay(겹침 방식), --seconds N
    // D3: 우클릭 메뉴 "5h 100% (자물쇠)"(체크로 켜고 끔)로 자물쇠 폭 변화와 다시 배치를, 마우스 올림으로 호버를 본다. 왼쪽 클릭은 기록에 남는다.
    // D4: 마우스를 올리면 직접 그린 툴팁(6.4)이 뜬다. 우클릭 메뉴로 툴팁 상태(8장), 영어, 다크·라이트를 바꿔 본다.
    // D5: 우클릭 메뉴는 앱과 같은 직접 그린 메뉴(MenuWindow, 6.5)다. 메뉴 테마는 "테마" 항목을 따른다.
    // D6: 왼쪽 클릭으로 패널(PanelWindow, 6.7)을 열고 닫는다. 상태·영어·테마는 우클릭 메뉴를 따르고, 톱니는 메뉴를 연다.
    internal static class HostCheck
    {
        private static StreamWriter log;
        private static bool limit;     // 5h를 100%로(자물쇠)
        private static int sample;     // SampleNames 순서
        private static bool english;
        private static int theme;      // 0 시스템, 1 다크, 2 라이트
        private static readonly string[] SampleNames =
        {
            "평소(68% · 41%)", "위험(5h 86%)", "미연결", "연결됨 · 데이터 없음", "N/A", "5h 초기화됨 + 7d 값 없음", "경로 불일치", "오래됨(34분)",
        };
        private static UsageSnapshot snapshot;      // 마지막 Sample()의 값(패널이 같은 값을 쓴다)
        private static ConnectionState connection;
        private static Lang lang;
        private static CultureInfo time;
        private static readonly string[] ThemeNames = { "시스템", "다크", "라이트" };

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

            System.Threading.SynchronizationContext ui = System.Threading.SynchronizationContext.Current;
            UsageBar.Native.InitCommonControls();
            var owner = new OwnerWindow();
            var host = new TaskbarHost(owner, overlay);
            host.Traced += Write;
            var menu = new MenuWindow(owner);
            var panel = new PanelWindow(owner);
            bool menuOpen = false;
            // 앱(GuiApp)과 같다: 메뉴·패널이 떠 있는 동안 툴팁을 띄우지 않는다(6.4)
            Action updateBlock = delegate { host.TooltipBlocked = menuOpen || panel.Visible; };
            Action refreshPanel = delegate
            {
                if (!panel.Visible) return;
                PopupAnchor anchor = host.AnchorFor(panel.Bar);
                if (anchor == null) panel.CloseNow();
                else panel.Show(panel.Bar, anchor, PanelSample(), CurrentLight());
            };
            host.Pressed += delegate { menu.Close(); };   // 앱(GuiApp)과 같다: 미니 창을 누르면 메뉴를 닫는다
            Func<Task> showMenu = async delegate
            {
                panel.Close();   // 6.7: 메뉴를 열면 패널은 닫는다
                var items = new List<MenuRow>();
                items.Add(new MenuRow(2, "5h 100% (자물쇠)", limit));
                items.Add(MenuRow.Line());
                for (int i = 0; i < SampleNames.Length; i++) items.Add(new MenuRow(10 + i, "상태: " + SampleNames[i], sample == i));
                items.Add(MenuRow.Line());
                items.Add(new MenuRow(3, "영어", english));
                items.Add(new MenuRow(4, "테마: " + ThemeNames[theme] + " (누르면 바뀜)", false));
                items.Add(MenuRow.Line());
                items.Add(new MenuRow(1, "종료", false));
                menuOpen = true;
                updateBlock();
                int picked = await menu.ShowAsync(items, CurrentLight());
                menuOpen = false;
                updateBlock();
                Write("menu picked=" + picked);
                if (picked == 1) Application.Exit();
                if (picked == 2) limit = !limit;
                if (picked == 3) english = !english;
                if (picked == 4) theme = (theme + 1) % ThemeNames.Length;
                if (picked >= 10 && picked < 10 + SampleNames.Length) sample = picked - 10;
                if (picked >= 2)
                {
                    Write("limit " + limit + ", sample " + sample + ", english " + english + ", theme " + ThemeNames[theme]);
                    host.SetState(Sample());
                }
            };
            host.RightClick += delegate { showMenu(); };
            panel.Closed += delegate
            {
                Write("panel closed");
                host.ActiveBar = null;
                updateBlock();
            };
            panel.GearClicked += delegate
            {
                Write("panel gear");
                ui.Post(delegate { showMenu(); }, null);   // 패널 메시지 처리가 끝난 뒤에 연다(앱의 Post와 같다)
            };
            host.LeftClick += bar =>
            {
                Write("left click");
                if (menuOpen) return;
                if (panel.Visible && panel.Bar == bar)
                {
                    panel.Close();
                    return;
                }
                PopupAnchor anchor = host.AnchorFor(bar);
                if (anchor == null) return;
                panel.Show(bar, anchor, PanelSample(), CurrentLight());
                if (!panel.Visible) return;
                Write("panel open scale " + anchor.Scale.ToString("0.##", CultureInfo.InvariantCulture));
                host.ActiveBar = bar;
                updateBlock();
            };
            host.WindowChanged += bar =>
            {
                if (!panel.Visible || panel.Bar != bar) return;
                PopupAnchor anchor = host.AnchorFor(bar);
                if (anchor == null) panel.CloseNow();
                else panel.Follow(anchor);
            };
            host.Start();
            host.SetState(Sample());
            var minute = new Timer();
            minute.Interval = 60 * 1000;
            minute.Tick += delegate
            {
                host.SetState(Sample());
                refreshPanel();
            };
            minute.Start();
            var stop = new Timer();
            stop.Interval = seconds * 1000;
            stop.Tick += delegate { Application.Exit(); };
            stop.Start();
            Application.Run();
            panel.Dispose();
            menu.Dispose();
            host.Dispose();
            owner.Dispose();
            Write("exit");
            log.Dispose();
            return 0;
        }

        private static BarState Sample()
        {
            long now = UnixTime.Now();
            snapshot = null;
            connection = ConnectionState.Connected;
            if (sample == 2) connection = ConnectionState.NotConnected;
            if (sample == 4)
            {
                snapshot = new UsageSnapshot();   // available: false
                snapshot.UpdatedAt = now - 180;
            }
            if (sample <= 1 || sample >= 5)
            {
                snapshot = new UsageSnapshot();
                snapshot.UpdatedAt = now - 180;
                snapshot.Available = true;
                snapshot.FiveHour = new LimitWindow(limit ? 100 : sample == 1 ? 86 : 68, now + 4800);
                snapshot.SevenDay = new LimitWindow(41, now + 3 * 86400 + 4 * 3600);
                if (sample == 5)
                {
                    snapshot.FiveHour = new LimitWindow(68, now - 60);
                    snapshot.SevenDay = null;
                }
                if (sample == 6) connection = ConnectionState.PathMismatch;
                if (sample == 7) snapshot.UpdatedAt = now - 34 * 60;
            }
            lang = english ? Lang.En : Localization.Resolve("auto", CultureInfo.CurrentUICulture);
            time = english ? new CultureInfo("en-US", false) : CultureInfo.CurrentCulture;
            TooltipContent tooltip = UsageFormatter.TooltipFor(snapshot, connection, now, 80, lang, time, TimeZoneInfo.Local);
            return new BarState(BarModel.From(snapshot, now, 80, 30), BarTheme.For(CurrentLight()), tooltip, 0);
        }

        private static PanelContent PanelSample()
        {
            return PanelModel.Build(snapshot, connection, UnixTime.Now(), new AppConfig(), lang, time, TimeZoneInfo.Local);
        }

        private static bool CurrentLight()
        {
            return theme == 0 ? IsLight() : theme == 2;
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
