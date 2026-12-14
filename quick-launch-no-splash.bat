@echo off
chcp 65001 >nul
title Antigravity Quick Launcher (No Splash + Nebula Logo)
setlocal EnableDelayedExpansion

set "ROOT=%~dp0"
set "CFG=%ROOT%config.ini"
set "AGY_EXE="
set "PROXY_URL="
set "DEBUG_PORT=19222"
set "ENABLE_INJECT=true"

if exist "%CFG%" (
    for /f "usebackq tokens=1,* delims==" %%A in ("%CFG%") do (
        set "LINE=%%A"
        if not "!LINE:~0,1!"=="#" if not "!LINE:~0,1!"==";" (
            for /f "tokens=* delims= " %%K in ("%%A") do set "KEY=%%K"
            for /f "tokens=* delims= " %%V in ("%%B") do set "VAL=%%V"
            if /i "!KEY!"=="antigravity_exe" set "AGY_EXE=!VAL!"
            if /i "!KEY!"=="proxy_url" set "PROXY_URL=!VAL!"
            if /i "!KEY!"=="debug_port" if not "!VAL!"=="" set "DEBUG_PORT=!VAL!"
            if /i "!KEY!"=="enable_logo_inject" set "ENABLE_INJECT=!VAL!"
        )
    )
)

if "%AGY_EXE%"=="" (
    set "AGY_EXE=%LOCALAPPDATA%\Programs\antigravity\Antigravity.exe"
)

if not exist "%AGY_EXE%" (
    echo [错误] 未找到 Antigravity.exe: "%AGY_EXE%"
    echo 请在 config.ini 中填写正确的 antigravity_exe 路径！
    pause
    exit /b 1
)

set "ARGS=--remote-debugging-port=%DEBUG_PORT%"
if not "%PROXY_URL%"=="" (
    set "HTTP_PROXY=%PROXY_URL%"
    set "HTTPS_PROXY=%PROXY_URL%"
    set "NO_PROXY=localhost,127.0.0.1"
    set "ARGS=--proxy-server=%PROXY_URL% %ARGS%"
)

start "" "%AGY_EXE%" %ARGS%

if /i not "%ENABLE_INJECT%"=="false" (
    powershell -NoProfile -WindowStyle Hidden -Command "Start-Process node -ArgumentList '\"%ROOT%inject-logo.mjs\" --port=%DEBUG_PORT%' -WorkingDirectory '%ROOT%' -WindowStyle Hidden"
)

exit
