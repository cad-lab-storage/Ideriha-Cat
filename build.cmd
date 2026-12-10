@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Cannot find the .NET Framework C# compiler.
    goto fail
)
if not exist bin mkdir bin
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:bin\IderihaCat.exe ^
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
    /resource:assets\idle.gif,idle ^
    /resource:assets\review.gif,review ^
    /resource:assets\chasing.gif,chasing ^
    /resource:assets\waiting.gif,waiting ^
    /resource:assets\running-left.gif,running-left ^
    /resource:assets\running-right.gif,running-right ^
    /resource:assets\waving.gif,waving ^
    /resource:assets\failed.gif,failed ^
    src\IderihaCat.cs
if errorlevel 1 goto fail
echo Built bin\IderihaCat.exe
if /i "%~1"=="test" (
    "%CSC%" /nologo /target:exe /out:bin\Interactions.exe tests\Interactions.cs
    if errorlevel 1 goto fail
    bin\Interactions.exe
    if errorlevel 1 goto fail
)
popd
exit /b 0

:fail
popd
exit /b 1
