@echo off
setlocal

set "TOOL_DIR=%~dp0..\EasyFramework.Tools\EasyFramework.Excel"
set "TOOL_EXE=%TOOL_DIR%\EasyFramework.Excel.exe"
set "CONFIG_FILE=%TOOL_DIR%\EasyFramework.Excel.Config.json"

echo ========================================
echo EasyFramework.Excel export
echo ========================================
echo Config: %CONFIG_FILE%
echo.

if not exist "%TOOL_EXE%" (
    echo [ERROR] EasyFramework.Excel.exe not found:
    echo %TOOL_EXE%
    echo.
    pause
    exit /b 1
)

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0ExportExcel.ps1"
set "EXIT_CODE=%ERRORLEVEL%"

if not "%EXIT_CODE%"=="0" (
    echo.
    echo Export failed. Exit code: %EXIT_CODE%
    echo.
    pause
    exit /b %EXIT_CODE%
)

echo.
echo Export completed successfully.
echo.
pause
exit /b 0
