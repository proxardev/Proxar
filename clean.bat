@echo off
chcp 65001 >nul 2>&1
setlocal enabledelayedexpansion

set ROOT=%~dp0

echo ========================================
echo   Clean Build Artifacts
echo   Root: %ROOT%
echo ========================================
echo.

set PKGS=Proxar.Abstractions Proxar.Core Proxar.Analyzers.Tools Proxar.HashedWheelTimer

REM ---- Step 1: clean bin/obj/out/.vs ----
echo [1/5] Cleaning bin, obj, out, .vs...
for /r "%ROOT%" /d %%d in (bin obj out artifacts .vs) do (
    if exist "%%d" (
        echo   Deleting: %%d
        rmdir /s /q "%%d" 2>nul
    )
)

REM ---- Step 2: clean .nupkg files in NuGet http/cache dirs ----
echo.
echo [2/5] Cleaning .nupkg files in NuGet cache dirs...
for %%c in (
    "%LOCALAPPDATA%\NuGet\Cache"
    "%LOCALAPPDATA%\NuGet\v3-cache"
    "%USERPROFILE%\.nuget\http-cache"
    "%LOCALAPPDATA%\NuGet\plugins-cache"
) do (
    if exist "%%~c" (
        echo   Cache dir: %%~c
        for %%p in (!PKGS!) do (
            for %%f in ("%%~c\%%p.*.nupkg") do (
                if exist "%%f" (
                    echo     Deleting: %%~nxf
                    del /f /q "%%f" 2>nul
                )
            )
        )
    )
)

REM ---- Step 3: clean extracted package folders in global packages ----
echo.
echo [3/5] Cleaning extracted package folders in global packages...
set GLOBALPKG=%USERPROFILE%\.nuget\packages
if defined NUGET_PACKAGES set GLOBALPKG=%NUGET_PACKAGES%

if exist "%GLOBALPKG%" (
    echo   Global packages: %GLOBALPKG%
    for %%p in (!PKGS!) do (
        if exist "%GLOBALPKG%\%%p" (
            echo     Deleting: %GLOBALPKG%\%%p
            rmdir /s /q "%GLOBALPKG%\%%p" 2>nul
        )
    )
)

REM ---- Step 4: clean LocalPackages ----
echo.
echo [4/5] Cleaning LocalPackages...
set LOCALPKG=%ROOT%LocalPackages
if exist "%LOCALPKG%" (
    echo   Deleting all contents in: %LOCALPKG%
    rmdir /s /q "%LOCALPKG%"
    mkdir "%LOCALPKG%"
) else (
    echo   Not found: %LOCALPKG%
)

REM ---- Step 5: clean packages in Unity project ----
echo.
echo [5/5] Cleaning packages in Unity project...

set UNITY_ROOT=
for %%d in ("%ROOT%.." "%ROOT%..\.." "%ROOT%..\..\..") do (
    if exist "%%~fd\Assets" set UNITY_ROOT=%%~fd
)

if not defined UNITY_ROOT (
    echo   Unity project not found near %ROOT%
    goto :done
)

echo   Unity project: !UNITY_ROOT!

for %%p in (!PKGS!) do (
    for /d %%v in ("!UNITY_ROOT!\Assets\Packages\%%p.*") do (
        if exist "%%v" (
            echo   Deleting: %%v
            rmdir /s /q "%%v" 2>nul
        )
    )
    if exist "!UNITY_ROOT!\Assets\Packages\%%p" (
        echo   Deleting: !UNITY_ROOT!\Assets\Packages\%%p
        rmdir /s /q "!UNITY_ROOT!\Assets\Packages\%%p" 2>nul
    )
)

if exist "!UNITY_ROOT!\Library\PackageCache" (
    for /d %%v in ("!UNITY_ROOT!\Library\PackageCache\com.self.generatedcode*") do (
        echo   Deleting: %%v
        rmdir /s /q "%%v" 2>nul
    )
)

:done
echo.
echo ========================================
echo   Done
echo ========================================
pause