using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace UsageBarSpikes
{
    // T7: TaskDialogIndirect 선언을 확인한다. 구조체 크기(x64 160바이트)를 보고, 대화상자를 띄운 뒤 콜백이
    // 확인란을 끄고 두 번째 단추를 스스로 눌러 닫는다(화면에 잠깐 보인다). 기대: button=101 verification=False hr=0x00000000
    internal static class DialogCheck
    {
        private static UsageBar.Native.TaskDialogCallback callback;

        [STAThread]
        private static int Main()
        {
            int size = Marshal.SizeOf(typeof(UsageBar.Native.TASKDIALOGCONFIG));
            Console.WriteLine("TASKDIALOGCONFIG size " + size + " (x64 expected 160)");
            Console.WriteLine("TASKDIALOG_BUTTON size " + Marshal.SizeOf(typeof(UsageBar.Native.TASKDIALOG_BUTTON)) + " (x64 expected 12)");
            int buttonSize = Marshal.SizeOf(typeof(UsageBar.Native.TASKDIALOG_BUTTON));
            IntPtr buttons = Marshal.AllocHGlobal(buttonSize * 2);
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    var button = new UsageBar.Native.TASKDIALOG_BUTTON();
                    button.nButtonID = 100 + i;
                    button.pszButtonText = i == 0 ? "첫째" : "둘째";
                    Marshal.StructureToPtr(button, IntPtr.Add(buttons, i * buttonSize), false);
                }
                callback = delegate(IntPtr hwnd, uint notification, IntPtr wParam, IntPtr lParam, IntPtr refData)
                {
                    if (notification == UsageBar.Native.TDN_CREATED)
                    {
                        UsageBar.Native.PostMessage(hwnd, UsageBar.Native.TDM_CLICK_VERIFICATION, IntPtr.Zero, IntPtr.Zero);
                        UsageBar.Native.PostMessage(hwnd, UsageBar.Native.TDM_CLICK_BUTTON, new IntPtr(101), IntPtr.Zero);
                    }
                    return 0;
                };
                var config = new UsageBar.Native.TASKDIALOGCONFIG();
                config.cbSize = (uint)size;
                config.dwFlags = UsageBar.Native.TDF_ALLOW_DIALOG_CANCELLATION | UsageBar.Native.TDF_VERIFICATION_FLAG_CHECKED;
                config.pszWindowTitle = "UsageBar DialogCheck";
                config.hMainIcon = UsageBar.Native.TD_INFORMATION_ICON;
                config.pszMainInstruction = "자동으로 닫히는 확인용 대화상자";
                config.pszContent = "콜백이 확인란을 끄고 둘째 단추를 누릅니다.";
                config.cButtons = 2;
                config.pButtons = buttons;
                config.nDefaultButton = 100;
                config.pszVerificationText = "확인란(처음부터 체크)";
                config.pfCallback = callback;
                int pressed;
                int radio;
                bool verified;
                int hr = UsageBar.Native.TaskDialogIndirect(ref config, out pressed, out radio, out verified);
                Console.WriteLine("button=" + pressed + " verification=" + verified + " hr=0x" + hr.ToString("X8", CultureInfo.InvariantCulture));
                return hr == 0 && pressed == 101 && !verified ? 0 : 1;
            }
            finally
            {
                for (int i = 0; i < 2; i++) Marshal.DestroyStructure(IntPtr.Add(buttons, i * buttonSize), typeof(UsageBar.Native.TASKDIALOG_BUTTON));
                Marshal.FreeHGlobal(buttons);
            }
        }
    }
}
