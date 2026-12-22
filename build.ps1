<#
.SYNOPSIS
Builds MEA Free VR, runs the tests, and creates the Windows installer.

.DESCRIPTION
Code signing is optional. Configure one signing identity to sign the app, the
setup program, and the generated uninstaller:

  Thumbprint: -Thumbprint <40 hex chars> or MEAVR_SIGN_THUMBPRINT
              The certificate must be in CurrentUser\My or LocalMachine\My and
              must have a private key.

  PFX file:   -PfxPath <path> or MEAVR_SIGN_PFX
              Set the password in the MEAVR_SIGN_PFX_PASSWORD environment
              variable. Do not put the password in a file or a command line.

Use -RequireSigning to stop the build when no signing identity is configured.
The timestamp server defaults to http://timestamp.digicert.com. Use
-TimestampUrl or MEAVR_SIGN_TIMESTAMP_URL to change it. Use -NoTimestamp only
for local tests. Do not use -NoTimestamp for a public release.

For a cloud certificate that appears in the Windows certificate store (Certum
SimplySign, SSL.com eSigner CKA), add -UseSignTool. The build then uses
signtool.exe, which the cloud key provider supports. If signtool is missing,
the build downloads a Microsoft-signed copy with tools\fetch-signtool.ps1.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Thumbprint 0123456789ABCDEF0123456789ABCDEF01234567 -RequireSigning

.EXAMPLE
# Certum SimplySign cloud certificate
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Thumbprint 0123456789ABCDEF0123456789ABCDEF01234567 -UseSignTool -TimestampUrl http://time.certum.pl -RequireSigning

.EXAMPLE
$env:MEAVR_SIGN_PFX = 'C:\secure\meavr-codesign.pfx'
$env:MEAVR_SIGN_PFX_PASSWORD = 'from-your-secret-store'
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -RequireSigning
#>
[CmdletBinding()]
param(
    [string]$PfxPath,
    [string]$Thumbprint,
    [string]$TimestampUrl,
    [switch]$NoTimestamp,
    [switch]$RequireSigning,
    [switch]$UseSignTool,
    [string]$SignToolPath
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$powershell = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
if (-not (Test-Path $powershell)) {
    $powershell = 'powershell.exe'
}

function Invoke-StepScript {
    param([string]$ScriptPath, [string]$Label)
    Write-Host ''
    Write-Host "== $Label =="
    & $powershell -NoProfile -ExecutionPolicy Bypass -File $ScriptPath
    if ($LASTEXITCODE -ne 0) {
        throw "$Label failed with exit code $LASTEXITCODE."
    }
}

function Find-SignToolExecutable {
    if ($SignToolPath) {
        if (-not (Test-Path -LiteralPath $SignToolPath -PathType Leaf)) {
            throw "The signtool file was not found: $SignToolPath"
        }
        return (Resolve-Path -LiteralPath $SignToolPath).Path
    }
    if ($env:MEAVR_SIGNTOOL) {
        if (-not (Test-Path -LiteralPath $env:MEAVR_SIGNTOOL -PathType Leaf)) {
            throw "The signtool file in MEAVR_SIGNTOOL was not found: $env:MEAVR_SIGNTOOL"
        }
        return (Resolve-Path -LiteralPath $env:MEAVR_SIGNTOOL).Path
    }
    $command = Get-Command 'signtool.exe' -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        return $command.Source
    }
    $local = Join-Path $root '.buildtools\signtool\signtool.exe'
    if (Test-Path -LiteralPath $local -PathType Leaf) {
        return $local
    }
    $kitsRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    if (Test-Path -LiteralPath $kitsRoot) {
        $kits = @(Get-ChildItem -LiteralPath $kitsRoot -Directory -ErrorAction SilentlyContinue | Sort-Object Name -Descending)
        foreach ($kit in $kits) {
            $candidate = Join-Path $kit.FullName 'x64\signtool.exe'
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {
                return $candidate
            }
        }
    }
    return $null
}

