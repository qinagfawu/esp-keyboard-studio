# Requires an elevated PowerShell session.
# Enables Windows Developer Mode so a loose-layout MSIX package can be registered.
# This is needed to give ESP-KeyBoard Studio a package identity for the official
# Windows.Devices.Lights ambient-lighting API.
$ErrorActionPreference = 'Stop'
$log = Join-Path $PSScriptRoot 'enable-dev-mode.log'
try {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($id)
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'This script must be run as Administrator.'
    }

    $key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock'
    New-Item -Path $key -Force | Out-Null
    New-ItemProperty -Path $key -Name AllowDevelopmentWithoutDevLicense -Value 1 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -Path $key -Name AllowAllTrustedApps -Value 1 -PropertyType DWord -Force | Out-Null
    "OK user=$($id.Name) at $(Get-Date -Format o)" | Set-Content -Path $log -Encoding UTF8
    Write-Output 'Developer Mode enabled.'
}
catch {
    "ERR $($_.Exception.Message)" | Set-Content -Path $log -Encoding UTF8
    Write-Error $_
    exit 1
}
