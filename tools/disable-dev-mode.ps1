# Requires an elevated PowerShell session.
# Reverts the Developer Mode registry values changed by enable-dev-mode.ps1.
$ErrorActionPreference = 'Stop'
try {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($id)
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'This script must be run as Administrator.'
    }

    $key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock'
    if (Test-Path $key) {
        Set-ItemProperty -Path $key -Name AllowDevelopmentWithoutDevLicense -Value 0 -Type DWord -Force
        Set-ItemProperty -Path $key -Name AllowAllTrustedApps -Value 0 -Type DWord -Force
    }
    Write-Output 'Developer Mode disabled. Remove/re-register the app package as needed.'
}
catch {
    Write-Error $_
    exit 1
}
