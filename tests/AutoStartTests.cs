using System;
using Microsoft.Win32;

namespace UsageBar.Tests
{
    public static class AutoStartTests
    {
        private const string TestRoot = @"Software\UsageBarTests";
        private const string Exe = @"C:\사용자\홍 길동\UsageBar\UsageBar.exe";

        private static RegistryKey NewRoot()
        {
            return Registry.CurrentUser.CreateSubKey(TestRoot + @"\" + Guid.NewGuid().ToString("N"));
        }

        private static void Drop(RegistryKey root)
        {
            string name = root.Name.Substring(@"HKEY_CURRENT_USER\".Length);
            root.Dispose();
            Registry.CurrentUser.DeleteSubKeyTree(name, false);
            using (RegistryKey parent = Registry.CurrentUser.OpenSubKey(TestRoot))
            {
                if (parent != null && parent.SubKeyCount == 0 && parent.ValueCount == 0) Registry.CurrentUser.DeleteSubKey(TestRoot, false);
            }
        }

        [Test]
        public static void EnableWritesQuotedPathAndDisableRemovesIt()
        {
            RegistryKey root = NewRoot();
            try
            {
                Assert.False(AutoStart.IsEnabled(root, Exe), "initially off");
                AutoStart.Disable(root);   // 키가 없어도 예외 없음
                AutoStart.Enable(root, Exe);
                Assert.Null(root.OpenSubKey(AutoStart.ApprovedKeyPath), "enable does not create the StartupApproved key");
                AutoStart.Disable(root);
                AutoStart.Enable(root, Exe);
                using (RegistryKey run = root.OpenSubKey(AutoStart.RunKeyPath))
                {
                    Assert.Equal("\"" + Exe + "\"", (string)run.GetValue(AutoStart.ValueName), "quoted path (Korean and space)");
                }
                Assert.True(AutoStart.IsEnabled(root, Exe), "on");
                Assert.False(AutoStart.IsEnabled(root, @"D:\Moved\UsageBar.exe"), "another exe path is not auto-started");
                AutoStart.Enable(root, @"D:\Moved\UsageBar.exe");
                Assert.True(AutoStart.IsEnabled(root, @"D:\Moved\UsageBar.exe"), "enable overwrites with the current path");
                Assert.False(AutoStart.IsEnabled(root, Exe), "old path no longer registered");
                using (RegistryKey run = root.OpenSubKey(AutoStart.RunKeyPath, true))
                {
                    run.SetValue(AutoStart.ValueName, Exe);   // 따옴표 없이 등록된 값도 같은 경로로 본다
                }
                Assert.True(AutoStart.IsEnabled(root, Exe.ToUpperInvariant()), "unquoted, case-insensitive");
                AutoStart.Disable(root);
                Assert.False(AutoStart.IsEnabled(root, Exe), "off again");
            }
            finally
            {
                Drop(root);
            }
        }

        [Test]
        public static void TaskManagerDisabledStateIsReflectedAndCleared()   // (결정 4)
        {
            RegistryKey root = NewRoot();
            try
            {
                AutoStart.Enable(root, Exe);
                using (RegistryKey approved = root.CreateSubKey(AutoStart.ApprovedKeyPath))
                {
                    approved.SetValue(AutoStart.ValueName, new byte[] { 3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 }, RegistryValueKind.Binary);
                }
                Assert.False(AutoStart.IsEnabled(root, Exe), "disabled in Task Manager shows unchecked");
                AutoStart.Enable(root, Exe);
                Assert.True(AutoStart.IsEnabled(root, Exe), "enabling clears the disabled state");
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath))
                {
                    Assert.Equal((byte)2, ((byte[])approved.GetValue(AutoStart.ValueName))[0], "marked enabled");
                }
                byte[] enabledState = { 2, 0, 0, 0, 9, 9, 9, 9, 9, 9, 9, 9 };
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath, true))
                {
                    approved.SetValue(AutoStart.ValueName, enabledState, RegistryValueKind.Binary);
                }
                AutoStart.Enable(root, Exe);
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath))
                {
                    Assert.BytesEqual(enabledState, (byte[])approved.GetValue(AutoStart.ValueName), "already enabled value left as is");
                }
                AutoStart.Disable(root);
                using (RegistryKey approved = root.OpenSubKey(AutoStart.ApprovedKeyPath))
                {
                    Assert.Null(approved.GetValue(AutoStart.ValueName), "disable removes the StartupApproved value");
                }
            }
            finally
            {
                Drop(root);
            }
        }
    }
}
