using System;
using Microsoft.Win32;

namespace UsageBar
{
    // 설계서 10장, 6.5
    public static class AutoStart
    {
        public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        public const string ValueName = "UsageBar";

        // 작업 관리자에서 '사용 안 함'이면 StartupApproved 값의 첫 바이트가 홀수(보통 03)다.
        // 등록된 경로가 지금 exe와 다르면(exe를 옮김·다른 복사본) 이 exe는 자동 실행되지 않으므로 꺼진 것으로 본다(10장, C9 검토).
        public static bool IsEnabled(RegistryKey root, string exePath)
        {
            using (RegistryKey run = root.OpenSubKey(RunKeyPath))
            {
                string registered = run == null ? null : run.GetValue(ValueName) as string;
                if (registered == null) return false;
                if (!string.Equals(registered.Trim().Trim('"'), exePath, StringComparison.OrdinalIgnoreCase)) return false;
            }
            using (RegistryKey approved = root.OpenSubKey(ApprovedKeyPath))
            {
                byte[] state = approved == null ? null : approved.GetValue(ValueName) as byte[];
                return state == null || state.Length == 0 || (state[0] & 1) == 0;
            }
        }

        public static void Enable(RegistryKey root, string exePath)
        {
            using (RegistryKey run = root.CreateSubKey(RunKeyPath))
            {
                run.SetValue(ValueName, "\"" + exePath + "\"", RegistryValueKind.String);
            }
            // 결정 4: '사용 안 함'으로 꺼 둔 상태면 '사용'으로 되돌린다. 그러지 않으면 켜도 실제로 시작되지 않는다.
            using (RegistryKey approved = root.OpenSubKey(ApprovedKeyPath, true))
            {
                if (approved == null) return;
                byte[] state = approved.GetValue(ValueName) as byte[];
                if (state != null && state.Length > 0 && (state[0] & 1) == 1)
                    approved.SetValue(ValueName, new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
            }
        }

        public static void Disable(RegistryKey root)
        {
            using (RegistryKey run = root.OpenSubKey(RunKeyPath, true))
            {
                if (run != null) run.DeleteValue(ValueName, false);
            }
            using (RegistryKey approved = root.OpenSubKey(ApprovedKeyPath, true))
            {
                if (approved != null) approved.DeleteValue(ValueName, false);
            }
        }
    }
}
