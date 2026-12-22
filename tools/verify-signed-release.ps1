<#
.SYNOPSIS
Verifies a final signed MEA Free VR setup.

.DESCRIPTION
Checks the setup signature and timestamp. Then it installs the setup silently
into a temporary folder, checks the installed app and uninstaller signatures,
runs the uninstaller, and removes the test install.

Use this on a Windows runner or test PC. The uninstaller removes the normal
MEA Free VR data folder (%LOCALAPPDATA%\MEAFreeVR), so do not run the install
test on a PC that has real MEA Free VR settings or logs you want to keep.
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$SetupPath
)

$ErrorActionPreference = 'Stop'
$setup = [IO.Path]::GetFullPath($SetupPath)
if (-not (Test-Path -LiteralPath $setup -PathType Leaf)) {
    throw "The setup was not found: $setup"
}

function Get-CheckedSignature {
    param(
        [string]$FilePath,
        [string]$ExpectedThumbprint = ''
    )
    if (-not (Test-Path -LiteralPath $FilePath -PathType Leaf)) {
        throw "File not found: $FilePath"
    }
    $signature = Get-AuthenticodeSignature -LiteralPath $FilePath
    if ($null -eq $signature.SignerCertificate) {
        throw "No Authenticode signature: $FilePath"
    }
    if ($null -eq $signature.TimeStamperCertificate) {
        throw "No trusted timestamp: $FilePath"
    }
    if ($signature.Status.ToString() -ne 'Valid') {
        throw "Signature is not valid (status $($signature.Status)): $FilePath"
    }
    if ($ExpectedThumbprint -and $signature.SignerCertificate.Thumbprint -ne $ExpectedThumbprint) {
        throw "Unexpected signer on: $FilePath"
    }
    return $signature
}

$setupSignature = Get-CheckedSignature -FilePath $setup
$signerThumbprint = $setupSignature.SignerCertificate.Thumbprint
Write-Host 'Setup signature is valid and timestamped.'
Write-Host ("  Signer: " + $setupSignature.SignerCertificate.Subject)
Write-Host ("  Thumbprint: " + $signerThumbprint)

$versionInfo = (Get-Item -LiteralPath $setup).VersionInfo
$productName = $versionInfo.ProductName.Trim()
$productVersion = $versionInfo.ProductVersion.Trim()
if ($productName -ne 'MEA Free VR' -or $productVersion -notmatch '^\d+\.\d+\.\d+$') {
    throw "Unexpected setup version info. ProductName=[$productName] ProductVersion=[$productVersion]"
}
if ([IO.Path]::GetFileName($setup) -ne "MEAFreeVR-Setup-$productVersion.exe") {
    throw "The setup file name does not match product version $productVersion."
}

$target = Join-Path $env:TEMP ('meafreevr-verify-' + [Guid]::NewGuid().ToString('N'))
try {
    Write-Host ''
    Write-Host '== Silent install test =='
    $installArgs = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CURRENTUSER /DIR="' + $target + '"'
    $installProcess = Start-Process -FilePath $setup -ArgumentList $installArgs -Wait -PassThru
    if ($installProcess.ExitCode -ne 0) {
        throw "Setup exited with code $($installProcess.ExitCode)."
    }

    $installedApp = Join-Path $target 'MEAFreeVR.exe'
    $installedUninstaller = Join-Path $target 'unins000.exe'
    Get-CheckedSignature -FilePath $installedApp -ExpectedThumbprint $signerThumbprint | Out-Null
    Get-CheckedSignature -FilePath $installedUninstaller -ExpectedThumbprint $signerThumbprint | Out-Null
    Write-Host 'Installed app signature is valid and timestamped.'
    Write-Host 'Installed uninstaller signature is valid and timestamped.'

    Write-Host ''
    Write-Host '== Silent uninstall test =='
    $uninstallProcess = Start-Process -FilePath $installedUninstaller -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
    if ($uninstallProcess.ExitCode -ne 0) {
        throw "Uninstaller exited with code $($uninstallProcess.ExitCode)."
    }
    Start-Sleep -Seconds 1
    if (Test-Path -LiteralPath (Join-Path $target 'MEAFreeVR.exe')) {
        throw 'The app executable still exists after uninstall.'
    }
    Write-Host 'Silent install and uninstall completed.'
}
finally {
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host ''
Write-Host "Verified signed release: $setup"
exit 0
