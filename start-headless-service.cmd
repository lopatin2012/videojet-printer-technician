@echo off
cd /d "%~dp0src\VideoJetPrinterTechnician.Service\bin\Release\net48"
if not exist VideoJetPrinterTechnician.Service.exe (
  echo Build first: dotnet build VideoJetPrinterTechnician.sln -c Release
  pause
  exit /b 1
)
VideoJetPrinterTechnician.Service.exe serve --port 8099 --bind localhost --folder "%~dp0archives"
pause
