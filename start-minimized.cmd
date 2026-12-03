@echo off
cd /d "%~dp0src\VideoJetPrinterTechnician.App\bin\Release\net48"
if not exist VideoJetPrinterTechnician.exe (
  echo Build first: dotnet build VideoJetPrinterTechnician.sln -c Release
  pause
  exit /b 1
)
start "" VideoJetPrinterTechnician.exe --minimized
