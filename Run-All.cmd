@echo off
setlocal
pushd "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
  echo .NET SDK is missing or not in PATH. Install .NET 8 SDK, then reopen CMD.
  popd
  pause
  exit /b 2
)
echo Starting FlowDesk Selenium lab...
dotnet run --project "SeleniumComplexUI\SeleniumComplexUI.csproj" -- %*
set "RESULT=%ERRORLEVEL%"
echo.
echo Runner exit code: %RESULT%
popd
pause
exit /b %RESULT%
