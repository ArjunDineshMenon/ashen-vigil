$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'This check requires the Windows .NET Framework C# compiler.' }
$outputDirectory = Join-Path $repoRoot 'artifacts'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$sources = @(Get-ChildItem -LiteralPath (Join-Path $repoRoot 'unity/AshenVigil/Assets/Scripts/Core') -Filter *.cs | ForEach-Object { $_.FullName })
$sources += Join-Path $repoRoot 'tests/unity/CoreChecks.cs'
$runner = Join-Path $outputDirectory 'AshenVigil.CoreChecks.exe'
& $compiler /nologo /target:exe "/out:$runner" /reference:System.Web.Extensions.dll $sources
if ($LASTEXITCODE -ne 0) { throw 'C# core compilation failed.' }
& $runner (Join-Path $repoRoot 'unity/AshenVigil/Assets/Resources/World/graveyard.json')
if ($LASTEXITCODE -ne 0) { throw 'C# core checks failed.' }
