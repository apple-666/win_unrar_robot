param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -Force -ItemType Directory out | Out-Null
$flags = @('/nologo','/optimize+','/codepage:65001','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
& $csc @flags /target:winexe /out:out\EasyUnzip.exe src\Batch.cs src\Window.cs
if ($LASTEXITCODE) {throw 'Build failed'}
if ($Test) {
    & $csc @flags /main:Tests /out:out\Tests.exe src\Batch.cs src\Window.cs tests\Tests.cs
    if ($LASTEXITCODE) {throw 'Test build failed'}
    & .\out\Tests.exe
    if ($LASTEXITCODE) {throw 'Tests failed'}
}
