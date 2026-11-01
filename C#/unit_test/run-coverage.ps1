param(
    [string]$BuildRoot = (Join-Path $env:TEMP 'CGDK.buffer.csharp-coverage'),
    [ValidateSet('Debug','Release')][string]$Configuration = 'Release',
    [ValidateRange(0,100)][double]$MinimumLineCoverage = 90,
    [ValidateRange(0,100)][double]$MinimumBranchCoverage = 90
)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force $BuildRoot | Out-Null
$BuildRoot=(Resolve-Path -LiteralPath $BuildRoot).Path
$project=Join-Path $PSScriptRoot 'unit_test.functional/NET/CGDK.buffer.unit_test.functional.NET.csproj'
& dotnet test $project -c $Configuration --artifacts-path (Join-Path $BuildRoot 'artifacts') -p:CGDKSkipPostBuildCopy=true -p:GenerateDocumentationFile=false --results-directory (Join-Path $BuildRoot 'results') --collect 'XPlat Code Coverage' --settings (Join-Path $PSScriptRoot 'coverage.runsettings') --logger 'trx;LogFileName=tests.trx' *> (Join-Path $BuildRoot 'tests.log')
if($LASTEXITCODE -ne 0){Get-Content (Join-Path $BuildRoot 'tests.log') -Tail 35;throw 'C# tests or coverage collection failed'}
$report=Get-ChildItem (Join-Path $BuildRoot 'results') -Filter coverage.cobertura.xml -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if(!$report){throw 'Coverage report missing'}
[xml]$xml=Get-Content -LiteralPath $report.FullName -Raw
$line=[double]::Parse($xml.coverage.'line-rate',[Globalization.CultureInfo]::InvariantCulture)*100
$branch=[double]::Parse($xml.coverage.'branch-rate',[Globalization.CultureInfo]::InvariantCulture)*100
$result=[pscustomobject]@{configuration=$Configuration;linePercent=$line;branchPercent=$branch;covered=[int]$xml.coverage.'lines-covered';valid=[int]$xml.coverage.'lines-valid';minimum=$MinimumLineCoverage;minimumBranch=$MinimumBranchCoverage;branchesCovered=[int]$xml.coverage.'branches-covered';branchesValid=[int]$xml.coverage.'branches-valid';report=$report.FullName}
$result | ConvertTo-Json | Set-Content (Join-Path $BuildRoot 'summary.json') -Encoding UTF8
Write-Host ('C# line: {0:F2}%; branch: {1:F2}%; report: {2}' -f $line,$branch,$report.FullName)
if($line -lt $MinimumLineCoverage){throw "C# line coverage below $MinimumLineCoverage%"}

if($branch -lt $MinimumBranchCoverage){throw "C# branch coverage below $MinimumBranchCoverage%"}
