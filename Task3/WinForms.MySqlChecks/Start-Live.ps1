# Separate verification launcher. Does not alter saved credentials or environment.
$ErrorActionPreference = 'Stop'
$Host.UI.RawUI.WindowTitle = 'COMP1551 - isolated MySQL test - password stays local'
$livePython = 'C:/Users/anct7/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe'
& $livePython -X utf8 (Join-Path $PSScriptRoot 'Run-Live.py')
