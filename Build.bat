@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF

if not exist "%CSC%" (
    echo Cannot find .NET Framework 4 C# compiler: %CSC%
    exit /b 1
)

echo Compiling DeskMetrics.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:x64 /checked+ /win32manifest:"%~dp0DeskMetrics.manifest" /win32icon:"%~dp0assets\DeskMetrics.ico" /out:"%~dp0DeskMetrics.exe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:System.Xaml.dll /reference:"%WPF%\PresentationFramework.dll" /reference:"%WPF%\PresentationCore.dll" /reference:"%WPF%\WindowsBase.dll" "%~dp0Models.cs" "%~dp0ConfigManager.cs" "%~dp0Win32Interop.cs" "%~dp0SystemMonitorService.cs" "%~dp0SparklineCanvas.cs" "%~dp0SettingsDialog.cs" "%~dp0WidgetWindow.cs" "%~dp0App.cs"

if errorlevel 1 (
    echo Build failed!
    exit /b 1
)

echo Build succeeded: %~dp0DeskMetrics.exe
