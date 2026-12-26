@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "APPDIR=%~dp0"

rem Abertura rapida: se o exe ja existe e e mais novo que o codigo,
rem abre direto sem compilar. Se a checagem falhar, compila (seguro).
if exist "FeehBuilds.exe" (
  powershell -NoProfile -Command "if ((Get-Item 'FeehBuilds.exe').LastWriteTime -gt (Get-Item 'Program.cs').LastWriteTime) { exit 0 } else { exit 1 }" >nul 2>nul
  if not errorlevel 1 (
    echo Feeh Builds - ja compilado, abrindo direto...
    goto run
  )
  echo Feeh Builds - codigo mudou, compilando...
) else (
  echo Feeh Builds - primeira vez, compilando do codigo-fonte...
)
echo Nenhum download de terceiros. O codigo esta em Program.cs, voce pode ler antes.
echo.

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo ERRO: csc.exe do .NET Framework nao encontrado.
  echo Ele vem com o Windows 10/11. Se nao existir, me manda um print desta tela.
  pause
  exit /b 1
)

rem Espera o app antigo fechar (atualizacao reinicia pelo .bat com o
rem exe ainda aberto; compilar por cima falharia com arquivo travado).
set /a WAITED=0
:waitclose
tasklist /FI "IMAGENAME eq FeehBuilds.exe" 2>nul | find /I "FeehBuilds.exe" >nul
if not errorlevel 1 (
  if %WAITED% LSS 20 (
    timeout /t 1 /nobreak >nul
    set /a WAITED+=1
    goto waitclose
  )
)
rem Compila num temporario e so troca depois: nunca destroi o exe bom.
"%CSC%" /nologo /codepage:65001 /optimize /target:winexe /out:FeehBuilds-novo.exe /win32icon:FeehBuilds.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll Program.cs
if errorlevel 1 (
  echo.
  echo ERRO ao compilar. Copia a mensagem acima e me manda.
  if exist "FeehBuilds.exe" (
    echo Abrindo a versao anterior para o atualizador poder corrigir...
    start "" FeehBuilds.exe
    pause
    exit /b 0
  )
  pause
  exit /b 1
)
move /y FeehBuilds-novo.exe FeehBuilds.exe >nul
echo Compilado: FeehBuilds.exe

:run
rem Cria/atualiza o atalho na area de trabalho com o icone proprio.
powershell -NoProfile -ExecutionPolicy Bypass -Command "$d=[Environment]::GetFolderPath('Desktop'); $lnk=Join-Path $d 'Feeh Builds.lnk'; { $ws=New-Object -ComObject WScript.Shell; $s=$ws.CreateShortcut($lnk); $s.TargetPath=Join-Path $env:APPDIR 'FeehBuilds.exe'; $s.WorkingDirectory=$env:APPDIR.TrimEnd('\'); $s.IconLocation=(Join-Path $env:APPDIR 'FeehBuilds.ico')+',0'; $s.Description='Feeh Builds - builds do LoL'; $s.Save(); Write-Host 'Atalho pronto na area de trabalho: Feeh Builds.lnk' }"
if errorlevel 1 echo Aviso: nao consegui criar o atalho. Da pra criar pelo CRIAR-ATALHO.bat.

echo Abrindo...
start "" FeehBuilds.exe
