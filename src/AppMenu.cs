using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace UsageBar
{
    public enum MenuCommand { None = 0, Connect, Disconnect, Reconnect, AutoStart, OpenConfig, ResetDisplay, OpenDataFolder, OpenProgramFolder, About, Uninstall, Exit }

    public sealed class MenuEntry
    {
        public readonly MenuCommand Command;
        public readonly string Text;
        public readonly bool Checked;

        public MenuEntry(MenuCommand command, string text, bool isChecked)
        {
            Command = command;
            Text = text;
            Checked = isChecked;
        }

        public bool IsSeparator
        {
            get { return Command == MenuCommand.None; }
        }
    }

    // 6.5 메뉴(순수 로직). 연결 항목은 상태에 따라 하나만 보인다: 미연결 → 연결, 연결됨 → 연결 해제, 경로 불일치 → 다시 연결.
    public static class MenuModel
    {
        public static List<MenuEntry> Build(ConnectionState state, bool autoStart, Strings t)
        {
            var menu = new List<MenuEntry>();
            if (state == ConnectionState.Connected) menu.Add(new MenuEntry(MenuCommand.Disconnect, t.MenuDisconnect, false));
            else if (state == ConnectionState.PathMismatch) menu.Add(new MenuEntry(MenuCommand.Reconnect, t.MenuReconnect, false));
            else menu.Add(new MenuEntry(MenuCommand.Connect, t.MenuConnect, false));
            menu.Add(Separator());
            menu.Add(new MenuEntry(MenuCommand.AutoStart, t.MenuAutoStart, autoStart));
            menu.Add(new MenuEntry(MenuCommand.OpenConfig, t.MenuOpenConfig, false));
            menu.Add(new MenuEntry(MenuCommand.ResetDisplay, t.MenuResetDisplay, false));
            menu.Add(new MenuEntry(MenuCommand.OpenDataFolder, t.MenuOpenDataFolder, false));
            menu.Add(new MenuEntry(MenuCommand.OpenProgramFolder, t.MenuOpenProgramFolder, false));
            menu.Add(Separator());
            menu.Add(new MenuEntry(MenuCommand.About, t.MenuAbout, false));
            menu.Add(new MenuEntry(MenuCommand.Uninstall, t.MenuUninstall, false));
            menu.Add(new MenuEntry(MenuCommand.Exit, t.MenuExit, false));
            return menu;
        }

        private static MenuEntry Separator()
        {
            return new MenuEntry(MenuCommand.None, null, false);
        }
    }

    public static class FirstRun
    {
        // 6.6: config.json을 새로 만들었고(처음 실행) statusline이 연결되지 않았으면 묻는다.
        public static bool ShouldAsk(bool configCreated, ConnectionState state)
        {
            return configCreated && state == ConnectionState.NotConnected;
        }
    }

    public enum MenuRequestAction { BringToFront, FirstRun, Menu }

    // 6.6 첫 실행 안내를 한 번만 띄운다(전체 검토 E1). 시작할 때 세우고, 시작 뒤 예약한 표시와 메뉴 요청 중 먼저 처리되는 쪽이
    // 가져간다. Start는 메시지 루프 전에 끝나므로 예약보다 먼저 올 수 있는 것은 Start 도중 쌓인 두 번째 실행 알림뿐이다
    // (우클릭 같은 입력은 쌓인 메시지보다 늦게 처리된다). 그때는 메뉴 대신 안내를 띄운다: 안내가 버려지면 config.json은
    // 이미 생겨 다음 실행에도 다시 뜨지 않는다. UI 스레드에서만 쓴다.
    public sealed class FirstRunGate
    {
        private bool pending;

        public void Arm()
        {
            pending = true;
        }

        // 메뉴 요청(두 번째 실행·우클릭·톱니). busy: 메뉴나 대화상자가 떠 있음.
        // 순서가 중요하다: 떠 있는 동안 안내를 가져가면 FirstRunAsync가 busy로 그냥 끝나 안내가 사라진다.
        public MenuRequestAction MenuRequest(bool busy)
        {
            if (busy) return MenuRequestAction.BringToFront;   // 6.5: 대화상자가 떠 있으면 앞으로 가져온다. 메뉴가 열린 동안이면 아무것도 하지 않는다
            if (Take()) return MenuRequestAction.FirstRun;
            return MenuRequestAction.Menu;
        }

        // 시작 뒤 예약한 표시. 띄울 차례면 true. busy 확인은 방어용이다(지금은 안내가 남은 채 메뉴가 열릴 수 없다).
        public bool Scheduled(bool busy)
        {
            return !busy && Take();
        }

        private bool Take()
        {
            if (!pending) return false;
            pending = false;
            return true;
        }
    }

    public enum FlowProblem { None, BadConfigDir, Unreadable, InvalidJson, GitBashMissing, Compound, Unsupported, ExePath, ExeName, AlreadyConnected, AlreadyDisconnected, Changed, SaveFailed, StillConnected, NotVerified }

    // 5.1·5.2 연결·해제 준비와 저장(백그라운드에서 부른다). 확인 창은 GuiApp이 띄운다.
    public sealed class SettingsFlow
    {
        public FlowProblem Problem;
        public string SettingsPath;
        public string Text;          // 읽은 내용(파일이 없으면 null). 저장할 때 그 사이 바뀌었는지 비교한다(5.1 4)
        public SettingsPlan Plan;

        // 5.1: settings.json을 먼저 읽고(2), 그 내용으로 Git Bash를 확인한 뒤(1, C8 검토) 계획을 세운다.
        // findGitBash: settings.json 내용(UTF-8이 아니면 null: env 후보만 건너뜀) → bash.exe 경로, 못 찾으면 null.
        public static SettingsFlow PrepareConnect(Func<string> settingsPath, string exePath, Func<string, string> findGitBash)
        {
            var flow = new SettingsFlow();
            if (!Read(flow, settingsPath)) return flow;
            bool invalid = flow.Problem == FlowProblem.InvalidJson;
            if (findGitBash(invalid ? null : flow.Text) == null)
            {
                flow.Problem = FlowProblem.GitBashMissing;
                return flow;
            }
            if (invalid) return flow;   // Git Bash를 찾았으면 JSON 오류로 안내한다(C8 검토)
            flow.Plan = ClaudeSettings.PlanConnect(flow.Text, exePath);
            flow.Problem = ProblemFor(flow.Plan.Outcome);
            return flow;
        }

        public static SettingsFlow PrepareDisconnect(Func<string> settingsPath)
        {
            var flow = new SettingsFlow();
            if (!Read(flow, settingsPath) || flow.Problem != FlowProblem.None) return flow;
            flow.Plan = ClaudeSettings.PlanDisconnect(flow.Text);
            flow.Problem = ProblemFor(flow.Plan.Outcome);
            return flow;
        }

        // 11.3 메뉴로 제거. 연결되지 않았거나 파일이 없으면 해제를 건너뛴다(Problem None, Plan.Changes false).
        // 연결된 형태(5.1)가 아닌데 UsageBar를 실행하는 명령이면 뗄 수 없고 브리지도 계속 실행되므로 멈춘다(StillConnected).
        // 파일이 정말 없는지 확인할 수 없으면(끊긴 드라이브·네트워크 폴더 등) 멈춘다(Unreadable).
        public static SettingsFlow PrepareUninstall(Func<string> settingsPath)
        {
            SettingsFlow flow = PrepareDisconnect(settingsPath);
            if (flow.Problem != FlowProblem.AlreadyDisconnected) return flow;
            if (flow.Text == null && !IsMissing(flow.SettingsPath)) flow.Problem = FlowProblem.Unreadable;
            else flow.Problem = RunsUsageBar(flow.Plan.OldCommand) ? FlowProblem.StillConnected : FlowProblem.None;
            return flow;
        }

        // 해제를 저장한 뒤에는 읽기 문제의 안내("파일을 바꾸지 않았습니다")가 틀리므로 확인 실패로 알린다.
        public static FlowProblem ProblemForVerify(FlowProblem problem)
        {
            return problem == FlowProblem.None || problem == FlowProblem.StillConnected ? problem : FlowProblem.NotVerified;
        }

        // Git Bash는 .exe 없이도 실행하고, 받을 때 이름이 "UsageBar (1).exe"가 될 수도 있어 UsageBar와 브리지 옵션이 함께 있는 것도 본다.
        private static bool RunsUsageBar(string command)
        {
            if (command == null) return false;
            if (command.IndexOf(StatusLineCommand.ExeFileName, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return command.IndexOf("UsageBar", StringComparison.OrdinalIgnoreCase) >= 0
                && (command.Contains("--tee") || command.Contains("--statusline"));
        }

        // File.Exists는 접근하지 못해도 false라 "없음"과 구분되지 않는다. 위 폴더로 올라가며 확인해, 있는 폴더 안에
        // 그 이름이 없을 때만 없음으로 본다. 끊긴 드라이브·공유·폴더 연결, 그 자리에 폴더가 있는 경우는 false다.
        private static bool IsMissing(string path)
        {
            for (string at = path; !string.IsNullOrEmpty(at); at = Path.GetDirectoryName(at))
            {
                try
                {
                    File.GetAttributes(at);
                    return false;
                }
                catch (FileNotFoundException) { return true; }
                catch (DirectoryNotFoundException) { }   // 위 폴더도 없음: 한 단계 위에서 다시 본다
                catch (Exception) { return false; }
            }
            return false;
        }

        // 11.3 3: 해제한 뒤(건너뛴 경우도) 다시 읽어 확인한다. None이 아니면 백업을 포함해 아무 파일도 지우지 않는다.
        public static SettingsFlow VerifyRemoved(Func<string> settingsPath)
        {
            SettingsFlow flow = PrepareUninstall(settingsPath);
            if (flow.Problem == FlowProblem.None && flow.Plan.Changes) flow.Problem = FlowProblem.StillConnected;
            return flow;
        }

        // 11.3 2·3: 바꿀 것이 있으면 해제를 저장하고, 다시 읽어 확인한다. Problem이 None일 때만 삭제로 넘어간다.
        // flow는 PrepareUninstall이 문제 없이 끝난 것이다. 돌려주는 Plan.OldCommand는 아직 남은 명령(안내용)이다.
        public static SettingsFlow DisconnectAndVerify(SettingsFlow flow, Func<string> settingsPath, string backupsDir)
        {
            if (flow.Plan.Changes)
            {
                Exception error = Apply(flow, backupsDir, false);
                if (error != null) return new SettingsFlow { Problem = ProblemForApply(error), SettingsPath = flow.SettingsPath };
            }
            SettingsFlow after = VerifyRemoved(settingsPath);
            after.Problem = ProblemForVerify(after.Problem);
            return after;
        }

        // 더 갈 수 없으면 false. UTF-8이 아니면 InvalidJson으로 두고 true(연결은 Git Bash 확인 뒤에 알린다).
        private static bool Read(SettingsFlow flow, Func<string> settingsPath)
        {
            try
            {
                flow.SettingsPath = settingsPath();
            }
            catch (Exception)
            {
                flow.Problem = FlowProblem.BadConfigDir;   // 잘못된 CLAUDE_CONFIG_DIR(C2 검토)
                return false;
            }
            try
            {
                flow.Text = ClaudeSettings.ReadOrNull(flow.SettingsPath);
            }
            catch (InvalidDataException)
            {
                flow.Problem = FlowProblem.InvalidJson;    // UTF-8이 아님(C7 검토)
            }
            catch (IOException)
            {
                flow.Problem = FlowProblem.Unreadable;     // 잠김(확인 2)
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                flow.Problem = FlowProblem.Unreadable;     // 권한(확인 2)
                return false;
            }
            catch (Exception)
            {
                flow.Problem = FlowProblem.BadConfigDir;   // 경로에 쓸 수 없는 글자 등
                return false;
            }
            return true;
        }

        public static FlowProblem ProblemFor(SettingsOutcome outcome)
        {
            switch (outcome)
            {
                case SettingsOutcome.Connected:
                case SettingsOutcome.PathUpdated:
                case SettingsOutcome.Disconnected:
                    return FlowProblem.None;
                case SettingsOutcome.AlreadyConnected: return FlowProblem.AlreadyConnected;
                case SettingsOutcome.AlreadyDisconnected: return FlowProblem.AlreadyDisconnected;
                case SettingsOutcome.RejectedCompound: return FlowProblem.Compound;
                case SettingsOutcome.RejectedUnsupported: return FlowProblem.Unsupported;
                case SettingsOutcome.RejectedExePath: return FlowProblem.ExePath;
                case SettingsOutcome.RejectedExeName: return FlowProblem.ExeName;
                default: return FlowProblem.InvalidJson;
            }
        }

        // 저장 실패: 그 사이 바뀜, UTF-8 아님, 그 밖(잠김·권한·심볼릭 링크, C2 검토)은 저장 실패. 파일은 바뀌지 않았다.
        public static FlowProblem ProblemForApply(Exception error)
        {
            if (error is SettingsChangedException) return FlowProblem.Changed;
            if (error is InvalidDataException) return FlowProblem.InvalidJson;
            return FlowProblem.SaveFailed;
        }

        public static bool IsWarning(FlowProblem problem)
        {
            return problem != FlowProblem.AlreadyConnected && problem != FlowProblem.AlreadyDisconnected;
        }

        // 백업(2장 4) 뒤 저장한다. 실패하면 예외를 돌려준다(종류만 기록, 2장 3).
        public static Exception Apply(SettingsFlow flow, string backupsDir, bool connect)
        {
            try
            {
                // settings.json.original은 새로 연결할 때만 만든다(5.1 4): 경로 갱신(이미 연결된 상태)이 원본으로 남지 않게(전체 검토 B5)
                bool newConnection = connect && flow.Plan.Outcome == SettingsOutcome.Connected;
                ClaudeSettings.Apply(flow.SettingsPath, flow.Text, flow.Plan.NewText, backupsDir, newConnection, DateTime.Now);
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write(connect ? "Connect.Apply" : "Disconnect.Apply", ex);
                return ex;
            }
        }
    }

    // 11.3 메뉴로 제거할 때의 본문(순수 로직).
    public static class UninstallText
    {
        // 11.3 1 확인 창. flow는 PrepareUninstall이 문제 없이 끝난 것이다.
        public static string Confirm(Strings t, SettingsFlow flow, string exePath, string dataDir)
        {
            var text = new StringBuilder();
            if (flow.Plan.Changes)
            {
                text.Append(t.UninstallDisconnect).Append(":\n").Append(flow.SettingsPath);
                string connected = StatusLineCommand.Parse(flow.Plan.OldCommand).ExePath.Replace('/', '\\');
                if (!string.Equals(connected, exePath, StringComparison.OrdinalIgnoreCase))
                    text.Append("\n\n").Append(t.UninstallOtherExe).Append(":\n").Append(connected);
            }
            else
            {
                text.Append(t.UninstallNotConnected).Append(":\n").Append(flow.SettingsPath);   // 다른 설정 폴더를 보고 있으면 알아챌 수 있게
            }
            text.Append("\n\n").Append(t.UninstallAutoStart);
            text.Append("\n\n").Append(t.UninstallData).Append(":\n").Append(dataDir);
            text.Append("\n\n").Append(t.UninstallExeStays);
            return text.ToString();
        }

        // 11.3 4 남은 항목과 경로. 남은 것이 없으면 null.
        public static string Left(Strings t, UninstallResult result, string dataDir, string exePath)
        {
            var parts = new List<string>();
            if (result.AutoStartLeft) parts.Add(t.LeftAutoStart);
            if (result.FolderLeft)
            {
                bool exeInside = exePath.StartsWith(dataDir + "\\", StringComparison.OrdinalIgnoreCase);
                parts.Add(t.LeftFolder + ":\n" + dataDir + (exeInside ? "\n" + t.LeftExeInside : ""));
            }
            if (result.BridgesLeft) parts.Add(t.LeftBridges + ":\n" + dataDir);
            return parts.Count == 0 ? null : string.Join("\n\n", parts);
        }
    }

    // 대화상자(TaskDialogIndirect). 단추 글자를 UI 언어로 쓰려고 공용 단추 대신 직접 만든 단추를 쓴다.
    // 주인 창을 마우스가 있는 모니터 가운데로 옮겨 그 모니터에 띄운다.
    internal static class TaskDialogs
    {
        private const int FirstButton = 100;

        // 떠 있는 대화상자(한 번에 하나, UI 스레드에서만 쓴다). 작업표시줄 단추가 없어 다른 창 뒤로 가면 찾기 어려우므로
        // 떠 있는 동안 온 우클릭·두 번째 실행은 이 창을 앞으로 가져온다(6.5, T7 검토).
        private static IntPtr current;
        private static readonly Native.TaskDialogCallback Callback = OnNotify;   // 정적 필드에 둬 GC가 거두지 않게 한다

        public static void BringToFront()
        {
            if (current != IntPtr.Zero) Native.SetForegroundWindow(current);
        }

        private static int OnNotify(IntPtr hwnd, uint notification, IntPtr wParam, IntPtr lParam, IntPtr refData)
        {
            if (notification == Native.TDN_CREATED) current = hwnd;
            return 0;   // S_OK: 단추·닫기는 기본 동작 그대로
        }

        // cancelIsDefault: Enter가 취소다(되돌릴 수 없는 제거, 11.3 1).
        public static bool Confirm(OwnerWindow owner, Strings t, string instruction, string content, string okText, bool cancelIsDefault = false)
        {
            bool unused;
            return Show(owner, t.AppTitle, instruction, content, Native.TD_INFORMATION_ICON, new[] { okText, t.ButtonCancel }, null, false, out unused, cancelIsDefault ? FirstButton + 1 : FirstButton) == FirstButton;
        }

        public static void Message(OwnerWindow owner, Strings t, string instruction, string content, bool warning)
        {
            bool unused;
            Show(owner, t.AppTitle, instruction, content, warning ? Native.TD_WARNING_ICON : Native.TD_INFORMATION_ICON, new[] { t.ButtonOk }, null, false, out unused);
        }

        // 6.6: [연결] [나중에] + "Windows 시작 시 자동 실행"(처음부터 체크). 닫기(Esc·X)는 나중에로 본다(확인 16).
        // true: 연결, false: 나중에(체크 상태 적용), null: 창을 띄우지 못함(아무것도 바꾸지 않는다).
        public static bool? FirstRun(OwnerWindow owner, Strings t, out bool autoStart)
        {
            int pressed = Show(owner, t.AppTitle, t.FirstRunInstruction, t.FirstRunContent, Native.TD_INFORMATION_ICON,
                new[] { t.ButtonConnect, t.ButtonLater }, t.MenuAutoStart, true, out autoStart);
            if (pressed == 0) return null;
            return pressed == FirstButton;
        }

        // 누른 단추 번호(FirstButton부터). 취소·닫기는 IDCANCEL(2), 띄우지 못하면 0.
        private static int Show(OwnerWindow owner, string title, string instruction, string content, IntPtr icon, string[] buttons, string verification, bool verificationChecked, out bool verified, int defaultButton = FirstButton)
        {
            CenterOnCursorMonitor(owner);
            Native.SetForegroundWindow(owner.Handle);
            int size = Marshal.SizeOf(typeof(Native.TASKDIALOG_BUTTON));
            IntPtr array = Marshal.AllocHGlobal(size * buttons.Length);
            int written = 0;
            try
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    var button = new Native.TASKDIALOG_BUTTON();
                    button.nButtonID = FirstButton + i;
                    button.pszButtonText = buttons[i];
                    Marshal.StructureToPtr(button, IntPtr.Add(array, i * size), false);
                    written++;
                }
                var config = new Native.TASKDIALOGCONFIG();
                config.cbSize = (uint)Marshal.SizeOf(typeof(Native.TASKDIALOGCONFIG));
                config.hwndParent = owner.Handle;
                config.dwFlags = Native.TDF_ALLOW_DIALOG_CANCELLATION | Native.TDF_SIZE_TO_CONTENT | Native.TDF_POSITION_RELATIVE_TO_WINDOW
                    | (verificationChecked ? Native.TDF_VERIFICATION_FLAG_CHECKED : 0);
                config.pszWindowTitle = title;
                config.hMainIcon = icon;
                config.pszMainInstruction = instruction;
                config.pszContent = content;
                config.cButtons = (uint)buttons.Length;
                config.pButtons = array;
                config.nDefaultButton = defaultButton;
                config.pszVerificationText = verification;
                config.pfCallback = Callback;
                int pressed;
                int radio;
                bool isChecked;
                int hr = Native.TaskDialogIndirect(ref config, out pressed, out radio, out isChecked);
                if (hr != 0)
                {
                    ErrorLog.Note("Dialog", "TaskDialogIndirect failed 0x" + hr.ToString("X8", CultureInfo.InvariantCulture));
                    verified = false;
                    return 0;
                }
                verified = isChecked;
                return pressed;
            }
            finally
            {
                current = IntPtr.Zero;
                for (int i = 0; i < written; i++) Marshal.DestroyStructure(IntPtr.Add(array, i * size), typeof(Native.TASKDIALOG_BUTTON));
                Marshal.FreeHGlobal(array);
            }
        }

        private static void CenterOnCursorMonitor(OwnerWindow owner)
        {
            Native.POINT cursor;
            if (!Native.GetCursorPos(out cursor)) return;
            PxRect work = Native.WorkAreaAt(cursor);
            if (work.IsEmpty) return;
            Native.SetWindowPos(owner.Handle, IntPtr.Zero, (work.Left + work.Right) / 2, (work.Top + work.Bottom) / 2, 0, 0,
                Native.SWP_NOACTIVATE | Native.SWP_NOZORDER | Native.SWP_NOSIZE);
        }
    }

    // 6.5 메뉴 동작과 6.6 첫 실행(T7). GuiApp(T6)의 partial 메서드를 구현한다. 대화상자는 한 번에 하나만 띄운다.
    internal sealed partial class GuiApp
    {
        private bool menuBusy;
        private MenuWindow menuWindow;   // 6.5 직접 그린 메뉴(D5). 처음 열 때 만든다
        private readonly FirstRunGate firstRun = new FirstRunGate();

        // 메뉴·대화상자가 떠 있다. 떠 있는 동안 툴팁을 띄우지 않고(6.4, D4 결정), 패널은 닫는다(6.7: 한 번에 하나만).
        private bool MenuBusy
        {
            get { return menuBusy; }
            set
            {
                menuBusy = value;
                if (value) ClosePanel();
                UpdateTooltipBlock();
            }
        }

        partial void ShowAppMenu()
        {
            switch (firstRun.MenuRequest(menuBusy))
            {
                case MenuRequestAction.BringToFront: TaskDialogs.BringToFront(); break;   // 6.5
                case MenuRequestAction.FirstRun: FirstRunAsync(); break;   // 첫 실행 안내가 아직 뜨기 전이면 메뉴 대신 안내(6.6, E1)
                default: ShowMenuAsync(); break;
            }
        }

        partial void CloseAppMenu()
        {
            if (menuWindow != null) menuWindow.Close();
        }

        partial void DisposeAppMenu()
        {
            if (menuWindow != null) menuWindow.Dispose();
        }

        partial void OnStarted(bool configCreated)
        {
            if (!FirstRun.ShouldAsk(configCreated, connection)) return;
            firstRun.Arm();
            Post(FirstRunWhenStarted);   // 메시지 루프가 돈 뒤에 띄운다
        }

        // 시작 뒤 예약한 첫 실행 안내. 그새 온 두 번째 실행 알림이 이미 띄웠으면 아무것도 하지 않는다.
        private void FirstRunWhenStarted()
        {
            if (!disposed && firstRun.Scheduled(menuBusy)) FirstRunAsync();
        }

        private async void ShowMenuAsync()
        {
            MenuBusy = true;   // 메뉴가 열린 동안 온 두 번째 실행 알림이 메뉴를 또 띄우지 않게 먼저 세운다
            try
            {
                Strings t = Strings.For(lang);
                if (menuWindow == null) menuWindow = new MenuWindow(owner);
                var command = (MenuCommand)await menuWindow.ShowAsync(MenuRow.From(MenuModel.Build(connection, autoStart, t)), light);
                if (command == MenuCommand.None || disposed) return;
                await RunAsync(command);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu", ex);
            }
            finally
            {
                MenuBusy = false;
            }
        }

        private async Task RunAsync(MenuCommand command)
        {
            switch (command)
            {
                case MenuCommand.Connect:
                case MenuCommand.Reconnect:
                    await ConnectAsync();
                    break;
                case MenuCommand.Disconnect:
                    await DisconnectAsync();
                    break;
                case MenuCommand.AutoStart:
                    await SetAutoStartAsync(!autoStart);
                    break;
                case MenuCommand.OpenConfig:
                    await OpenAsync(OpenTarget.ConfigFile);
                    break;
                case MenuCommand.OpenDataFolder:
                    await OpenAsync(OpenTarget.DataFolder);
                    break;
                case MenuCommand.OpenProgramFolder:
                    await OpenAsync(OpenTarget.ProgramFolder);
                    break;
                case MenuCommand.ResetDisplay:
                    await ResetDisplayAsync();
                    break;
                case MenuCommand.About:
                    Strings t = Strings.For(lang);
                    TaskDialogs.Message(owner, t, t.AppTitle, t.AboutContent, false);
                    break;
                case MenuCommand.Uninstall:
                    await UninstallAsync();
                    break;
                case MenuCommand.Exit:
                    Exit();
                    break;
            }
        }

        // 5.1: 읽기 → Git Bash 확인 → 계획 → 확인 창(대상 경로와 바뀔 명령) → 백업·저장.
        // 성공하면 따로 알리지 않고 툴팁·메뉴 상태로 보인다(확인 4).
        private async Task ConnectAsync()
        {
            Strings t = Strings.For(lang);
            string exe = exePath;
            SettingsFlow flow = await Task.Run(() => SettingsFlow.PrepareConnect(AppPaths.ClaudeSettingsPath, exe, FindGitBash));
            if (disposed) return;
            if (flow.Problem != FlowProblem.None)
            {
                ShowProblem(flow.Problem, flow.SettingsPath, flow.Plan == null ? null : flow.Plan.OldCommand);
                await RefreshStateAsync(true);
                return;
            }
            bool pathOnly = flow.Plan.Outcome == SettingsOutcome.PathUpdated;
            var content = new StringBuilder();
            content.Append(t.LabelFile).Append(":\n").Append(flow.SettingsPath);
            if (flow.Plan.OldCommand != null) content.Append("\n\n").Append(t.LabelCurrentCommand).Append(":\n").Append(flow.Plan.OldCommand);
            content.Append("\n\n").Append(t.LabelNewCommand).Append(":\n").Append(flow.Plan.NewCommand);
            if (flow.Text != null) content.Append("\n\n").Append(t.BackupNote).Append(":\n").Append(AppPaths.BackupsDir);   // 5.1 4: 파일이 없으면(새로 만듦) 백업하지 않는다
            if (!TaskDialogs.Confirm(owner, t, pathOnly ? t.ReconnectInstruction : t.ConnectInstruction, content.ToString(), pathOnly ? t.ButtonReconnect : t.ButtonConnect)) return;
            await ApplyAsync(flow, true);
        }

        // 5.2: 확인 창에 대상 경로를 보이고, 백업한 뒤 접두사만 떼거나 statusLine을 지운다.
        private async Task DisconnectAsync()
        {
            Strings t = Strings.For(lang);
            SettingsFlow flow = await Task.Run(() => SettingsFlow.PrepareDisconnect(AppPaths.ClaudeSettingsPath));
            if (disposed) return;
            if (flow.Problem != FlowProblem.None)
            {
                ShowProblem(flow.Problem, flow.SettingsPath, null);
                await RefreshStateAsync(true);
                return;
            }
            var content = new StringBuilder();
            content.Append(t.LabelFile).Append(":\n").Append(flow.SettingsPath).Append("\n\n");
            if (flow.Plan.NewCommand == null) content.Append(t.RemoveStatusLine);
            else content.Append(t.LabelRestoredCommand).Append(":\n").Append(flow.Plan.NewCommand);
            content.Append("\n\n").Append(t.BackupNote).Append(":\n").Append(AppPaths.BackupsDir);
            if (!TaskDialogs.Confirm(owner, t, t.DisconnectInstruction, content.ToString(), t.ButtonDisconnect)) return;
            await ApplyAsync(flow, false);
        }

        // 11.3 메뉴로 제거: 확인 창 → 연결 해제 → settings.json 확인 → 자동 실행 해제·데이터 폴더 삭제 → exe 위치를 보여 주고 종료.
        // 확인하기 전에 멈추면 아무 파일도 지우지 않고 앱은 계속 실행한다. 끝까지 await해 menuBusy가 그동안 메뉴(다시 연결 등)를 막는다.
        private async Task UninstallAsync()
        {
            Strings t = Strings.For(lang);
            string exe = exePath;
            string dataDir = AppPaths.DataDir;
            SettingsFlow flow = await Task.Run(() => SettingsFlow.PrepareUninstall(AppPaths.ClaudeSettingsPath));
            if (disposed) return;
            if (flow.Problem != FlowProblem.None)
            {
                ShowProblem(flow.Problem, flow.SettingsPath, flow.Plan == null ? null : flow.Plan.OldCommand);
                await RefreshStateAsync(true);
                return;
            }
            if (!TaskDialogs.Confirm(owner, t, t.UninstallInstruction, UninstallText.Confirm(t, flow, exe, dataDir), t.ButtonUninstall, true)) return;
            string backups = AppPaths.BackupsDir;
            SettingsFlow after = await Task.Run(() => SettingsFlow.DisconnectAndVerify(flow, AppPaths.ClaudeSettingsPath, backups));
            if (disposed) return;
            if (after.Problem != FlowProblem.None)
            {
                ShowProblem(after.Problem, flow.SettingsPath, after.Plan == null ? null : after.Plan.OldCommand);
                await RefreshStateAsync(true);
                return;
            }

            // 여기부터는 되돌릴 수 없다. 무엇이 실패해도 앱을 끝낸다: 타이머와 감시를 멈춘 채 남지 않게.
            try
            {
                StopWatching();
                UninstallResult result = await Task.Run(() => Uninstaller.Clean(dataDir, () => TrySetAutoStart(false, exe), Uninstaller.OtherInstances, Thread.Sleep));
                if (disposed) return;
                string remaining = UninstallText.Left(t, result, dataDir, exe);
                if (remaining != null) TaskDialogs.Message(owner, t, t.LeftInstruction, remaining, true);
                Exception openError = await Task.Run(() => OpenProgramFolder());
                if (!disposed && openError != null) TaskDialogs.Message(owner, t, t.OpenFailedInstruction, t.OpenFailedContent + "\n\n" + exe, true);
            }
            finally
            {
                if (!disposed) Exit();
            }
        }

        private static string FindGitBash(string settingsText)
        {
            return GitBash.Find(GitBash.PathFromSettings(settingsText), Environment.GetEnvironmentVariable, GitBash.RegistryInstallPath, File.Exists);
        }

        private async Task ApplyAsync(SettingsFlow flow, bool connect)
        {
            string backups = AppPaths.BackupsDir;
            Exception error = await Task.Run(() => SettingsFlow.Apply(flow, backups, connect));
            if (disposed) return;
            if (error != null) ShowProblem(SettingsFlow.ProblemForApply(error), flow.SettingsPath, null);
            await RefreshStateAsync(true);
        }

        private void ShowProblem(FlowProblem problem, string settingsPath, string command)
        {
            Strings t = Strings.For(lang);
            string instruction;
            string content;
            t.Problem(problem, out instruction, out content);
            var text = new StringBuilder(content);
            if (command != null && (problem == FlowProblem.Compound || problem == FlowProblem.Unsupported || problem == FlowProblem.StillConnected))
                text.Append("\n\n").Append(t.LabelCurrentCommand).Append(":\n").Append(command);
            if (settingsPath != null) text.Append("\n\n").Append(t.LabelFile).Append(":\n").Append(settingsPath);
            TaskDialogs.Message(owner, t, instruction, text.ToString(), SettingsFlow.IsWarning(problem));
        }

        // 10장·6.5: 켜면 지금 exe 경로로 등록하고 작업 관리자의 '사용 안 함'도 되돌린다. 실패하면 알린다(C9 검토).
        private async Task SetAutoStartAsync(bool enable)
        {
            string exe = exePath;
            Exception error = await Task.Run(() => TrySetAutoStart(enable, exe));
            if (disposed) return;
            if (error != null)
            {
                Strings t = Strings.For(lang);
                TaskDialogs.Message(owner, t, t.AutoStartFailedInstruction, t.AutoStartFailedContent, true);
            }
            await RefreshStateAsync(true);
        }

        private static Exception TrySetAutoStart(bool enable, string exe)
        {
            try
            {
                if (enable) AutoStart.Enable(Registry.CurrentUser, exe);
                else AutoStart.Disable(Registry.CurrentUser);
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.AutoStart", ex);
                return ex;
            }
        }

        private enum OpenTarget { ConfigFile, DataFolder, ProgramFolder }

        // 6.5 설정 파일 열기(기본 편집기, 연결 프로그램이 없으면 메모장)·데이터 폴더 열기·프로그램 폴더 열기.
        private async Task OpenAsync(OpenTarget target)
        {
            Exception error = await Task.Run(() => target == OpenTarget.ConfigFile ? OpenConfigFile()
                : target == OpenTarget.DataFolder ? OpenDataFolder() : OpenProgramFolder());
            if (disposed || error == null) return;
            Strings t = Strings.For(lang);
            string path = target == OpenTarget.ConfigFile ? AppPaths.ConfigPath : target == OpenTarget.DataFolder ? AppPaths.DataDir : AppPaths.ExePath;
            TaskDialogs.Message(owner, t, t.OpenFailedInstruction, t.OpenFailedContent + "\n\n" + path, true);
        }

        private static Exception OpenConfigFile()
        {
            try
            {
                string path = AppPaths.ConfigPath;
                if (!File.Exists(path)) AppConfig.LoadOrCreate(path);   // 없으면 기본값으로 만든다(9장)
                try
                {
                    var start = new ProcessStartInfo(path);
                    start.UseShellExecute = true;
                    using (Process.Start(start)) { }
                }
                catch (Win32Exception)
                {
                    using (Process.Start("notepad.exe", "\"" + path + "\"")) { }   // 연결 프로그램이 없으면 메모장(6.5)
                }
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.OpenConfig", ex);
                return ex;
            }
        }

        private static Exception OpenDataFolder()
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                using (Process.Start("explorer.exe", "\"" + AppPaths.DataDir + "\"")) { }
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.OpenDataFolder", ex);
                return ex;
            }
        }

        // 6.5 프로그램 폴더 열기: 실행 중인 exe가 있는 폴더를 탐색기로 열고 그 파일을 선택한다(업데이트 때 덮어쓰기 쉽게, 2026-12-22).
        private static Exception OpenProgramFolder()
        {
            try
            {
                // 실행 중에 exe를 옮기거나 이름을 바꾸면 처음 경로가 없다. 탐색기는 없는 경로에도 오류 없이 다른 폴더를 열므로 먼저 확인한다(6.5 실패 안내).
                if (!File.Exists(AppPaths.ExePath)) throw new FileNotFoundException("exe not found", AppPaths.ExePath);
                using (Process.Start("explorer.exe", ExplorerSelectArguments(AppPaths.ExePath))) { }
                return null;
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.OpenProgramFolder", ex);
                return ex;
            }
        }

        // 탐색기에서 파일을 선택해 여는 인자. 경로에 공백·쉼표가 있어도 되게 따옴표로 감싼다.
        internal static string ExplorerSelectArguments(string path)
        {
            return "/select,\"" + path + "\"";
        }

        // 6.5 표시 초기화(계정 전환 뒤, 4.2): usage.json을 지우고 바로 "값 없음"으로 그린다. 확인 창 없이 실행한다(확인 3).
        private async Task ResetDisplayAsync()
        {
            Exception error = await Task.Run(() => TryDeleteUsage());
            if (disposed) return;
            if (error != null)
            {
                Strings t = Strings.For(lang);
                TaskDialogs.Message(owner, t, t.ResetFailedInstruction, t.ResetFailedContent, true);
                return;
            }
            usageSignature = null;
            snapshot = null;
            Render();
        }

        private static Exception TryDeleteUsage()
        {
            try
            {
                File.Delete(AppPaths.UsagePath);
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;   // 데이터 폴더가 없으면 usage.json도 없다: 이미 초기화된 것과 같다
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Menu.Reset", ex);
                return ex;
            }
        }

        // 6.6 첫 실행 안내. 자동 실행 체크는 어느 단추를 눌러도 적용한다(10장).
        private async void FirstRunAsync()
        {
            if (menuBusy || disposed) return;
            MenuBusy = true;
            try
            {
                Strings t = Strings.For(lang);
                bool startWithWindows;
                bool? connect = TaskDialogs.FirstRun(owner, t, out startWithWindows);
                if (!connect.HasValue) return;   // 띄우지 못했으면 자동 실행을 바꾸지 않는다
                await SetAutoStartAsync(startWithWindows);
                if (connect.Value && !disposed) await ConnectAsync();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("FirstRun", ex);
            }
            finally
            {
                MenuBusy = false;
            }
        }
    }
}
