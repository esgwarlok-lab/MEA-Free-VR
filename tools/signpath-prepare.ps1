$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$powershell = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
if (-not (Test-Path $powershell)) {
    $powershell = 'powershell.exe'
}

$signpathDir = Join-Path $root 'build\signpath'
if (Test-Path -LiteralPath $signpathDir) {
    Remove-Item -LiteralPath $signpathDir -Recurse -Force
}
$unsignedDir = Join-Path $signpathDir 'unsigned'
$uninstallerDir = Join-Path $signpathDir 'uninstaller'
$preDir = Join-Path $signpathDir 'pre'
New-Item -ItemType Directory -Force -Path $unsignedDir, $uninstallerDir, $preDir | Out-Null

# 1. Build the unsigned app.
& $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\build-app.ps1')
if ($LASTEXITCODE -ne 0) {
    throw "App build failed with exit code $LASTEXITCODE."
}
$appExe = Join-Path $root 'build\app\MEAFreeVR.exe'
if (-not (Test-Path -LiteralPath $appExe)) {
    throw 'The app executable was not created.'
}
if ($null -ne (Get-AuthenticodeSignature -LiteralPath $appExe).SignerCertificate) {
    throw 'The app already has a signature. SignPath needs an unsigned input.'
}

# 2. Make sure the pinned Inno Setup compiler is available.
$iscc = Join-Path $root '.buildtools\InnoSetup\ISCC.exe'
if (-not (Test-Path -LiteralPath $iscc)) {
    & $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\fetch-innosetup.ps1')
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup download failed with exit code $LASTEXITCODE."
    }
}
if (-not (Test-Path -LiteralPath $iscc)) {
    throw "Inno Setup compiler was not found at $iscc."
}

# 3. First Inno Setup pass: write the unsigned uninstaller engine and stop.
#    Inno Setup exits with code 2 on purpose in this offline signing mode.
Write-Host ''
Write-Host '== Generating the unsigned uninstaller engine (Inno Setup pass 1) =='
& $iscc '/Qp' '/DSignPathPrepare=1' (Join-Path $root 'installer\MEAFreeVR.iss')
$isccExit = $LASTEXITCODE
$engines = @(Get-ChildItem -LiteralPath $uninstallerDir -File -Filter 'uninst-*.e32' -ErrorAction SilentlyContinue)
if ($engines.Count -ne 1) {
    throw "Expected one uninstaller engine in $uninstallerDir, but found $($engines.Count). Inno Setup exit code: $isccExit."
}
if ($isccExit -ne 2) {
    throw "Inno Setup pass 1 exited with code $isccExit. Expected code 2 (signed uninstaller mode waiting for an external signature)."
}
$engine = $engines[0]

# 4. Stage the two PE files for SignPath. The engine gets an .exe extension so
#    SignPath recognizes it as a PE file.
Copy-Item -LiteralPath $appExe -Destination (Join-Path $unsignedDir 'MEAFreeVR.exe') -Force
Copy-Item -LiteralPath $engine.FullName -Destination (Join-Path $unsignedDir 'uninstaller.exe') -Force

Write-Host ''
Write-Host '== Unsigned files ready for SignPath =='
Write-Host ("App:         " + (Join-Path $unsignedDir 'MEAFreeVR.exe'))
Write-Host ("Uninstaller: " + (Join-Path $unsignedDir 'uninstaller.exe'))
Write-Host ("Engine:      " + $engine.Name)
exit 0
