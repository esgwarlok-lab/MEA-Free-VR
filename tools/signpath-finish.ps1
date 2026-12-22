param(
    [Parameter(Mandatory = $true)]
    [string]$SignedAppDir
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$signedDir = [IO.Path]::GetFullPath($SignedAppDir)
if (-not (Test-Path -LiteralPath $signedDir -PathType Container)) {
    throw "The signed app directory was not found: $signedDir"
}
$signedApp = Join-Path $signedDir 'MEAFreeVR.exe'
$signedUninstaller = Join-Path $signedDir 'uninstaller.exe'
foreach ($file in @($signedApp, $signedUninstaller)) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        throw "The signed file was not found: $file"
    }
}

# Check that SignPath signed both files with the same valid certificate and timestamp.
$signerThumbprint = ''
foreach ($file in @($signedApp, $signedUninstaller)) {
    $signature = Get-AuthenticodeSignature -LiteralPath $file
    if ($null -eq $signature.SignerCertificate) {
        throw "The file has no Authenticode signature: $file"
    }
    if ($null -eq $signature.TimeStamperCertificate) {
        throw "The file has no timestamp: $file"
    }
    if ($signature.Status.ToString() -ne 'Valid') {
        throw "The signature chain is not valid on this PC (status $($signature.Status)): $file"
    }
    if ($signerThumbprint.Length -eq 0) {
        $signerThumbprint = $signature.SignerCertificate.Thumbprint
    }
    elseif ($signature.SignerCertificate.Thumbprint -ne $signerThumbprint) {
        throw 'SignPath used different signing certificates for the app and the uninstaller.'
    }
    Write-Host ("Signed file OK: $file")
    Write-Host ("  Signer: " + $signature.SignerCertificate.Subject + " [" + $signature.SignerCertificate.Thumbprint + "]")
}

# Put the signed app back and replace the unsigned engine with the signed one.
$appDest = Join-Path $root 'build\app\MEAFreeVR.exe'
Copy-Item -LiteralPath $signedApp -Destination $appDest -Force

$uninstallerDir = Join-Path $root 'build\signpath\uninstaller'
$engines = @(Get-ChildItem -LiteralPath $uninstallerDir -File -Filter 'uninst-*.e32' -ErrorAction SilentlyContinue)
if ($engines.Count -ne 1) {
    throw "Expected one uninstaller engine in $uninstallerDir, but found $($engines.Count). Run tools\signpath-prepare.ps1 first."
}
Copy-Item -LiteralPath $signedUninstaller -Destination $engines[0].FullName -Force

$iscc = Join-Path $root '.buildtools\InnoSetup\ISCC.exe'
if (-not (Test-Path -LiteralPath $iscc)) {
    throw "Inno Setup compiler was not found at $iscc. Run tools\signpath-prepare.ps1 first."
}

$version = (Get-Item -LiteralPath $appDest).VersionInfo.ProductVersion.Trim()
if ([string]::IsNullOrWhiteSpace($version)) {
    throw 'The app has no product version.'
}
$setup = Join-Path $root ("dist\MEAFreeVR-Setup-$version.exe")
if (Test-Path -LiteralPath $setup) {
    Remove-Item -LiteralPath $setup -Force
}

Write-Host ''
Write-Host '== Building the final setup with the signed app and uninstaller (Inno Setup pass 2) =='
& $iscc '/Qp' '/DSignPathFinal=1' (Join-Path $root 'installer\MEAFreeVR.iss')
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup pass 2 failed with exit code $LASTEXITCODE."
}
if (-not (Test-Path -LiteralPath $setup)) {
    throw "The setup was not created at $setup. Check that the installer version matches the app version."
}

$appSignature = Get-AuthenticodeSignature -LiteralPath $appDest
if ($null -eq $appSignature.SignerCertificate -or $appSignature.SignerCertificate.Thumbprint -ne $signerThumbprint) {
    throw 'The staged app does not have the expected SignPath signature.'
}

Write-Host ''
Write-Host ("Setup ready for the Setup signing request: $setup")
Write-Host ("Size: " + [Math]::Round((Get-Item $setup).Length / 1KB, 1) + " KB")
Write-Host 'This setup is not signed yet. Upload it for the SignPath setup signing request.'
exit 0