# ---------------------------------------------------------------------------
# Signing configuration. Secrets stay in environment variables, never in
# command-line arguments for the sign helper or in the installer script.
# ---------------------------------------------------------------------------
$signToolName = 'meavr'
$signHelper = Join-Path $root 'tools\sign-code.ps1'
$signPfx = ''
if ($PfxPath) {
    $signPfx = $PfxPath
}
elseif ($env:MEAVR_SIGN_PFX) {
    $signPfx = $env:MEAVR_SIGN_PFX
}

$signThumbprint = ''
if ($Thumbprint) {
    $signThumbprint = $Thumbprint
}
elseif ($env:MEAVR_SIGN_THUMBPRINT) {
    $signThumbprint = $env:MEAVR_SIGN_THUMBPRINT
}

if ($signPfx -and $signThumbprint) {
    throw 'Configure only one signing identity: PfxPath/MEAVR_SIGN_PFX or Thumbprint/MEAVR_SIGN_THUMBPRINT.'
}
$signingEnabled = [bool]($signPfx -or $signThumbprint)
if ($RequireSigning -and -not $signingEnabled) {
    throw 'Signing is required, but no signing identity is configured. Set -Thumbprint or -PfxPath (or MEAVR_SIGN_THUMBPRINT or MEAVR_SIGN_PFX + MEAVR_SIGN_PFX_PASSWORD).'
}
$useSigntool = $UseSignTool -or ($env:MEAVR_SIGN_USE_SIGNTOOL -eq '1') -or ($env:MEAVR_SIGN_USE_SIGNTOOL -eq 'true')
if ($useSigntool -and -not $signingEnabled) {
    throw '-UseSignTool needs a signing identity. Set -Thumbprint (or MEAVR_SIGN_THUMBPRINT).'
}
if ($useSigntool -and $signPfx) {
    throw 'signtool mode needs a certificate in the Windows certificate store. Use -Thumbprint, not -PfxPath.'
}

if ($signingEnabled) {
    if (-not (Test-Path -LiteralPath $signHelper -PathType Leaf)) {
        throw "The signing helper was not found: $signHelper"
    }

    if ($signPfx) {
        $signPfx = [IO.Path]::GetFullPath($signPfx)
        if (-not (Test-Path -LiteralPath $signPfx -PathType Leaf)) {
            throw "The signing PFX file was not found: $signPfx"
        }
        if (-not (Test-Path Env:MEAVR_SIGN_PFX_PASSWORD)) {
            throw 'Set the PFX password in the MEAVR_SIGN_PFX_PASSWORD environment variable before you run the build.'
        }
        $env:MEAVR_SIGN_PFX = $signPfx
        Remove-Item Env:MEAVR_SIGN_THUMBPRINT -ErrorAction SilentlyContinue
    }
    else {
        $signThumbprint = ($signThumbprint -replace '\s', '')
        if ($signThumbprint -notmatch '^[0-9A-Fa-f]{40}$') {
            throw 'The signing thumbprint must be 40 hexadecimal characters (the SHA-1 certificate thumbprint).'
        }
        $signThumbprint = $signThumbprint.ToUpperInvariant()
        $env:MEAVR_SIGN_THUMBPRINT = $signThumbprint
        Remove-Item Env:MEAVR_SIGN_PFX -ErrorAction SilentlyContinue
        Remove-Item Env:MEAVR_SIGN_PFX_PASSWORD -ErrorAction SilentlyContinue
    }

    if ($NoTimestamp) {
        $env:MEAVR_SIGN_TIMESTAMP_URL = 'none'
    }
    else {
        $effectiveTimestamp = ''
        if ($PSBoundParameters.ContainsKey('TimestampUrl')) {
            $effectiveTimestamp = $TimestampUrl
        }
        elseif ($env:MEAVR_SIGN_TIMESTAMP_URL) {
            $effectiveTimestamp = $env:MEAVR_SIGN_TIMESTAMP_URL
        }
        else {
            $effectiveTimestamp = 'http://timestamp.digicert.com'
        }
        if ([string]::IsNullOrWhiteSpace($effectiveTimestamp) -or $effectiveTimestamp.ToLowerInvariant() -eq 'none') {
            throw 'A timestamp URL is required for a signed release. Set -TimestampUrl, set MEAVR_SIGN_TIMESTAMP_URL, or use -NoTimestamp for local tests only.'
        }
        $env:MEAVR_SIGN_TIMESTAMP_URL = $effectiveTimestamp
    }

    if ($useSigntool) {
        $foundSignTool = Find-SignToolExecutable
        if (-not $foundSignTool) {
            Invoke-StepScript -ScriptPath (Join-Path $root 'tools\fetch-signtool.ps1') -Label 'Downloading signtool'
            $foundSignTool = Find-SignToolExecutable
        }
        if (-not $foundSignTool) {
            throw 'signtool.exe was not found. Run tools\fetch-signtool.ps1 or install Windows SDK Signing Tools.'
        }
        $env:MEAVR_SIGNTOOL = $foundSignTool
        $env:MEAVR_SIGN_USE_SIGNTOOL = '1'
    }
    else {
        Remove-Item Env:MEAVR_SIGN_USE_SIGNTOOL -ErrorAction SilentlyContinue
    }
}
else {
    Remove-Item Env:MEAVR_SIGN_USE_SIGNTOOL -ErrorAction SilentlyContinue
}
$expectTimestamp = $signingEnabled -and -not $NoTimestamp

