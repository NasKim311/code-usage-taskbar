using System;
using System.IO;
using System.Runtime.InteropServices;

namespace UsageBar
{
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [STAThread]
        private static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : null;
            if (mode == "--tee" || mode == "--statusline") return BridgeMain(mode);
            return 0;   // 작업표시줄 표시는 T6에서 채운다.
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
                    if (mode == "--tee") StatusLineBridge.RunTee(stdin, stdout, AppPaths.UsagePath, now);
                    else StatusLineBridge.RunStatusLine(stdin, stdout, AppPaths.UsagePath, now);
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
