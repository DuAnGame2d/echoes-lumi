@echo off
setlocal
set "echoesEditor=D:\6000.6.2f1\Editor\Unity.exe"
if not exist "%echoesEditor%" (
    echo Open Unity Hub, choose Projects then Add project from disk.
    echo Choose the folder containing this file, Assets, Packages and ProjectSettings.
    pause
    exit /b 1
)
start "" "%echoesEditor%" -projectPath "%~dp0."
