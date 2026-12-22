param(
    [string]$InnoVersion = '6.7.4',
    [string]$InstallDir = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($InstallDir)) {
    $InstallDir = Join-Path $root '.buildtools\InnoSetup'
}

$iscc = Join-Path $InstallDir 'ISCC.exe'
if (Test-Path $iscc) {
    Write-Host "Inno Setup is already available: $iscc"
    exit 0
}

$downloadDir = Join-Path $root '.buildtools'
$setup = Join-Path $downloadDir "innosetup-$InnoVersion.exe"
New-Item -ItemType Directory -Force -Path $downloadDir | Out-Null

if (-not (Test-Path $setup)) {
    $url = "https://github.com/jrsoftware/issrc/releases/download/is-$($InnoVersion.Replace('.', '_'))/innosetup-$InnoVersion.exe"
    Write-Host "Downloading Inno Setup $InnoVersion from $url"
    Invoke-WebRequest -Uri $url -OutFile $setup -UseBasicParsing
}

$signature = Get-AuthenticodeSignature -FilePath $setup
if ($signature.Status -ne 'Valid') {
    throw "The Inno Setup download does not have a valid signature (status: $($signature.Status))."
}
if ($signature.SignerCertificate.Subject -notmatch 'Pyrsys B\.V\.') {
    throw "The Inno Setup download has an unexpected signer: $($signature.SignerCertificate.Subject)"
}

Write-Host "Installing Inno Setup locally into $InstallDir (portable, current user, no system install)."
$arguments = @('/PORTABLE=1', '/SILENT', '/CURRENTUSER', '/NORESTART', '/SUPPRESSMSGBOXES', '/SP-', "/DIR=`"$InstallDir`"")
$process = Start-Process -FilePath $setup -ArgumentList $arguments -Wait -PassThru
if ($process.ExitCode -ne 0) {
    throw "Inno Setup setup exited with code $($process.ExitCode)."
}
if (-not (Test-Path $iscc)) {
    throw "Inno Setup was not installed at $iscc."
}
Write-Host "Inno Setup compiler: $iscc"
