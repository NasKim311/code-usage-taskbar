using System;
using System.IO;
using System.Reflection;

namespace UsageBarSpikes
{
    // T6(C5 검토): 브리지 실행(Main → --statusline)이 WinForms·Drawing·UIA 어셈블리를 불러오지 않는지 본다.
    // dist\UsageBar.exe를 불러와 Program.Main을 부르고, 어셈블리를 불러올 때마다 이름을 표준 오류로 쓴다
    // (브리지는 끝에 스스로 종료하므로 그 전까지의 목록이 남는다). 입력은 rate_limits가 없는 JSON을 준다:
    // usage.json이 이미 있으면 건드리지 않는다(4.2). 실행: bin\LoadCheck.exe ..\dist\UsageBar.exe < no-limits-input.json
    internal static class LoadCheck
    {
        private static int Main(string[] args)
        {
            string exe = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine("..", "dist", "UsageBar.exe"));
            AppDomain.CurrentDomain.AssemblyLoad += delegate(object sender, AssemblyLoadEventArgs e)
            {
                Console.Error.WriteLine("load " + e.LoadedAssembly.GetName().Name);
            };
            Assembly assembly = Assembly.LoadFrom(exe);
            MethodInfo main = assembly.GetType("UsageBar.Program").GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static);
            Console.Error.WriteLine("begin");
            main.Invoke(null, new object[] { new[] { "--statusline" } });
            Console.Error.WriteLine("end (TerminateProcess was not reached)");
            return 0;
        }
    }
}
