param(
    [switch]$SkipPayload
)
$ErrorActionPreference = 'Stop'
$app = 'D:\DeepSeekWork\ONRIFE'
$build = 'D:\DeepSeekWork\ONRIFE-build'
$src = Join-Path $build 'src'
$payload = Join-Path $build 'payload'
$out = Join-Path $build 'out'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

New-Item -ItemType Directory -Force $out | Out-Null

# 1. uninstaller
Write-Host '== building uninstaller' -ForegroundColor Cyan
Copy-Item (Join-Path $src 'setup.manifest') (Join-Path $src 'uninstall.manifest') -Force
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /preferreduilang:en-US `
    "/win32icon:$app\assets\icon.ico" "/win32manifest:$src\uninstall.manifest" `
    "/out:$build\uninstall.exe" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    (Join-Path $src 'Uninstaller.cs')
if ($LASTEXITCODE -ne 0) { throw 'uninstaller build failed' }

# 2. staging
if (-not $SkipPayload) {
    Write-Host '== staging payload' -ForegroundColor Cyan
    if (Test-Path $payload) { Remove-Item $payload -Recurse -Force }
    New-Item -ItemType Directory -Force $payload | Out-Null
    New-Item -ItemType Directory -Force "$payload\assets", "$payload\engines\ffmpeg\bin" | Out-Null

    Copy-Item "$app\ONRIFE.exe" $payload
    Copy-Item "$app\README.md" $payload
    Copy-Item "$app\assets\icon.ico","$app\assets\icon.png" "$payload\assets"
    Copy-Item "$app\engines\ffmpeg\bin\ffmpeg.exe","$app\engines\ffmpeg\bin\ffprobe.exe" "$payload\engines\ffmpeg\bin"
    Copy-Item "$build\uninstall.exe" $payload

    # realesrgan (drop demo media)
    Copy-Item "$app\engines\realesrgan" "$payload\engines\realesrgan" -Recurse
    Remove-Item "$payload\engines\realesrgan\onepiece_demo.mp4","$payload\engines\realesrgan\input.jpg","$payload\engines\realesrgan\input2.jpg" -Force -ErrorAction SilentlyContinue

    # waifu2x (whole)
    Copy-Item "$app\engines\waifu2x" "$payload\engines\waifu2x" -Recurse

    # rife: only the models we ship
    $rifeSrc = "$app\engines\rife-ncnn-vulkan"
    $rifeDst = "$payload\engines\rife-ncnn-vulkan"
    New-Item -ItemType Directory -Force $rifeDst | Out-Null
    Copy-Item "$rifeSrc\rife-ncnn-vulkan.exe","$rifeSrc\vcomp140.dll","$rifeSrc\README.md","$rifeSrc\LICENSE" $rifeDst
    foreach ($m in @('rife-v4.6','rife-anime','rife-v4')) {
        Copy-Item "$rifeSrc\$m" $rifeDst -Recurse
    }
    "{0:N1} MB staged" -f ((Get-ChildItem -Recurse $payload -File | Measure-Object Length -Sum).Sum/1MB)
}

# 3. zip payload
Write-Host '== compressing payload' -ForegroundColor Cyan
$zipPath = Join-Path $build 'payload.zip'
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($payload, $zipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)
"{0:N1} MB zip" -f ((Get-Item $zipPath).Length/1MB)

# 4. setup stub
Write-Host '== building setup stub' -ForegroundColor Cyan
$stub = Join-Path $out 'setup_stub.exe'
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /preferreduilang:en-US `
    "/win32icon:$app\assets\icon.ico" "/win32manifest:$src\setup.manifest" `
    "/out:$stub" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    (Join-Path $src 'Installer.cs')
if ($LASTEXITCODE -ne 0) { throw 'setup build failed' }

# 5. append payload + footer
Write-Host '== assembling single-file setup' -ForegroundColor Cyan
$setup = Join-Path $out 'ONRIFE-Setup-1.0.exe'
$stubLen = (Get-Item $stub).Length
$zipLen = (Get-Item $zipPath).Length
if (Test-Path $setup) { Remove-Item $setup -Force }
$fsOut = [System.IO.File]::Create($setup)
$fsStub = [System.IO.File]::OpenRead($stub)
$fsStub.CopyTo($fsOut)
$fsStub.Dispose()
$fsZip = [System.IO.File]::OpenRead($zipPath)
$fsZip.CopyTo($fsOut)
$fsZip.Dispose()
$bw = New-Object System.IO.BinaryWriter($fsOut)
$bw.Write([Int64]$stubLen)
$bw.Write([Int64]$zipLen)
$bw.Write([System.Text.Encoding]::ASCII.GetBytes('ONRFZIP1'))
$bw.Flush(); $bw.Dispose(); $fsOut.Dispose()
"{0:N1} MB -> {1}" -f ((Get-Item $setup).Length/1MB), $setup
