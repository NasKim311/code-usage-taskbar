using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace UsageBar
{
    internal static class Program
    {
        // 6.5: 프로세스는 하나(세션마다). 두 번째 실행은 실행 중인 쪽에 메뉴를 열게 하고 끝난다.
        private const string MutexName = @"Local\UsageBar.SingleInstance.7d0c5e7a";

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [STAThread]
        private static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : null;
            if (mode == "--tee" || mode == "--statusline") return BridgeMain(mode);
            return GuiMain(args);
        }

        // 작업표시줄 표시(인자 없음). WinForms·Drawing·UIA는 이 메서드부터 불러온다.
        // Main에 인라인되면 Main을 JIT할 때 그 어셈블리를 불러와 브리지도 느려지므로 막는다(4.3, C5 검토).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int GuiMain(string[] args)
        {
            bool forceOverlay = Array.IndexOf(args, "--force-overlay") >= 0;   // 겹침 방식 수동 확인용(확인 7, T8)
            // 6.5: 이미 실행 중이면(권한이 달라 표식을 열 수 없는 경우 포함, 11단계) 실행 중인 쪽에 메뉴를 열라고 알리고 끝낸다.
            Mutex owned = SingleInstance.OwnOrNull((out bool created) => new Mutex(true, MutexName, out created));
            if (owned == null)
            {
                GuiApp.NotifyRunningInstance();
                return 0;
            }
            using (Mutex mutex = owned)
            {
                try
                {
                    // 3장, 9단계: 데이터 폴더를 모르면 안내하고 아무 파일도 만들지 않고 끝낸다. 처음 실행할 때만 본다
                    // (이미 실행 중이면 두 번째 실행은 위에서 메뉴를 열게 하고 끝난다, 6.5).
                    if (AppPaths.DataDirOrNull == null)
                    {
                        GuiApp.ShowNoDataFolder();
                        return 1;
                    }
                    InstallErrorHandlers();
                    return GuiApp.Run(forceOverlay);
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }

        // 3장 전역 예외 처리. 예외 종류와 위치만 기록한다(2장 3).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void InstallErrorHandlers()
        {
            System.Windows.Forms.Application.SetUnhandledExceptionMode(System.Windows.Forms.UnhandledExceptionMode.CatchException);
            System.Windows.Forms.Application.ThreadException += (sender, e) => ErrorLog.Write("Gui.Thread", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (sender, e) => ErrorLog.Write("Gui.Unhandled", e.ExceptionObject as Exception);
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                ErrorLog.Write("Gui.Task", e.Exception);
                e.SetObserved();
            };
        }

        // 설계서 4.3: 이 메서드와 브리지 코드에서는 WinForms·Drawing·UIA 형식을 쓰지 않는다.
        private static int BridgeMain(string mode)
        {
            try
            {
                using (Stream stdin = Console.OpenStandardInput())
                using (Stream stdout = Console.OpenStandardOutput())
                {
                    long now = UnixTime.Now();
                    string usagePath = AppPaths.UsagePathOrNull;   // 데이터 폴더를 모르면 null: 출력만 한다(3장, 9단계)
                    if (mode == "--tee") StatusLineBridge.RunTee(stdin, stdout, usagePath, now);
                    else StatusLineBridge.RunStatusLine(stdin, stdout, usagePath, now);
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Bridge.Main", ex);
            }
            // 4.3 종료: stdout을 닫고(using 끝) 저장·로그까지 끝난 뒤 정상 종료 절차를 건너뛰고 끝낸다.
            // 사내 PC에서 정상 종료 절차만 약 330ms였다(13장 9). 실패하면 아래 return으로 정상 종료한다.
            try { TerminateProcess(GetCurrentProcess(), 0); }
            catch (Exception) { }
            return 0;
        }
    }
}
