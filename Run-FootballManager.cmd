@echo off
:: Double-click this file to start the whole system (server, then WPF client).
:: It runs Run-Ready.ps1. The Hebrew explanation is written there.
:: AI mark: this file was written with an AI tool.
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Run-Ready.ps1"
