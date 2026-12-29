using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UsageBar
{
    // 다시 읽은 결과. Unchanged: 수정 시각·크기가 그대로라 해석하지 않았다(같은 손상 파일을 매번 기록하지 않게, C3 검토).
    public enum ReadStatus { Unchanged, Missing, Ok, Corrupt, Failed }

    public sealed class UsageRead
    {
        public ReadStatus Status;
        public UsageSnapshot Snapshot;
        public string Signature;
        public Exception Error;
    }

    // usage.json 읽기(8장). 손상이면 Corrupt(부르는 쪽이 직전 정상 값을 유지), 잠김·권한은 Failed(C3 검토: 부르는 쪽이 받는다).
    public static class UsageReader
    {
        public static UsageRead Read(string path, string lastSignature)
        {
            var result = new UsageRead();
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    result.Status = ReadStatus.Missing;
                    return result;
                }
                result.Signature = FileSignature(info);
                if (result.Signature == lastSignature)
                {
                    result.Status = ReadStatus.Unchanged;
                    return result;
                }
                string text = SharedFile.ReadAllText(path);
                try
                {
                    result.Snapshot = UsageData.ParseUsageFile(text);
                    result.Status = ReadStatus.Ok;
                }
                catch (Exception ex)
                {
                    result.Status = ReadStatus.Corrupt;
                    result.Error = ex;
                }
            }
            catch (Exception ex)
            {
                result.Status = ReadStatus.Failed;
                result.Signature = null;
                result.Error = ex;
            }
            return result;
        }

        public static string FileSignature(FileInfo info)
        {
            return info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture) + ":" + info.Length.ToString(CultureInfo.InvariantCulture);
        }
    }

    public sealed class ConfigRead
    {
        public ReadStatus Status;
        public AppConfig Config;
        public List<string> InvalidKeys = new List<string>();
        public string Signature;
        public Exception Error;
    }

    // 9장 변경 감시로 config.json을 다시 읽는다(확인 1, C6 검토). 시작할 때(AppConfig.LoadOrCreate)와 달리
    // .broken 보관·새로 만들기를 하지 않는다: 없으면 Missing(기본값), 손상이면 Corrupt, 읽기 실패면 Failed(둘 다 직전 설정 유지).
    public static class ConfigReader
    {
        public static ConfigRead Read(string path, string lastSignature)
        {
            var result = new ConfigRead();
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    result.Status = ReadStatus.Missing;
                    return result;
                }
                result.Signature = UsageReader.FileSignature(info);
                if (result.Signature == lastSignature)
                {
                    result.Status = ReadStatus.Unchanged;
                    return result;
                }
                string text = SharedFile.ReadAllText(path);
                try
                {
                    result.Config = AppConfig.Parse(text, result.InvalidKeys);
                    result.Status = ReadStatus.Ok;
                }
                catch (Exception ex)
                {
                    result.Status = ReadStatus.Corrupt;
                    result.Error = ex;
                }
            }
            catch (Exception ex)
            {
                result.Status = ReadStatus.Failed;
                result.Signature = null;
                result.Error = ex;
            }
            return result;
        }
    }

    public sealed class SettingsRead
    {
        public ReadStatus Status;
        public ConnectionState Connection;
        public string Signature;
        public Exception Error;
    }

    // 5.3·6.5: settings.json의 연결 상태. 바뀌었을 때만 다시 읽는다. 경로가 잘못됐거나(C2 검토) UTF-8이 아니면(C7 검토) 미연결로 본다.
    // 잠김·권한으로 읽지 못하면 Failed: 부르는 쪽이 직전 상태를 유지한다(확인 2).
    public static class SettingsStateReader
    {
        public static SettingsRead Read(Func<string> settingsPath, string exePath, string lastSignature)
        {
            var result = new SettingsRead();
            string path;
            try
            {
                path = settingsPath();
            }
            catch (Exception ex)
            {
                result.Status = lastSignature == "path-error" ? ReadStatus.Unchanged : ReadStatus.Ok;
                result.Connection = ConnectionState.NotConnected;
                result.Signature = "path-error";
                result.Error = ex;
                return result;
            }
            try
            {
                var info = new FileInfo(path);
                result.Signature = path + "|" + (info.Exists ? UsageReader.FileSignature(info) : "missing");
                if (result.Signature == lastSignature)
                {
                    result.Status = ReadStatus.Unchanged;
                    return result;
                }
                string text;
                try
                {
                    text = ClaudeSettings.ReadOrNull(path);
                }
                catch (InvalidDataException)
                {
                    result.Status = ReadStatus.Ok;
                    result.Connection = ConnectionState.NotConnected;
                    return result;
                }
                result.Status = text == null ? ReadStatus.Missing : ReadStatus.Ok;
                result.Connection = ClaudeSettings.GetState(text, exePath, File.Exists);
            }
            catch (Exception ex)
            {
                result.Status = ReadStatus.Failed;
                result.Signature = null;
                result.Error = ex;
            }
            return result;
        }
    }

    public static class GuiTiming
    {
        public const int MinuteSlackMs = 250;

        // 다음 분 경계 직후까지 남은 ms. 6.2 남은 시간은 분 단위로 내림하고 resets_at은 분 단위로 딱 떨어져(13장 7)
        // 표시는 분 경계에서 바뀐다. 타이머가 조금 일찍 불려도 경계를 넘기도록 250ms를 더한다.
        public static int MsToNextMinute(DateTime now)
        {
            return 60000 - (now.Second * 1000 + now.Millisecond) + MinuteSlackMs;
        }
    }

    public static class ThemeReader
    {
        // 6.1: 작업표시줄 테마(SystemUsesLightTheme). 값이 없거나 읽지 못하면 다크로 본다(값이 없던 Windows 10 작업표시줄은 다크).
        public static bool IsLightTaskbar()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("SystemUsesLightTheme");
                    return value is int && (int)value == 1;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    // settings.json 연결 상태(5.3)·자동 실행(6.5) 읽기가 겹칠 때의 판단(12단계 Step 2, 전체 검토 E2). UI 스레드에서만 쓴다.
    // 읽는 중에 온 2초 점검은 버린다. 메뉴 뒤 강제 읽기는 버리지 않고, 지금 읽기가 끝난 뒤 강제로 한 번 더 읽는다(여럿이 와도 한 번).
    public sealed class RefreshGate
    {
        private bool running;
        private bool forcePending;

        // 읽기 반복: 시작할 수 있으면 읽고, 남은 강제 읽기가 있으면 강제로 다시 읽는다. readOnce가 false면(앱 종료) 멈춘다.
        // 읽기의 예외는 돌려준 Task에 담기고, 문은 풀린다.
        public async Task RunAsync(bool force, Func<bool, Task<bool>> readOnce)
        {
            if (!TryStart(force)) return;
            try
            {
                do
                {
                    if (!await readOnce(force)) return;
                    force = true;   // 읽는 동안 온 메뉴 뒤 읽기는 강제(E2)
                }
                while (Again());
            }
            finally
            {
                Done();
            }
        }

        // 지금 읽기를 시작하면 true. 이미 읽는 중이면 false(강제 읽기면 끝난 뒤 한 번 더 읽도록 남긴다).
        public bool TryStart(bool force)
        {
            if (running)
            {
                if (force) forcePending = true;
                return false;
            }
            running = true;
            return true;
        }

        // 읽기 하나가 끝났을 때: 남은 강제 읽기가 있으면 true(이어서 강제로 읽는다).
        public bool Again()
        {
            if (!forcePending) return false;
            forcePending = false;
            return true;
        }

        // 읽기를 마침(예외·종료 포함). 남은 강제 읽기는 버리고 다음 점검에 맡긴다.
        public void Done()
        {
            running = false;
            forcePending = false;
        }
    }

    // GUI 전체 흐름(T6): 시작, usage.json·config.json 감시와 1분 타이머(3장), 2초 상태 확인(settings.json 연결 상태 5.3·자동 실행 6.5),
    // 테마·시간대 변경(6.1·6.4), 두 번째 실행 메뉴(6.5). 지역 설정(시각 형식)을 바꾸면 다시 시작할 때 반영된다. 파일·레지스트리 작업은 백그라운드에서 하고 결과만 UI 스레드에서 반영한다(7.1 4).
    // 메뉴·대화상자는 T7(AppMenu.cs)이 아래 partial 메서드를 구현해 붙인다.
    internal sealed partial class GuiApp : IDisposable
    {
        public const int UsageDelayMs = 200;     // usage.json 이벤트를 모아서 한 번 읽는다
        public const int ConfigDelayMs = 300;    // config.json 이벤트를 모아서 한 번 읽는다
        public const int ConfigRetryMs = 500;    // 손상으로 읽히면 편집기가 저장하는 중일 수 있어 한 번 더 기다린다(C6 검토)
        public const int StateIntervalMs = 2000; // settings.json·자동 실행 상태 확인(2초 점검과 같은 주기)

        private sealed class StateRead
        {
            public SettingsRead Settings;
            public bool AutoStart;
            public Exception AutoStartError;
        }

        private readonly SynchronizationContext ui;
        private readonly OwnerWindow owner;
        private readonly TaskbarHost host;
        private readonly string exePath;
        private readonly System.Windows.Forms.Timer minuteTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer stateTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer usageDelay = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer configDelay = new System.Windows.Forms.Timer();
        private FileSystemWatcher usageWatcher;
        private FileSystemWatcher configWatcher;

        private AppConfig config = new AppConfig();
        private Lang lang;
        private bool light;
        private UsageSnapshot snapshot;
        private ConnectionState connection = ConnectionState.NotConnected;
        private bool autoStart;
        private string usageSignature;
        private string configSignature;
        private string settingsSignature;
        private bool usageFailing;
        private bool configFailing;
        private bool settingsFailing;
        private bool autoStartFailing;
        private bool watchFailing;
        private readonly RefreshGate refreshGate = new RefreshGate();   // 상태 읽기 겹침(5.3·6.5, E2)
        private bool rendering;        // Render가 미니 창을 다시 놓는 중(패널은 끝에서 한 번 맞춘다)
        private PanelWindow panel;     // 6.7 패널(D6). 처음 열 때 만든다
        private bool disposed;
        private bool removing;         // 메뉴로 제거하는 중(11.3 4): 타이머·감시를 다시 켜지 않는다

        // 6.5 두 번째 실행 알림. 고정 WM_APP 번호는 다른 프로그램의 방송과 겹칠 수 있어 이름으로 등록한다(실패하면 0).
        private static readonly uint ShowMenuMessage = Native.RegisterWindowMessage("UsageBar.ShowMenu.7d0c5e7a");

        partial void ShowAppMenu();                     // T7: 6.5 메뉴(D5: 직접 그린 메뉴)
        partial void CloseAppMenu();                    // D5: 미니 창을 누르면 메뉴를 닫는다
        partial void DisposeAppMenu();
        partial void OnStarted(bool configCreated);      // T7: 6.6 첫 실행 안내(config.json을 새로 만들었는지)

        public static int Run(bool forceOverlay)
        {
            // await 뒤 이어지는 코드가 UI 스레드로 돌아오게 한다(Control을 만들지 않으므로 직접 설치).
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            using (var app = new GuiApp(forceOverlay))
            {
                app.Start();
                Application.Run();
            }
            return 0;
        }

        // 3장, 9단계: 로컬 앱 데이터 폴더를 모르면 안내하고 끝낸다(설정은 읽을 수 없으므로 OS 표시 언어를 따른다).
        public static void ShowNoDataFolder()
        {
            Strings t = Strings.For(Localization.Resolve(null, CultureInfo.CurrentUICulture));
            MessageBox.Show(t.NoDataFolderContent, t.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // 6.5: 두 번째 실행. 실행 중인 쪽의 주인 창에 메뉴를 열라고 알리고, 메뉴가 앞에 뜨도록 그 프로세스에 전경 권한을 넘긴다.
        public static void NotifyRunningInstance()
        {
            IntPtr hwnd = Native.FindWindow(null, OwnerWindow.Caption);
            if (hwnd == IntPtr.Zero) return;
            uint processId;
            Native.GetWindowThreadProcessId(hwnd, out processId);
            Native.AllowSetForegroundWindow(processId);
            if (ShowMenuMessage != 0) Native.PostMessage(hwnd, ShowMenuMessage, IntPtr.Zero, IntPtr.Zero);
        }

        private GuiApp(bool forceOverlay)
        {
            ui = SynchronizationContext.Current;
            exePath = AppPaths.ExePath;
            owner = new OwnerWindow();
            owner.AddHandler(OnOwnerMessage);
            // 6.5, 11단계 결정: 관리자 권한으로 실행 중이면 일반 권한으로 한 번 더 실행해도 메뉴가 뜨게 메뉴 알림 하나만 허용한다.
            IntPtr ownerHandle = owner.Handle;
            if (!SingleInstance.AllowMenuMessage(SingleInstance.IsElevated(), ShowMenuMessage,
                m => Native.ChangeWindowMessageFilterEx(ownerHandle, m, Native.MSGFLT_ALLOW, IntPtr.Zero)))
            {
                ErrorLog.Note("Gui.MessageFilter", "ChangeWindowMessageFilterEx failed");
            }
            host = new TaskbarHost(owner, forceOverlay);
            host.RightClick += delegate { ShowMenu(); };
            host.Pressed += delegate { CloseAppMenu(); };   // 미니 창은 눌러도 활성 창을 바꾸지 않아 메뉴가 스스로 닫히지 않는다(D5)
            host.LeftClick += OnBarLeftClick;
            host.WindowChanged += OnBarChanged;
            minuteTimer.Tick += delegate { OnMinute(); };
            stateTimer.Interval = StateIntervalMs;
            stateTimer.Tick += async delegate { await RefreshStateAsync(false); };
            usageDelay.Interval = UsageDelayMs;
            usageDelay.Tick += delegate
            {
                usageDelay.Stop();
                ReloadUsage();
            };
            configDelay.Interval = ConfigDelayMs;
            configDelay.Tick += delegate
            {
                configDelay.Stop();
                ReloadConfig();
            };
        }

        // 작업표시줄에 붙기 전이라 여기서는 UI 스레드에서 바로 읽는다(탐색기와 입력 처리가 묶이기 전).
        private void Start()
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Gui.DataDir", ex);
            }
            UsageStore.CleanupTempFiles(AppPaths.DataDir);   // 4.2: 남은 usage.json.*.tmp
            ConfigLoad load = AppConfig.LoadOrCreate(AppPaths.ConfigPath);
            config = load.Config;
            configSignature = Signature(AppPaths.ConfigPath);
            lang = Localization.Resolve(config.Language, CultureInfo.CurrentUICulture);
            light = ThemeReader.IsLightTaskbar();
            ApplyUsage(UsageReader.Read(AppPaths.UsagePath, null));
            StateRead state = ReadState(null, exePath);
            ApplySettings(state.Settings);
            ApplyAutoStart(state);
            Native.InitCommonControls();
            host.Start();
            Render();
            EnsureWatchers();
            ScheduleMinute();
            stateTimer.Start();
            OnStarted(load.Created);
        }

        private static string Signature(string path)
        {
            try
            {
                var info = new FileInfo(path);
                return info.Exists ? UsageReader.FileSignature(info) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // 데이터 폴더의 파일 하나를 감시한다(3장). 이벤트는 다른 스레드에서 오므로 UI 스레드로 넘겨 지연 타이머를 다시 건다.
        private FileSystemWatcher Watch(string fileName, System.Windows.Forms.Timer delay)
        {
            try
            {
                var watcher = new FileSystemWatcher(AppPaths.DataDir, fileName);
                watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime;
                FileSystemEventHandler changed = delegate { Post(delegate { Restart(delay); }); };
                watcher.Changed += changed;
                watcher.Created += changed;
                watcher.Deleted += changed;
                watcher.Renamed += delegate { Post(delegate { Restart(delay); }); };
                watcher.Error += delegate { Post(delegate { Restart(delay); }); };
                watcher.EnableRaisingEvents = true;
                return watcher;
            }
            catch (Exception ex)
            {
                if (!watchFailing) ErrorLog.Write("Gui.Watch", ex);   // 실패가 시작될 때 한 번만 기록한다
                watchFailing = true;
                return null;
            }
        }

        // 감시가 없거나 Win32 오류로 꺼졌으면(데이터 폴더 삭제 등, .NET이 EnableRaisingEvents를 끈다) 다시 건다.
        // 그동안 놓친 변경은 1분 타이머가 usage.json·config.json을 다시 읽어 메운다.
        private void EnsureWatchers()
        {
            usageWatcher = Rewatch(usageWatcher, "usage.json", usageDelay);
            configWatcher = Rewatch(configWatcher, "config.json", configDelay);
            if (usageWatcher != null && configWatcher != null) watchFailing = false;
        }

        private FileSystemWatcher Rewatch(FileSystemWatcher current, string fileName, System.Windows.Forms.Timer delay)
        {
            if (current != null && current.EnableRaisingEvents) return current;
            if (current != null) current.Dispose();
            return Watch(fileName, delay);
        }

        // 11.3 4: 데이터 폴더를 지우기 전에 타이머와 파일 감시를 멈춘다. 감시가 폴더를 잡고 있으면 지우지 못하고,
        // 지운 뒤 다시 읽으면 없는 설정·값으로 바뀐다. 시간대 변경이나 이미 예약된 감시 이벤트가 다시 켜지 못하게 removing을 먼저 세운다.
        private void StopWatching()
        {
            removing = true;
            minuteTimer.Stop();
            stateTimer.Stop();
            usageDelay.Stop();
            configDelay.Stop();
            if (usageWatcher != null) usageWatcher.Dispose();
            if (configWatcher != null) configWatcher.Dispose();
        }

        private void Post(Action action)
        {
            ui.Post(delegate
            {
                if (!disposed && !removing) action();
            }, null);
        }

        private static void Restart(System.Windows.Forms.Timer timer)
        {
            timer.Stop();
            timer.Start();
        }

        private async void ReloadUsage()
        {
            string last = usageSignature;
            UsageRead read = await Task.Run(() => UsageReader.Read(AppPaths.UsagePath, last));
            if (disposed) return;
            if (ApplyUsage(read)) Render();
        }

        // 8장: 손상이면 직전 정상 값을 유지하고 같은 파일 내용에는 한 번만 기록한다. 없으면(표시 초기화·삭제) 값 없음.
        private bool ApplyUsage(UsageRead read)
        {
            switch (read.Status)
            {
                case ReadStatus.Missing:
                    usageSignature = null;
                    usageFailing = false;
                    if (snapshot == null) return false;
                    snapshot = null;
                    return true;
                case ReadStatus.Ok:
                    usageSignature = read.Signature;
                    usageFailing = false;
                    snapshot = read.Snapshot;
                    return true;
                case ReadStatus.Corrupt:
                    usageSignature = read.Signature;
                    ErrorLog.Write("Gui.UsageParse", read.Error);
                    return false;
                case ReadStatus.Failed:
                    if (!usageFailing) ErrorLog.Write("Gui.UsageRead", read.Error);
                    usageFailing = true;
                    return false;
                default:
                    return false;
            }
        }

        private async void ReloadConfig()
        {
            string last = configSignature;
            ConfigRead read = await Task.Run(() => ConfigReader.Read(AppPaths.ConfigPath, last));
            if (disposed) return;
            if (read.Status == ReadStatus.Corrupt)
            {
                await Task.Delay(ConfigRetryMs);   // 편집기가 저장하는 중이면 잠깐 뒤 다시 읽는다(C6 검토)
                if (disposed) return;
                read = await Task.Run(() => ConfigReader.Read(AppPaths.ConfigPath, last));
                if (disposed) return;
            }
            if (ApplyConfig(read)) Render();
        }

        // 9장 감시 반영(확인 1): 없으면 기본값, 손상·읽기 실패면 직전 설정을 유지한다(.broken 보관·새로 만들기 없음).
        private bool ApplyConfig(ConfigRead read)
        {
            switch (read.Status)
            {
                case ReadStatus.Missing:
                    configSignature = null;
                    configFailing = false;
                    SetConfig(new AppConfig());
                    return true;
                case ReadStatus.Ok:
                    configSignature = read.Signature;
                    configFailing = false;
                    foreach (string key in read.InvalidKeys) ErrorLog.Note("Config", "invalid value, using default: " + key);
                    SetConfig(read.Config);
                    return true;
                case ReadStatus.Corrupt:
                    configSignature = read.Signature;
                    ErrorLog.Write("Gui.ConfigParse", read.Error);
                    return false;
                case ReadStatus.Failed:
                    if (!configFailing) ErrorLog.Write("Gui.ConfigRead", read.Error);
                    configFailing = true;
                    return false;
                default:
                    return false;
            }
        }

        private void SetConfig(AppConfig next)
        {
            config = next;
            lang = Localization.Resolve(config.Language, CultureInfo.CurrentUICulture);
        }

        // 그릴 값과 툴팁 카드 내용을 만들어 모든 작업표시줄에 넘긴다(7.4 2). 툴팁 시각은 OS 지역 설정·로컬 시간대(6.4).
        private void Render()
        {
            if (disposed) return;
            long now = UnixTime.Now();
            BarModel model = BarModel.From(snapshot, now, config.Danger, config.StaleMinutes);
            TooltipContent tooltip = UsageFormatter.TooltipFor(snapshot, connection, now, config.Danger, lang, CultureInfo.CurrentCulture, TimeZoneInfo.Local);
            rendering = true;
            try
            {
                host.SetState(new BarState(model, BarTheme.For(light), tooltip, config.OffsetX));
            }
            finally
            {
                rendering = false;
            }
            UpdatePanel(now);
        }

        // 6.7: 미니 창을 왼쪽 클릭하면 패널을 열고, 그 미니 창에 열려 있으면 닫는다. 다른 미니 창이면 그 자리로 옮긴다.
        // 대화상자가 떠 있으면 앞으로 가져온다(6.5 "한 번에 하나만"에 패널도 들어간다).
        private void OnBarLeftClick(BarWindow bar)
        {
            if (disposed) return;
            if (menuBusy)
            {
                TaskDialogs.BringToFront();
                return;
            }
            if (panel != null && panel.Visible && panel.Bar == bar)
            {
                panel.Close();
                return;
            }
            PopupAnchor anchor = host.AnchorFor(bar);
            if (anchor == null) return;
            if (panel == null)
            {
                panel = new PanelWindow(owner);
                panel.Closed += OnPanelClosed;
                panel.GearClicked += delegate { Post(ShowMenu); };   // 6.7: 톱니 → 메뉴(패널 메시지 처리가 끝난 뒤에 연다)
            }
            panel.Show(bar, anchor, PanelContentAt(UnixTime.Now()), light);
            if (!panel.Visible) return;
            host.ActiveBar = bar;   // 6.1: 패널이 열려 있는 동안 그 미니 창은 호버 색
            UpdateTooltipBlock();
        }

        private PanelContent PanelContentAt(long now)
        {
            return PanelModel.Build(snapshot, connection, now, config, lang, CultureInfo.CurrentCulture, TimeZoneInfo.Local);
        }

        // 6.7: 열려 있는 동안 값·설정·테마가 바뀌면 바로 다시 그린다. 패널을 연 미니 창이 숨었으면 닫는다(D6 결정).
        private void UpdatePanel(long now)
        {
            if (panel == null || !panel.Visible) return;
            PopupAnchor anchor = host.AnchorFor(panel.Bar);
            if (anchor == null) panel.CloseNow();   // 미니 창이 숨으면 바로 닫는다(6.8 D7 결정)
            else panel.Show(panel.Bar, anchor, PanelContentAt(now), light);
        }

        // 미니 창을 다시 놓았거나 숨겼거나 없앴다: 패널이 그 창에 열려 있으면 따라가거나 닫는다(6.7 D6 결정).
        private void OnBarChanged(BarWindow bar)
        {
            if (rendering || panel == null || !panel.Visible || panel.Bar != bar) return;
            PopupAnchor anchor = host.AnchorFor(bar);
            if (anchor == null) panel.CloseNow();   // 미니 창이 숨으면 바로 닫는다(6.8 D7 결정)
            else panel.Follow(anchor);
        }

        private void OnPanelClosed()
        {
            if (disposed) return;
            host.ActiveBar = null;
            UpdateTooltipBlock();
        }

        private void ClosePanel()
        {
            if (panel != null) panel.Close();
        }

        // 메뉴·대화상자·패널이 떠 있는 동안 툴팁을 띄우지 않는다(6.4, D4 결정).
        private void UpdateTooltipBlock()
        {
            host.TooltipBlocked = menuBusy || (panel != null && panel.Visible);
        }

        private void ScheduleMinute()
        {
            if (removing) return;
            minuteTimer.Stop();
            minuteTimer.Interval = GuiTiming.MsToNextMinute(DateTime.UtcNow);
            minuteTimer.Start();
        }

        // 1분 타이머(3장): 남은 시간·초기화 경과·오래됨·"N분 전"을 다시 그리고, 감시가 놓친 변경이 있으면 읽는다.
        private void OnMinute()
        {
            ScheduleMinute();
            Render();
            EnsureWatchers();
            ReloadUsage();
            ReloadConfig();   // 서명이 같으면 해석하지 않는다. 손상·잠김 기록은 서명·configFailing으로 한 번만
        }

        // settings.json 연결 상태(5.3)와 자동 실행 상태(6.5)를 백그라운드에서 읽는다. force면 바뀌지 않았어도 다시 읽는다.
        private async Task RefreshStateAsync(bool force)
        {
            if (disposed) return;
            await refreshGate.RunAsync(force, async forced =>
            {
                string last = forced ? null : settingsSignature;
                string exe = exePath;
                StateRead read = await Task.Run(() => ReadState(last, exe));
                if (disposed) return false;
                bool changed = ApplySettings(read.Settings);
                changed |= ApplyAutoStart(read);
                if (changed) Render();
                return true;
            });
        }

        private static StateRead ReadState(string lastSignature, string exe)
        {
            var read = new StateRead();
            read.Settings = SettingsStateReader.Read(AppPaths.ClaudeSettingsPath, exe, lastSignature);
            try
            {
                read.AutoStart = AutoStart.IsEnabled(Registry.CurrentUser, exe);
            }
            catch (Exception ex)
            {
                read.AutoStartError = ex;
            }
            return read;
        }

        private bool ApplySettings(SettingsRead read)
        {
            switch (read.Status)
            {
                case ReadStatus.Unchanged:
                    return false;
                case ReadStatus.Failed:
                    if (!settingsFailing) ErrorLog.Write("Gui.SettingsRead", read.Error);
                    settingsFailing = true;
                    return false;   // 확인 2: 직전 상태 유지
                default:
                    settingsSignature = read.Signature;
                    settingsFailing = false;
                    if (read.Error != null) ErrorLog.Write("Gui.SettingsPath", read.Error);   // 잘못된 CLAUDE_CONFIG_DIR(C2 검토)
                    if (read.Connection == connection) return false;
                    connection = read.Connection;
                    return true;
            }
        }

        private bool ApplyAutoStart(StateRead read)
        {
            if (read.AutoStartError != null)
            {
                if (!autoStartFailing) ErrorLog.Write("Gui.AutoStart", read.AutoStartError);
                autoStartFailing = true;
                return false;
            }
            autoStartFailing = false;
            if (read.AutoStart == autoStart) return false;
            autoStart = read.AutoStart;
            return true;
        }

        private bool OnOwnerMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_SETTINGCHANGE:
                {
                    string area = m.LParam == IntPtr.Zero ? null : Marshal.PtrToStringUni(m.LParam);
                    if (area == "ImmersiveColorSet") RefreshTheme();   // 6.1 테마 변경
                    return false;
                }
                case Native.WM_TIMECHANGE:
                    OnTimeChange();
                    return false;
            }
            if (ShowMenuMessage != 0 && unchecked((uint)m.Msg) == ShowMenuMessage)
            {
                ShowMenu();
                return true;
            }
            return false;
        }

        // 6.4 로컬 시간대 변경. 시간대 레지스트리는 백그라운드에서 다시 읽고(7.1 4), 시계가 바뀌었을 수 있으니 1분 타이머도 다시 맞춘다.
        private async void OnTimeChange()
        {
            ScheduleMinute();
            await Task.Run(() =>
            {
                TimeZoneInfo.ClearCachedData();
                GC.KeepAlive(TimeZoneInfo.Local);
            });
            if (disposed) return;
            Render();
        }

        private async void RefreshTheme()
        {
            bool next = await Task.Run(() => ThemeReader.IsLightTaskbar());
            if (disposed) return;
            if (next != light)
            {
                light = next;
                Render();
            }
            host.RescanAll();   // 7.2.3: 테마 변경 때 다시 계산
        }

        private void ShowMenu()
        {
            ClosePanel();   // 6.7: 우클릭·톱니·두 번째 실행으로 메뉴를 열면 패널은 닫는다
            ShowAppMenu();
        }

        public void Exit()
        {
            Application.ExitThread();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            minuteTimer.Dispose();
            stateTimer.Dispose();
            usageDelay.Dispose();
            configDelay.Dispose();
            if (usageWatcher != null) usageWatcher.Dispose();
            if (configWatcher != null) configWatcher.Dispose();
            DisposeAppMenu();
            if (panel != null) panel.Dispose();
            host.Dispose();
            owner.Dispose();
        }
    }
}
