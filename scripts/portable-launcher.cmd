@echo off
setlocal
rem Keep the .NET single-file runtime extraction inside this folder.
set "DOTNET_BUNDLE_EXTRACT_BASE_DIR=%~dp0.bundle"
start "" "%~dp0PawPilot.exe"