Write-Host ''
if ($signingEnabled) {
    if ($signPfx) {
        Write-Host "Signing: ON (PFX file)"
    }
    else {
        Write-Host "Signing: ON (certificate thumbprint $signThumbprint)"
    }
    if ($useSigntool) {
        Write-Host "Signing method: signtool (cloud or hardware key in the certificate store)"
    }
    else {
        Write-Host 'Signing method: Windows PowerShell Set-AuthenticodeSignature'
    }
    if ($expectTimestamp) {
        Write-Host ("Timestamp server: " + $env:MEAVR_SIGN_TIMESTAMP_URL)
    }
    else {
        Write-Host 'Timestamp: OFF (local test only; do not release this build)'
    }
}
else {
    Write-Host 'Signing: OFF (unsigned build)'
}

# 1. Icon
Invoke-StepScript -ScriptPath (Join-Path $root 'tools\make-icon.ps1') -Label 'Generating icon'

# 2. Tests (compiled in memory, so they run under Application Control policies)
Invoke-StepScript -ScriptPath (Join-Path $root 'tests\run-tests.ps1') -Label 'Running tests'

# 3. Compile the desktop app with the .NET Framework C# compiler
Invoke-StepScript -ScriptPath (Join-Path $root 'tools\build-app.ps1') -Label 'Compiling MEA Free VR'
$outExe = Join-Path $root 'build\app\MEAFreeVR.exe'
if (-not (Test-Path -LiteralPath $outExe)) {
    throw "The app executable was not created at $outExe."
}

# 4. Sign the app before Inno Setup packages it. The installed exe then keeps
#    its signature, and Inno Setup signs the setup and uninstaller separately.
$appSignerThumbprint = ''
if ($signingEnabled) {
    Write-Host ''
    Write-Host '== Signing app =='
    & $powershell -NoProfile -ExecutionPolicy Bypass -File $signHelper -File $outExe
    if ($LASTEXITCODE -ne 0) {
        throw "App signing failed with exit code $LASTEXITCODE."
    }
    $appSignature = Get-AuthenticodeSignature -LiteralPath $outExe
    if ($null -eq $appSignature.SignerCertificate) {
        throw 'The app signature is missing after signing.'
    }
    if ($expectTimestamp -and $null -eq $appSignature.TimeStamperCertificate) {
        throw 'The app signature has no timestamp.'
    }
    $appSignerThumbprint = $appSignature.SignerCertificate.Thumbprint
    Write-Host ("App signed by: " + $appSignature.SignerCertificate.Subject + " [" + $appSignerThumbprint + "]")
    Write-Host ("App chain status on this PC: " + $appSignature.Status)
}

