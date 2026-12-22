[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fx = Split-Path -Parent $csc
if (-not (Test-Path $csc)) {
    throw "找不到 .NET Framework 4.8 的 csc.exe：$csc"
}

$sourceNames = @(
    'RgbColor.cs',
    'AppIdentity.cs',
    'AppSettings.cs',
    'AudioLoopback.cs',
    'WinRtLampArray.cs',
    'KeyboardLayout.cs',
    'Theme.cs',
    'ScreenSampler.cs',
    'GlobalKeyWatcher.cs',
    'GlobalKeyPoller.cs',
    'SpectrumAnalyzer.cs',
    'EffectContracts.cs',
    'Effects.cs',
    'EffectsExtra.cs',
    'EffectsExtra2.cs',
    'EffectEngine.cs',
    'WindowUtil.cs',
    'Controls.cs',
    'MainForm.cs',
    'MainForm.Logic.cs',
    'Program.cs'
)
$sources = $sourceNames | ForEach-Object { Join-Path $root ('src\' + $_) }
$icon = Join-Path $root 'assets\app.ico'
$binDir = Join-Path $root 'bin'
$exe = Join-Path $binDir 'EspKeyboardStudio.exe'
New-Item -ItemType Directory -Force -Path $binDir | Out-Null

& $csc /nologo /target:winexe /codepage:65001 "/win32icon:$icon" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "/r:$fx\System.Runtime.WindowsRuntime.dll" `
    "/r:$fx\System.Runtime.InteropServices.WindowsRuntime.dll" `
    "/out:$exe" $sources
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，exit=$LASTEXITCODE"
}

$packagingExe = Join-Path $root 'packaging\EspKeyboardStudio.exe'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $packagingExe) | Out-Null
Copy-Item $exe $packagingExe -Force
Write-Host "Build OK: $exe"
Write-Host "Packaged exe: $packagingExe"
