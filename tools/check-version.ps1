param(
    [string]$Tag = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function Get-ProjectText {
    param([string]$RelativePath)
    $path = Join-Path $root $RelativePath
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Version check failed: missing file $RelativePath"
    }
    return [IO.File]::ReadAllText($path)
}

function Get-PeFileNodes {
    param([string]$RelativePath)
    [xml]$xml = Get-ProjectText -RelativePath $RelativePath
    return @($xml.SelectNodes("//*[local-name()='pe-file']"))
}

# App version: src\AssemblyInfo.cs
$assemblyInfo = Get-ProjectText -RelativePath 'src\AssemblyInfo.cs'
if ($assemblyInfo -notmatch 'AssemblyInformationalVersion\("([^"]+)"\)') {
    throw 'Version check failed: AssemblyInformationalVersion was not found in src\AssemblyInfo.cs.'
}
$version = $Matches[1]
if ($version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version check failed: unexpected version '$version' in src\AssemblyInfo.cs."
}
if ($version.Length -ge 50) {
    throw "Version check failed: version '$version' is too long for the SignPath metadata."
}

# Installer version: installer\MEAFreeVR.iss
$inno = Get-ProjectText -RelativePath 'installer\MEAFreeVR.iss'
if ($inno -notmatch '(?m)^#define\s+MyAppVersion\s+"([^"]+)"\s*$') {
    throw 'Version check failed: MyAppVersion was not found in installer\MEAFreeVR.iss.'
}
$innoAppVersion = $Matches[1]
if ($innoAppVersion -ne $version) {
    throw "Version check failed: installer MyAppVersion is $innoAppVersion, expected $version."
}
if ($inno -notmatch '(?m)^VersionInfoProductVersion=([^\r\n]+)$') {
    throw 'Version check failed: VersionInfoProductVersion was not found in installer\MEAFreeVR.iss.'
}
$innoProductVersion = $Matches[1].Trim()
if ($innoProductVersion -ne $version) {
    throw "Version check failed: installer VersionInfoProductVersion is $innoProductVersion, expected $version."
}

# SignPath XML: app version, padded uninstaller version, and padded setup version.
$paddedVersion = $version.PadRight(50)
$appNodes = Get-PeFileNodes -RelativePath 'signpath\app-and-uninstaller.xml'
$appNode = @($appNodes | Where-Object { $_.GetAttribute('path') -eq 'MEAFreeVR.exe' })
if ($appNode.Count -ne 1) {
    throw 'Version check failed: signpath\app-and-uninstaller.xml must have one MEAFreeVR.exe entry.'
}
if ($appNode[0].GetAttribute('product-version') -ne $version) {
    throw "Version check failed: signpath\app-and-uninstaller.xml app product-version does not match $version."
}
$uninstallerNode = @($appNodes | Where-Object { $_.GetAttribute('path') -eq 'uninstaller.exe' })
if ($uninstallerNode.Count -ne 1) {
    throw 'Version check failed: signpath\app-and-uninstaller.xml must have one uninstaller.exe entry.'
}
if ($uninstallerNode[0].GetAttribute('product-version') -ne $paddedVersion) {
    throw "Version check failed: signpath\app-and-uninstaller.xml uninstaller product-version does not match $version padded to 50 characters."
}

$setupName = "MEAFreeVR-Setup-$version.exe"
$setupNodes = Get-PeFileNodes -RelativePath 'signpath\setup.xml'
$setupNode = @($setupNodes | Where-Object { $_.GetAttribute('path') -eq $setupName })
if ($setupNode.Count -ne 1) {
    throw "Version check failed: signpath\setup.xml must have one $setupName entry."
}
if ($setupNode[0].GetAttribute('product-version') -ne $paddedVersion) {
    throw "Version check failed: signpath\setup.xml product-version does not match $version padded to 50 characters."
}

# Workflow: every setup file path must use the same version.
$workflow = Get-ProjectText -RelativePath '.github\workflows\release-signpath.yml'
$setupPaths = @([regex]::Matches($workflow, 'MEAFreeVR-Setup-[0-9][0-9A-Za-z.\-]*\.exe') | ForEach-Object { $_.Value } | Sort-Object -Unique)
if ($setupPaths.Count -eq 0) {
    throw 'Version check failed: no setup path was found in .github\workflows\release-signpath.yml.'
}
$wrongPaths = @($setupPaths | Where-Object { $_ -ne $setupName })
if ($wrongPaths.Count -gt 0) {
    throw ("Version check failed: workflow setup path does not match " + $setupName + ". Found: " + ($wrongPaths -join ', '))
}

# Optional tag check: compare the tag with the app version.
if (-not [string]::IsNullOrWhiteSpace($Tag)) {
    $tagVersion = $Tag -replace '^v', ''
    if ($tagVersion -ne $version) {
        throw "Version check failed: git tag $Tag does not match app version $version."
    }
}

Write-Host "Version check OK: $version"
exit 0
