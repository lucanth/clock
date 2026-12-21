param([switch]$SeNecessario)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist = Join-Path $PSScriptRoot 'dist'
$exe = Join-Path $dist 'CLOCK.exe'
$icon = Join-Path $PSScriptRoot 'CLOCK.ico'
$manifest = Join-Path $PSScriptRoot 'CLOCK.manifest'
$sources = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | Sort-Object Name)

if ($SeNecessario -and (Test-Path -LiteralPath $exe -PathType Leaf)) {
    $built = (Get-Item -LiteralPath $exe).LastWriteTimeUtc
    $dependencies = $sources + @(Get-Item -LiteralPath $icon, $manifest, $PSCommandPath)
    if (!($dependencies | Where-Object LastWriteTimeUtc -gt $built)) { return }
}

if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw "Instale o .NET Framework 4.8 de 64 bits. Compilador ausente em $compiler."
}
[void](New-Item -Path $dist -ItemType Directory -Force)
$options = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/platform:x64',
    '/optimize+', '/warn:4', '/warnaserror+', '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll', '/reference:Microsoft.CSharp.dll',
    "/win32icon:$icon", "/win32manifest:$manifest", "/out:$exe"
)
$files = $sources.FullName
& $compiler @options @files
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar CLOCK (csc $LASTEXITCODE)." }
Write-Host "Compilado sem erros ou avisos em $exe"
