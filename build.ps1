$ErrorActionPreference = 'Stop'
$projectDir = $PSScriptRoot
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$outDir = Join-Path $projectDir 'dist'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$sources = @(Get-ChildItem -LiteralPath (Join-Path $projectDir 'src') -Filter '*.cs' | ForEach-Object { $_.FullName })
$refs = @('/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Xml.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll')
& $compilerPath /nologo /warnaserror+ /target:exe /main:Tests "/out:$outDir\InstagramPause.Tests.exe" @refs @sources (Join-Path $projectDir 'tests\Tests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
& (Join-Path $outDir 'InstagramPause.Tests.exe')
if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
if (Test-Path -LiteralPath (Join-Path $projectDir 'src\Program.cs')) {
    & $compilerPath /nologo /warnaserror+ /target:winexe /platform:anycpu /optimize+ /main:InstagramPause.Program "/out:$outDir\InstagramPause.exe" "/win32manifest:$projectDir\app.manifest" @refs @sources
    if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
}
