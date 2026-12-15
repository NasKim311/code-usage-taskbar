using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

namespace UsageBarSpikes
{
    internal static class TeeSpike
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                byte[] input;
                using (Stream stdin = Console.OpenStandardInput())
                using (var buffer = new MemoryStream())
                {
                    stdin.CopyTo(buffer);
                    input = buffer.ToArray();
                }
                using (Stream stdout = Console.OpenStandardOutput())
                {
                    stdout.Write(input, 0, input.Length);
                    stdout.Flush();
                }
                if (Array.IndexOf(args, "--parse") >= 0)
                {
                    object parsed = new JavaScriptSerializer().DeserializeObject(new UTF8Encoding(false).GetString(input));
                    string dir = Path.Combine(Path.GetTempPath(), "usagebar-spike");
                    Directory.CreateDirectory(dir);
                    string dest = Path.Combine(dir, "usage.json");
                    string tmp = dest + "." + Process.GetCurrentProcess().Id + ".tmp";
                    File.WriteAllText(tmp, parsed == null ? "{}" : "{\"ok\":true}");
                    if (File.Exists(dest)) File.Replace(tmp, dest, null);
                    else File.Move(tmp, dest);
                }
            }
            catch (Exception)
            {
                // 4.3: 어떤 오류도 밖으로 내보내지 않는다.
            }
            // V3 추가 측정: 정상 종료 절차(DLL 정리)를 건너뛰고 스스로 끝낸다.
            if (Array.IndexOf(args, "--terminate") >= 0) TerminateProcess(GetCurrentProcess(), 0);
            return 0;
        }
    }
}
