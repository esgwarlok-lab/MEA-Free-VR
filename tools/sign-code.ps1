<#
.SYNOPSIS
Signs an executable or installer with an Authenticode code-signing certificate.

.DESCRIPTION
Configure one identity:
- MEAVR_SIGN_THUMBPRINT: SHA-1 thumbprint of a certificate in CurrentUser\My or
  LocalMachine\My. The certificate must have a private key.
- MEAVR_SIGN_PFX and MEAVR_SIGN_PFX_PASSWORD: path and password of a PFX file.

For a cloud certificate that appears in the Windows certificate store (for
example Certum SimplySign or SSL.com eSigner CKA), use -UseSignTool or set
MEAVR_SIGN_USE_SIGNTOOL=1. The script then calls signtool.exe, which the cloud
key provider supports. Without signtool mode it uses Windows PowerShell
Set-AuthenticodeSignature, which needs no Windows SDK.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File tools\sign-code.ps1 -File build\app\MEAFreeVR.exe

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File tools\sign-code.ps1 -File build\app\MEAFreeVR.exe -Thumbprint 0123... -UseSignTool -TimestampUrl http://time.certum.pl
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string[]]$File,

    [string]$Thumbprint = $env:MEAVR_SIGN_THUMBPRINT,
    [string]$PfxPath = $env:MEAVR_SIGN_PFX,
    [string]$TimestampUrl = '',
    [switch]$NoTimestamp,
    [switch]$UseSignTool,
    [string]$SignToolPath = $env:MEAVR_SIGNTOOL
)

$ErrorActionPreference = 'Stop'

function Resolve-SignTool {
    param([string]$ExplicitPath)

    if ($ExplicitPath) {
        if (-not (Test-Path -LiteralPath $ExplicitPath -PathType Leaf)) {
            throw ('The signtool file was not found: ' + $ExplicitPath)
        }
        return (Resolve-Path -LiteralPath $ExplicitPath).Path
    }

    $command = Get-Command 'signtool.exe' -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        return $command.Source
    }

    $root = Split-Path -Parent $PSScriptRoot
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

    throw 'signtool.exe was not found. Run tools\fetch-signtool.ps1, install Windows SDK Signing Tools, or set MEAVR_SIGNTOOL.'
}

