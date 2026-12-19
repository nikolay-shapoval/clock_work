@echo off
setlocal
pushd "%~dp0"
where py >nul 2>nul
if errorlevel 1 (
    python "Tools\serve_webgl.py" %*
) else (
    py -3 "Tools\serve_webgl.py" %*
)
set "result=%errorlevel%"
if not "%result%"=="0" pause
popd
exit /b %result%
