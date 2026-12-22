$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'The .NET Framework 4.x C# compiler (csc.exe) was not found.'
}

$appDir = Join-Path $root 'build\app'
New-Item -ItemType Directory -Force -Path $appDir | Out-Null
$outExe = Join-Path $appDir 'MEAFreeVR.exe'
if (Test-Path $outExe) {
    Remove-Item -LiteralPath $outExe -Force
}

$sourceFiles = @(
    (Join-Path $root 'src\AssemblyInfo.cs'),
    (Join-Path $root 'src\Program.cs'),
    (Join-Path $root 'src\Core.cs'),
    (Join-Path $root 'src\StackInstaller.cs'),
    (Join-Path $root 'src\Ui.cs'),
    (Join-Path $root 'src\ProgressForm.cs'),
    (Join-Path $root 'src\FirstPersonForm.cs'),
    (Join-Path $root 'src\MainForm.cs')
)
$icon = Join-Path $root 'assets\meavr.ico'
$manifest = Join-Path $root 'src\app.manifest'
$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    ('/win32icon:' + $icon),
    ('/win32manifest:' + $manifest),
    ('/out:' + $outExe),
    '/r:System.Windows.Forms.dll',
    '/r:System.Drawing.dll',
    '/r:System.Core.dll',
    '/r:System.IO.Compression.dll',
    '/r:System.IO.Compression.FileSystem.dll'
) + $sourceFiles

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "C# compilation failed with exit code $LASTEXITCODE."
}

Write-Host ("App compiled: $outExe (" + [Math]::Round((Get-Item $outExe).Length / 1KB, 1) + " KB)")
exit 0
