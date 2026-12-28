param([switch]$Test)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $flags = @(
        '/nologo', '/unsafe', '/optimize+', '/platform:x64', '/codepage:65001'
        '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll'
        '/resource:assets\cat.png,cat', '/resource:assets\meow.wav,meow'
        '/win32icon:assets\purrsor.ico'
    )
    $sources = (Get-ChildItem -File -Filter '*.cs' -LiteralPath src).FullName
    if ($Test) {
        New-Item -ItemType Directory -Force -Path work | Out-Null
        & $compiler @flags '/target:exe' '/define:TEST' '/main:Purrsor.Tests' '/out:work\tests.exe' @sources 'tests\Tests.cs'
        if ($LASTEXITCODE) { throw 'Could not compile tests.' }
        & .\work\tests.exe
        if ($LASTEXITCODE) { throw 'Tests failed.' }
    }
    & $compiler @flags '/target:winexe' '/main:Purrsor.Program' '/out:purrsor.exe' @sources
    if ($LASTEXITCODE) { throw 'Could not compile purrsor.' }
    Write-Output "Built $PSScriptRoot\purrsor.exe"
} finally {
    Pop-Location
}
