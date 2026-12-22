$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$targetDir = Join-Path $root '.buildtools\signtool'
$target = Join-Path $targetDir 'signtool.exe'

$packageVersion = '10.0.28000.3231'
$packageUrl = "https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.buildtools/$packageVersion/microsoft.windows.sdk.buildtools.$packageVersion.nupkg"
$expectedSha256 = '8a4264ae5b6294fbe74718f954fe276a5ee88c0df2b2483a6e5f53ce2be963d0'

function Test-MicrosoftSignTool {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        return $false
    }
    $signature = Get-AuthenticodeSignature -LiteralPath $Path
    return (
        $signature.Status.ToString() -eq 'Valid' -and
        $null -ne $signature.SignerCertificate -and
        $signature.SignerCertificate.Subject -like 'CN=Microsoft Corporation*'
    )
}

if (Test-MicrosoftSignTool -Path $target) {
    Write-Host "signtool already present: $target"
    exit 0
}

New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
$tempPackage = Join-Path $env:TEMP ('meavr-sdk-buildtools-' + [Guid]::NewGuid().ToString('N') + '.nupkg')

try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Write-Host "Downloading Microsoft.Windows.SDK.BuildTools $packageVersion (official NuGet package)"
    Invoke-WebRequest -Uri $packageUrl -OutFile $tempPackage -UseBasicParsing

    $hash = (Get-FileHash -Path $tempPackage -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($hash -ne $expectedSha256) {
        throw "The signtool package checksum does not match. Expected $expectedSha256 but got $hash."
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($tempPackage)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -match '^bin/[^/]+/x64/signtool\.exe$' } | Select-Object -First 1
        if ($null -eq $entry) {
            throw 'The x64 signtool.exe file was not found in the package.'
        }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
    }
    finally {
        $zip.Dispose()
    }

    if (-not (Test-MicrosoftSignTool -Path $target)) {
        throw 'The downloaded signtool.exe does not have a valid Microsoft signature.'
    }

    $signature = Get-AuthenticodeSignature -LiteralPath $target
    Write-Host "signtool ready: $target"
    Write-Host ("Signer: " + $signature.SignerCertificate.Subject)
    Write-Host ("Package SHA-256: $hash")
    exit 0
}
catch {
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Force -ErrorAction SilentlyContinue
    }
    throw
}
finally {
    if (Test-Path -LiteralPath $tempPackage) {
        Remove-Item -LiteralPath $tempPackage -Force -ErrorAction SilentlyContinue
    }
}
