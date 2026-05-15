cls
@echo off
setlocal enabledelayedexpansion

set ROOT=E:\ETL
set LOGDIR=%ROOT%\logs
set APPNAME=SWNavEtl
set CSPROJ=%ROOT%\%APPNAME%.csproj

:: 0. Ensure log folder exists (keep logs)
if not exist "%LOGDIR%" mkdir "%LOGDIR%"

:: 1. Rolling log: Log_YYMMDD_HHMM.log
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyMMdd_HHmm"') do set TS=%%i
set LOG=%LOGDIR%\Log_%TS%.log

:: 2. Capture args (preferred: pass args)
::    ETLRun.bat --dry-run
::    ETLRun.bat --run
::    ETLRun.bat --recreate-targets --run
::    ETLRun.bat --set-stamp dwSaleOrderHeader 170497941780
::    ETLRun.bat --set-delete-entry 731966387
::    Add --publish to force publish + exe run:
::    ETLRun.bat --publish --run
set ARGS=%*

:: 3. Default args if none
if "%ARGS%"=="" set ARGS=--run

:: 4. Header
echo ===== [%date% %time%] START ETL =====
echo Log file: "%LOG%"
echo Args: %ARGS%
echo ===== [%date% %time%] START ETL =====>> "%LOG%"
echo Log file: "%LOG%">> "%LOG%"
echo Args: %ARGS%>> "%LOG%"

:: 5. Verify project exists
if not exist "%CSPROJ%" (
  echo ERROR: Missing project file: "%CSPROJ%"
  echo Run this once:  cd /d E:\ETL ^&^& dotnet new console --name %APPNAME% --framework net8.0
  echo ERROR: Missing project file: "%CSPROJ%">> "%LOG%"
  exit /b 1
)

:: 6. Force-kill any previously published exe (optional; ignore errors)
taskkill /IM %APPNAME%.exe /F >nul 2>&1

:: 7. Decide: publish or run (default = run)
echo %ARGS% | findstr /I "\-\-publish" >nul
set DO_PUBLISH=%ERRORLEVEL%

cd /d "%ROOT%"

if %DO_PUBLISH%==0 (
  :: 7A. Publish mode (explicit)
  :: Remove --publish from ARGS before passing to app
  set CLEANARGS=%ARGS:--publish=%
  :: Publish output folder
  set OUT=%ROOT%\bin
  if not exist "%OUT%" mkdir "%OUT%"

  :: 7A-1. Publish
  powershell -NoProfile -Command ^
    "dotnet publish '%CSPROJ%' -c Release -o '%OUT%' 2>&1 | Tee-Object -FilePath '%LOG%' -Append"
  if errorlevel 1 (
    echo ===== [%date% %time%] PUBLISH FAILED =====
    echo ===== [%date% %time%] PUBLISH FAILED =====>> "%LOG%"
    exit /b 1
  )

  :: 7A-2. Run published exe
  powershell -NoProfile -Command ^
    "& '%OUT%\%APPNAME%.exe' %CLEANARGS% 2>&1 | Tee-Object -FilePath '%LOG%' -Append"
  set RC=%ERRORLEVEL%

) else (
  :: 7B. Dev mode (default): dotnet run (fast iterations)
powershell -NoProfile -Command ^
  "dotnet run --project '%CSPROJ%' -c Release -- %ARGS% 2>&1 | Tee-Object -FilePath '%LOG%' -Append; exit $LASTEXITCODE"
set RC=%ERRORLEVEL%
)

:: 8. Footer
echo ===== [%date% %time%] END ETL (RC=%RC%) =====
echo ===== [%date% %time%] END ETL (RC=%RC%) =====>> "%LOG%"

exit /b %RC%