function Get-SigningCertificate {
    param([bool]$ForSignTool)

    $thumb = ''
    if ($Thumbprint) {
        $thumb = ($Thumbprint -replace '\s', '')
        if ($thumb -notmatch '^[0-9A-Fa-f]{40}$') {
            throw 'The signing thumbprint must be 40 hexadecimal characters (the SHA-1 certificate thumbprint).'
        }
    }

    if ($thumb -and $PfxPath) {
        throw 'Set only one signing identity: thumbprint or PFX file, not both.'
    }
    if (-not $thumb -and -not $PfxPath) {
        throw 'No signing certificate is configured. Set MEAVR_SIGN_THUMBPRINT or MEAVR_SIGN_PFX and MEAVR_SIGN_PFX_PASSWORD.'
    }
    if ($ForSignTool -and -not $thumb) {
        throw 'signtool mode needs a certificate in the Windows certificate store. Use a thumbprint, not a PFX file.'
    }

    $cert = $null
    if ($thumb) {
        foreach ($storePath in @(('Cert:\CurrentUser\My\' + $thumb), ('Cert:\LocalMachine\My\' + $thumb))) {
            if (Test-Path -LiteralPath $storePath) {
                $cert = Get-Item -LiteralPath $storePath
                break
            }
        }
        if ($null -eq $cert) {
            throw ('No certificate with thumbprint ' + $thumb + ' was found in CurrentUser\My or LocalMachine\My.')
        }
    }
    else {
        $fullPfxPath = [IO.Path]::GetFullPath($PfxPath)
        if (-not (Test-Path -LiteralPath $fullPfxPath -PathType Leaf)) {
            throw ('The signing PFX file was not found: ' + $fullPfxPath)
        }
        if (-not (Test-Path Env:MEAVR_SIGN_PFX_PASSWORD)) {
            throw 'Set the PFX password in the MEAVR_SIGN_PFX_PASSWORD environment variable.'
        }
        $password = [string]$env:MEAVR_SIGN_PFX_PASSWORD
        try {
            $flags = [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet
            $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($fullPfxPath, $password, $flags)
        }
        catch {
            throw ('Could not open the PFX file. Check the path and MEAVR_SIGN_PFX_PASSWORD. ' + $_.Exception.Message)
        }
    }

    if (-not $cert.HasPrivateKey) {
        throw ('The certificate "' + $cert.Subject + '" has no private key. Install or export the certificate with its private key.')
    }

    $codeSigningOid = '1.3.6.1.5.5.7.3.3'
    $usages = @($cert.EnhancedKeyUsageList)
    if ($usages.Count -gt 0) {
        $hasCodeSigning = $false
        foreach ($usage in $usages) {
            if ($usage.ObjectId -eq $codeSigningOid) {
                $hasCodeSigning = $true
                break
            }
        }
        if (-not $hasCodeSigning) {
            throw ('The certificate "' + $cert.Subject + '" is not valid for code signing (missing the Code Signing usage).')
        }
    }

    return $cert
}

try {
    if (-not $PSBoundParameters.ContainsKey('TimestampUrl')) {
        if ($env:MEAVR_SIGN_TIMESTAMP_URL) {
            $TimestampUrl = $env:MEAVR_SIGN_TIMESTAMP_URL
        }
        else {
            $TimestampUrl = 'http://timestamp.digicert.com'
        }
    }
    $useTimestamp = -not $NoTimestamp
    if ([string]::IsNullOrWhiteSpace($TimestampUrl) -or $TimestampUrl.ToLowerInvariant() -eq 'none') {
        $useTimestamp = $false
    }

    $useSigntool = $UseSignTool -or ($env:MEAVR_SIGN_USE_SIGNTOOL -eq '1') -or ($env:MEAVR_SIGN_USE_SIGNTOOL -eq 'true')
    $cert = Get-SigningCertificate -ForSignTool:$useSigntool
    Write-Host ('Signing certificate: ' + $cert.Subject + ' [' + $cert.Thumbprint + ']')

    $signToolExe = $null
    if ($useSigntool) {
        $signToolExe = Resolve-SignTool -ExplicitPath $SignToolPath
        Write-Host ('SignTool: ' + $signToolExe)
    }

    foreach ($item in $File) {
        $fullPath = [IO.Path]::GetFullPath($item)
        if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
            throw ('File to sign was not found: ' + $fullPath)
        }

        if ($useSigntool) {
            $signArgs = @('sign', '/sha1', $cert.Thumbprint, '/fd', 'SHA256', '/d', 'MEA Free VR')
            if (-not (Test-Path -LiteralPath ('Cert:\CurrentUser\My\' + $cert.Thumbprint))) {
                $signArgs += '/sm'
            }
            if ($useTimestamp) {
                $signArgs += @('/tr', $TimestampUrl, '/td', 'SHA256')
            }
            $signArgs += $fullPath

            & $signToolExe @signArgs
            if ($LASTEXITCODE -ne 0) {
                throw ('signtool failed with exit code ' + $LASTEXITCODE + ' for: ' + $fullPath)
            }

            $signature = Get-AuthenticodeSignature -LiteralPath $fullPath
            if ($null -eq $signature.SignerCertificate -or $signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint) {
                throw ('signtool finished, but the expected signer is not on: ' + $fullPath)
            }
            if ($useTimestamp -and $null -eq $signature.TimeStamperCertificate) {
                throw ('The file has no timestamp after signing: ' + $fullPath)
            }
        }
        else {
            $signParams = @{
                FilePath      = $fullPath
                Certificate   = $cert
                HashAlgorithm = 'SHA256'
                Force         = $true
                ErrorAction   = 'Stop'
            }
            if ($useTimestamp) {
                $signParams['TimestampServer'] = $TimestampUrl
            }

            $signature = Set-AuthenticodeSignature @signParams
            if ($null -eq $signature -or $null -eq $signature.SignerCertificate) {
                throw ('Windows did not add a signature to: ' + $fullPath)
            }
            if ($useTimestamp -and $null -eq $signature.TimeStamperCertificate) {
                throw ('The file was signed, but no timestamp came back from ' + $TimestampUrl + '. Check the network, or use -NoTimestamp for local tests only. File: ' + $fullPath)
            }
        }

        Write-Host ('Signed: ' + $fullPath)
        Write-Host ('  Signer:    ' + $signature.SignerCertificate.Subject)
        Write-Host ('  Thumbprint:' + $signature.SignerCertificate.Thumbprint)
        Write-Host ('  Chain status on this PC: ' + $signature.Status)
        if ($useTimestamp) {
            Write-Host ('  Timestamp: ' + $signature.TimeStamperCertificate.Subject)
        }
        else {
            Write-Host '  Timestamp: skipped (local test only)'
        }
    }
    exit 0
}
catch {
    Write-Host ('Signing failed: ' + $_.Exception.Message)
    exit 1
}
