$ErrorActionPreference = "Stop"
$project = Split-Path $PSScriptRoot
$dest = Join-Path $env:TEMP ("FeehSmoke-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dest | Out-Null
Write-Host "Testes e capturas em $dest"
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
foreach ($file in @("FeehBuilds.ico", "builds.json", "Program.cs", "tests\Smoke.cs")) {
    Copy-Item -LiteralPath (Join-Path $project $file) -Destination $dest
}
Push-Location $dest
try {
    & $compiler /nologo /langversion:5 /codepage:65001 /target:exe /optimize /define:SMOKE /main:FeehBuilds.Smoke /out:Smoke.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll Program.cs Smoke.cs
    if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar os testes." }
    & .\Smoke.exe
    if ($LASTEXITCODE -ne 0) { throw "Falha nos testes." }
} finally { Pop-Location }
