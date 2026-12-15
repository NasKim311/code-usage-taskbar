@echo off
setlocal
cd /d "%~dp0"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
  echo [build] csc.exe not found: %CSC%
  exit /b 1
)
if not exist dist mkdir dist
rem Design spec 11.1 (icon is optional until spec section 16 item 5 is decided).
set "COMMON=/nologo /utf8output /codepage:65001 /optimize+ /lib:%FW%\WPF /r:System.Web.Extensions.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll"
set "ICON="
if exist assets\app.ico set "ICON=/win32icon:assets\app.ico"

"%CSC%" %COMMON% /target:winexe /win32manifest:app.manifest %ICON% /out:dist\UsageBar.exe src\*.cs
if errorlevel 1 exit /b 1

(for %%f in (src\*.cs) do if /i not "%%~nxf"=="Program.cs" echo "%%f") > dist\tests.rsp
(for %%f in (tests\*.cs) do echo "%%f") >> dist\tests.rsp
"%CSC%" %COMMON% /target:exe /win32manifest:app.manifest /out:dist\tests.exe @dist\tests.rsp
if errorlevel 1 exit /b 1
echo [build] ok
