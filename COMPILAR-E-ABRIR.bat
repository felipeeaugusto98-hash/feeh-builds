@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0"
set "APPDIR=%~dp0"
if exist "FeehBuilds.exe" (
  powershell -NoProfile -Command "if ((Get-Item 'FeehBuilds.exe').LastWriteTime -gt (Get-Item 'Program.cs').LastWriteTime) { exit 0 } else { exit 1 }"
  if not errorlevel 1 (
    echo Feeh Builds - ja compilado, abrindo direto...
    goto run
  )
)
echo Feeh Builds - codigo mudou, compilando...
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Compilador C# do .NET Framework nao encontrado.
  goto fail
)
:waitclose
powershell -NoProfile -Command "$exe=Join-Path $env:APPDIR 'FeehBuilds.exe'; $p=Get-Process -Name FeehBuilds -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }; if ($p) { $p | Wait-Process -Timeout 12 -ErrorAction SilentlyContinue; if($p | Where-Object { !$_.HasExited }) { exit 1 } }; exit 0"
if errorlevel 1 (
  echo Feche o Feeh Builds, inclusive na bandeja, e abra este arquivo de novo.
  goto fail
)
set "ICON="
if exist "FeehBuilds.ico" set "ICON=/win32icon:FeehBuilds.ico"
"%CSC%" /nologo /langversion:5 /codepage:65001 /optimize /target:winexe /out:FeehBuilds-novo.exe %ICON% /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll Program.cs
if errorlevel 1 goto fail
move /y FeehBuilds-novo.exe FeehBuilds.exe >nul
if errorlevel 1 goto fail
:run
if /I "%~1"=="--somente-compilar" exit /b 0
if /I "%~1"=="--sem-atalho" goto open
powershell -NoProfile -Command "$ErrorActionPreference='Stop'; $d=[Environment]::GetFolderPath('Desktop'); $lnk=Join-Path $d 'Feeh Builds.lnk'; if (Test-Path -LiteralPath $lnk) { Write-Host 'Seu atalho atual foi preservado. Para trocar, use CRIAR-ATALHO.bat.'; exit 0 }; $ws=New-Object -ComObject WScript.Shell; $s=$ws.CreateShortcut($lnk); $s.TargetPath=Join-Path $env:APPDIR 'FeehBuilds.exe'; $s.WorkingDirectory=$env:APPDIR; if(Test-Path -LiteralPath 'FeehBuilds.ico'){$s.IconLocation=(Join-Path $env:APPDIR 'FeehBuilds.ico')+',0'}; $s.Description='Feeh Builds'; $s.Save()"
if errorlevel 1 echo Atalho indisponivel. Use CRIAR-ATALHO.bat.
:open
start "" "FeehBuilds.exe"
exit /b 0
:fail
echo Nao foi possivel concluir. Nenhum aplicativo sera reaberto automaticamente.
if /I not "%~1"=="--somente-compilar" pause
exit /b 1
