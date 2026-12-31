@echo off
setlocal
cd /d "%~dp0"
set "FEEH_DEST=%~dp0"
echo Escolha a pasta antiga do Feeh Builds. Seus dados serao COPIADOS.
echo A pasta antiga permanece como esta.
powershell -NoProfile -STA -Command "$ErrorActionPreference='Stop'; Add-Type -AssemblyName System.Windows.Forms; $dest=$env:FEEH_DEST; if ((Test-Path -LiteralPath 'config.txt') -or (Test-Path -LiteralPath 'historico.json') -or (Test-Path -LiteralPath 'notas.json') -or (Test-Path -LiteralPath 'FeehBuilds.exe')) {throw 'Use em uma pasta nova, antes de abrir pela primeira vez.'}; $d=New-Object System.Windows.Forms.FolderBrowserDialog; $d.Description='Selecione a pasta antiga que contem o builds.json'; if($d.ShowDialog() -ne 'OK'){exit 2}; $src=$d.SelectedPath; if($src.TrimEnd('\') -eq $dest.TrimEnd('\')){throw 'Escolha a pasta antiga, diferente desta.'}; $json=Join-Path $src 'builds.json'; $db=Get-Content -LiteralPath $json -Raw -Encoding UTF8 | ConvertFrom-Json; if(!($db.builds)){throw 'Nao encontrei builds validas na pasta selecionada.'}; if(Test-Path -LiteralPath 'builds.json'){[IO.File]::Copy((Join-Path $dest 'builds.json'),(Join-Path $dest 'builds.original.json'),$false)}; foreach($name in @('builds.json','historico.json','notas.json','cache-estatico.json','cache-runas.json','config.txt')){$file=Join-Path $src $name; if(Test-Path -LiteralPath $file -PathType Leaf){[IO.File]::Copy($file,(Join-Path $dest $name),($name -eq 'builds.json')); Write-Host 'Copiado:' $name}}; Write-Host 'Pronto. Abra COMPILAR-E-ABRIR.bat.'"
if errorlevel 1 echo Operacao interrompida. Confira as mensagens acima.
pause
