@echo off
setlocal
chcp 65001 >nul
echo =========================================
echo 开始执行打包流程...
echo =========================================
echo.

:: ---------------------------------------------------
:: 1. 打包 Proxar.Abstractions
:: ---------------------------------------------------
echo [1/3] 正在打包: src\Proxar.Abstractions
pushd "%~dp0src\Proxar.Abstractions"

dotnet pack -c Release
if %errorlevel% neq 0 (
    echo.
    echo [错误] Proxar.Abstractions 打包失败！请检查上面的错误信息。
    popd
    goto :error
)

echo [成功] Proxar.Abstractions 打包完成。
popd
echo.

:: ---------------------------------------------------
:: 2. 打包 Analyzer.Package
:: ---------------------------------------------------
echo [2/3] 正在打包: tools\Analyzer\Analyzer.Package
pushd "%~dp0tools\Analyzer\Analyzer.Package"

dotnet pack -c Release
if %errorlevel% neq 0 (
    echo.
    echo [错误] Analyzer.Package 打包失败！请检查上面的错误信息。
    popd
    goto :error
)

echo [成功] Analyzer.Package 打包完成。
popd
echo.

:: ---------------------------------------------------
:: 3. 打包 Proxar.Core
:: ---------------------------------------------------
echo [3/3] 正在打包: src\Proxar.Core
pushd "%~dp0src\Proxar.Core"

dotnet pack -c Release
if %errorlevel% neq 0 (
    echo.
    echo [错误] Proxar.Core 打包失败！请检查上面的错误信息。
    popd
    goto :error
)

echo [成功] Proxar.Core 打包完成。
popd
echo.

echo =========================================
echo 所有项目打包成功！
echo =========================================
goto :end

:error
echo =========================================
echo 打包流程已中止！
echo =========================================

:end
pause
endlocal