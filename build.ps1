[CmdletBinding()]
param([switch] $Test)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The 64-bit .NET Framework compiler is missing. Use 64-bit Windows with .NET Framework 4.8.'
}
Push-Location $PSScriptRoot
try {
    $null = New-Item -Path 'dist' -ItemType Directory -Force
    $shared = @('/nologo', '/codepage:65001', '/optimize+', '/platform:x64',
        '/warnaserror+', '/r:System.Windows.Forms.dll', '/r:Microsoft.CSharp.dll',
        'src\Program.cs', 'src\WindowsHost.cs', 'src\ProxyLease.cs')
    $files = [ordered]@{'en'='SkydiveClash.exe'; 'zh-CN'='SkydiveClash-zh-CN.exe'}
    foreach ($language in $files.Keys) {
        $binary = $files[$language]
        $options = $shared + @("src\Messages.$language.cs")
        & $compiler /target:winexe /win32icon:assets\SkydiveClash.ico "/out:dist\$binary" @options
        if ($LASTEXITCODE) { throw "Build failed for $language" }
        Write-Host "Built $binary"
        if ($Test) {
            $null = New-Item -Path 'bin' -ItemType Directory -Force
            & $compiler /target:exe /main:SkydiveClash.Tests /out:bin\Tests.exe @options tests\Tests.cs
            if ($LASTEXITCODE) { throw "Test compilation failed for $language" }
            & .\bin\Tests.exe
            if ($LASTEXITCODE) { throw "Tests failed for $language" }
        }
    }
    $checksums = foreach ($binary in $files.Values) {
        $hash = (Get-FileHash -LiteralPath "dist\$binary" -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $binary"
    }
    Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Value $checksums -Encoding Ascii
}
finally { Pop-Location }
