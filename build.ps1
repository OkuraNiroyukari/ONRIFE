param(
    [switch]$Run
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found: $csc" }

$src = Get-ChildItem -Path (Join-Path $root 'src') -Recurse -Filter *.cs | ForEach-Object { $_.FullName }
$icon = Join-Path $root 'assets\icon.ico'
$out = Join-Path $root 'ONRIFE.exe'

$cargs = @(
    '/nologo', '/preferreduilang:en-US', '/target:winexe', '/platform:anycpu', '/optimize+', '/debug-',
    "/out:$out",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll', '/r:System.Management.dll'
)
if (Test-Path $icon) { $cargs += "/win32icon:$icon" }
$cargs += $src

Write-Host "compiling $($src.Count) files..." -ForegroundColor Cyan
& $csc $cargs
if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }
Write-Host "built: $out" -ForegroundColor Green
if ($Run) { Start-Process $out }


