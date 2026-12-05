@echo off
rem AI-assisted launcher, OpenAI ChatGPT, 22 October 2026.
rem Offline practice only. No database connection or persistent changes.
if exist "%~dp0MusicFestival.Desktop\bin\Release\net8.0-windows\MusicFestival.Desktop.exe" (
    start "Festival Operations" "%~dp0MusicFestival.Desktop\bin\Release\net8.0-windows\MusicFestival.Desktop.exe" --demo
) else (
    powershell.exe -NoProfile -File "%~dp0Run-Desktop.ps1" -Demo
)
