@echo off
setlocal
cd /d "%~dp0"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
  echo [spikes] csc.exe not found: %CSC%
  exit /b 1
)
if not exist bin mkdir bin
set "COMMON=/nologo /utf8output /codepage:65001 /optimize+ /win32manifest:spike.manifest"
set "UIA=/lib:%FW%\WPF /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll"
rem Product sources without Program.cs, for stage 3 checks that call src code.
(for %%f in (..\src\*.cs) do if /i not "%%~nxf"=="Program.cs" echo "%%f") > bin\src.rsp
set "SRCREF=%UIA% /r:System.Web.Extensions.dll"
if exist ChildSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\ChildSpike.exe ChildSpike.cs SpikeNative.cs || exit /b 1 )
if exist ShotSpike.cs ( "%CSC%" %COMMON% /target:exe /out:bin\ShotSpike.exe ShotSpike.cs SpikeNative.cs || exit /b 1 )
if exist ScanSpike.cs ( "%CSC%" %COMMON% %UIA% /target:exe /out:bin\ScanSpike.exe ScanSpike.cs SpikeNative.cs || exit /b 1 )
if exist TeeSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\TeeSpike.exe TeeSpike.cs || exit /b 1 )
if exist CaptureSpike.cs ( "%CSC%" %COMMON% /target:winexe /out:bin\CaptureSpike.exe CaptureSpike.cs || exit /b 1 )
if exist RenderSheet.cs ( "%CSC%" %COMMON% %SRCREF% /target:exe /out:bin\RenderSheet.exe RenderSheet.cs @bin\src.rsp || exit /b 1 )
if exist ScannerCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:exe /out:bin\ScannerCheck.exe ScannerCheck.cs SpikeNative.cs @bin\src.rsp || exit /b 1 )
if exist BarCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:winexe /out:bin\BarCheck.exe BarCheck.cs SpikeNative.cs @bin\src.rsp || exit /b 1 )
if exist HostCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:winexe /out:bin\HostCheck.exe HostCheck.cs SpikeNative.cs @bin\src.rsp || exit /b 1 )
if exist LoadCheck.cs ( "%CSC%" %COMMON% /target:exe /out:bin\LoadCheck.exe LoadCheck.cs || exit /b 1 )
if exist DialogCheck.cs ( "%CSC%" %COMMON% %SRCREF% /target:exe /out:bin\DialogCheck.exe DialogCheck.cs @bin\src.rsp || exit /b 1 )
if exist ReadmePreview.cs ( "%CSC%" %COMMON% %SRCREF% /target:exe /out:bin\ReadmePreview.exe ReadmePreview.cs @bin\src.rsp || exit /b 1 )
if exist IconMaker.cs ( "%CSC%" %COMMON% /target:exe /out:bin\IconMaker.exe IconMaker.cs || exit /b 1 )
echo [spikes] ok
