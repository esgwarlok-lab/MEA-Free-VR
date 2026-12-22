$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sources = @(
    (Join-Path $root 'src\Core.cs'),
    (Join-Path $root 'src\StackInstaller.cs'),
    (Join-Path $root 'tests\CoreTests.cs')
)

try {
    # Compile in memory so the tests also run when Application Control blocks
    # unsigned executables on disk.
    Add-Type -Path $sources -ReferencedAssemblies @(
        'System.dll',
        'System.Core.dll',
        'System.IO.Compression.dll',
        'System.IO.Compression.FileSystem.dll'
    ) -ErrorAction Stop

    $testType = $null
    foreach ($assembly in [AppDomain]::CurrentDomain.GetAssemblies()) {
        $candidate = $assembly.GetType('CoreTests')
        if ($null -ne $candidate) {
            $testType = $candidate
            break
        }
    }
    if ($null -eq $testType) {
        throw 'The CoreTests type was not found after compiling the test sources.'
    }
    $method = $testType.GetMethod('Main', [System.Reflection.BindingFlags]'Static,Public,NonPublic')
    $code = [int]$method.Invoke($null, @())
    exit $code
}
catch {
    Write-Host ('Test run failed: ' + $_.Exception.ToString())
    if ($null -ne $_.Exception.InnerException) {
        Write-Host $_.Exception.InnerException.ToString()
    }
    exit 1
}
