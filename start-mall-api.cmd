@echo off
cd /d "%~dp0"
"C:\Program Files\dotnet\dotnet.exe" run --project .\Mall.Api --no-build --no-restore --launch-profile http
