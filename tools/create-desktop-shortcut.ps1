[CmdletBinding()]
param(
    [string]$Name = 'ESP-KeyBoard Studio'
)

$ErrorActionPreference = 'Stop'
$pkg = Get-AppxPackage -Name 'EspKeyboardStudio' | Select-Object -First 1
if (-not $pkg) {
    throw 'EspKeyboardStudio package is not installed.'
}

$aumid = "$($pkg.PackageFamilyName)!App"
$exe = Join-Path $pkg.InstallLocation 'EspKeyboardStudio.exe'
$desktop = [Environment]::GetFolderPath('Desktop')
$lnkPath = Join-Path $desktop ($Name + '.lnk')
$stateDir = Join-Path $env:LOCALAPPDATA 'EspKeyboardStudio'
New-Item -ItemType Directory -Force -Path $stateDir | Out-Null

# Keep the icon in a stable per-user location so package version changes do not break it.
$iconPath = Join-Path $stateDir 'EspKeyboardStudio.ico'
Add-Type -AssemblyName System.Drawing
$icon = [System.Drawing.Icon]::ExtractAssociatedIcon($exe)
if ($icon) {
    $stream = [System.IO.File]::Create($iconPath)
    try { $icon.Save($stream) } finally { $stream.Dispose(); $icon.Dispose() }
}

$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($lnkPath)
$sc.TargetPath = Join-Path $env:WINDIR 'explorer.exe'
$sc.Arguments = 'shell:AppsFolder\' + $aumid
$sc.WorkingDirectory = $env:WINDIR
$sc.Description = $Name
if (Test-Path $iconPath) {
    $sc.IconLocation = $iconPath + ',0'
}
$sc.Save()
Write-Host ('Desktop shortcut created: ' + $lnkPath)