# 5. Inno Setup compiler (downloaded once to .buildtools, portable, signed upstream)
Write-Host ''
Write-Host '== Preparing Inno Setup =='
$iscc = Join-Path $root '.buildtools\InnoSetup\ISCC.exe'
if (-not (Test-Path $iscc)) {
    Invoke-StepScript -ScriptPath (Join-Path $root 'tools\fetch-innosetup.ps1') -Label 'Downloading Inno Setup'
}
if (-not (Test-Path $iscc)) {
    throw "Inno Setup compiler was not found at $iscc."
}

# 6. Build the installer. For a signed build, pass the Sign Tool command to
#    ISCC. Inno Setup uses it for Setup, the generated uninstaller, and its
#    temporary self-copies.
Write-Host ''
Write-Host '== Building Windows installer =='
$distDir = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $distDir | Out-Null
$setup = Join-Path $distDir 'MEAFreeVR-Setup-1.0.0.exe'
if (Test-Path -LiteralPath $setup) {
    Remove-Item -LiteralPath $setup -Force
}
$iss = Join-Path $root 'installer\MEAFreeVR.iss'
$isccArgs = @('/Qp')
if ($signingEnabled) {
    # Inno replaces $q with a double quote and $f with the quoted file name.
    # The sign helper reads the certificate from the environment so no secret
    # goes into this command line.
    $signCommand = '$q' + $powershell + '$q -NoProfile -ExecutionPolicy Bypass -File $q' + $signHelper + '$q -File $f'
    $isccArgs += '/DSignedBuild=1'
    $isccArgs += ('/S' + $signToolName + '=' + $signCommand)
}
$isccArgs += $iss
& $iscc @isccArgs
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
}

if (-not (Test-Path -LiteralPath $setup)) {
    throw "The installer was not created at $setup."
}

# 7. Verify the setup signature and report the result.
$setupSignature = $null
if ($signingEnabled) {
    $setupSignature = Get-AuthenticodeSignature -LiteralPath $setup
    if ($null -eq $setupSignature.SignerCertificate) {
        throw 'The installer signature is missing after the signed build.'
    }
    if ($expectTimestamp -and $null -eq $setupSignature.TimeStamperCertificate) {
        throw 'The installer signature has no timestamp.'
    }
    if ($setupSignature.SignerCertificate.Thumbprint -ne $appSignerThumbprint) {
        throw 'The installer signer does not match the app signer.'
    }
}

Write-Host ''
Write-Host '== Build complete =='
Write-Host ("Installer: $setup")
Write-Host ("Size:      " + [Math]::Round((Get-Item $setup).Length / 1KB, 1) + " KB")
$hash = (Get-FileHash -Path $setup -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host ("SHA-256:   $hash")
Write-Host ''
if ($signingEnabled) {
    Write-Host 'Signing:   ON'
    Write-Host ("Signer:    " + $setupSignature.SignerCertificate.Subject)
    Write-Host ("Thumbprint:" + $setupSignature.SignerCertificate.Thumbprint)
    if ($expectTimestamp) {
        Write-Host ('Timestamp: yes (' + $setupSignature.TimeStamperCertificate.Subject + ')')
    }
    else {
        Write-Host 'Timestamp: none (local test only)'
    }
    Write-Host ("Chain status on this PC: " + $setupSignature.Status)
    Write-Host ''
    Write-Host 'The app, setup, uninstaller, and setup self-copies are signed with the same certificate.'
    Write-Host 'Smart App Control needs a certificate from a CA in the Microsoft Trusted Root Program.'
    Write-Host 'Managed PCs also need an App Control or AppLocker rule that trusts your signer.'
    if ($setupSignature.Status.ToString() -ne 'Valid') {
        Write-Host 'The chain status on this PC is not Valid. Install the full certificate chain (and trust the root) before you release.'
    }
}
else {
    Write-Host 'Signing:   OFF - this installer and app are unsigned.'
    Write-Host 'To sign, configure -Thumbprint or -PfxPath (or MEAVR_SIGN_THUMBPRINT or MEAVR_SIGN_PFX + MEAVR_SIGN_PFX_PASSWORD) and run build.ps1 again.'
    Write-Host 'Windows Smart App Control and Application Control policies require a trusted code-signing signature.'
}
