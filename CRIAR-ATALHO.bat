@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "APPDIR=%~dp0"

echo Feeh Builds - criando atalho na area de trabalho...
echo.

if not exist "FeehBuilds.exe" (
  echo O app ainda nao foi compilado. Compilando primeiro...
  call "%~dp0COMPILAR-E-ABRIR.bat"
  echo.
)

powershell -NoProfile -ExecutionPolicy Bypass -Command "$d=[Environment]::GetFolderPath('Desktop'); $lnk=Join-Path $d 'Feeh Builds.lnk'; $ws=New-Object -ComObject WScript.Shell; $s=$ws.CreateShortcut($lnk); $s.TargetPath=Join-Path $env:APPDIR 'FeehBuilds.exe'; $s.WorkingDirectory=$env:APPDIR.TrimEnd('\'); $s.IconLocation=(Join-Path $env:APPDIR 'FeehBuilds.ico')+',0'; $s.Description='Feeh Builds - builds do LoL'; $s.Save(); Write-Host ('Atalho pronto: ' + $lnk)"
if errorlevel 1 (
  echo.
  echo ERRO ao criar o atalho. Copia a mensagem acima e me manda.
  pause
  exit /b 1
)

echo.
echo Pronto. Agora e so clicar em "Feeh Builds" na area de trabalho pra abrir.
echo Dica: botao direito no atalho ^> Fixar na barra de tarefas.
pause
