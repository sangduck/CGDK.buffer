param(
    [string]$BuildRoot = (Join-Path $env:TEMP 'CGDK.buffer.validation'),
    [string]$CMake = 'cmake'
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
New-Item -ItemType Directory -Force $BuildRoot | Out-Null
$BuildRoot = (Resolve-Path -LiteralPath $BuildRoot).Path
$summary = [System.Collections.Generic.List[object]]::new()
function Invoke-Logged([string]$tool, [string[]]$arguments, [string]$log) {
    & $tool @arguments *> $log
    if ($LASTEXITCODE -ne 0) {
        Get-Content -LiteralPath $log -Tail 40 | Write-Host
        throw "$tool failed with exit $LASTEXITCODE; log: $log"
    }
}
function Test-Project([string]$project, [string]$label, [string]$config, [string[]]$properties) {
    $results = Join-Path $BuildRoot "results/$label/$config"
    $arguments = @('test', $project, '-c', $config, '--artifacts-path', (Join-Path $BuildRoot "artifacts/$label"),
        '--results-directory', $results, '--logger', 'trx;LogFileName=tests.trx') + $properties
    Invoke-Logged 'dotnet' $arguments (Join-Path $BuildRoot "$label-$config.log")
    [xml]$trx = Get-Content -LiteralPath (Join-Path $results 'tests.trx') -Raw
    $counters = $trx.TestRun.ResultSummary.Counters
    $summary.Add([pscustomobject]@{suite=$label;configuration=$config;total=[int]$counters.total;passed=[int]$counters.passed;failed=[int]$counters.failed;skipped=([int]$counters.total - [int]$counters.executed)})
    Write-Host "$label $config : $($counters.passed)/$($counters.total) passed; $([int]$counters.total - [int]$counters.executed) skipped"
}
foreach ($config in @('Debug','Release')) {
    Test-Project (Join-Path $root 'unit_test.functional/NET/CGDK.buffer.unit_test.functional.NET.csproj') 'functional' $config @('-p:CGDKSkipPostBuildCopy=true','-p:GenerateDocumentationFile=false')
    foreach ($flavor in @('net','core','framework')) {
        foreach ($bound in @('false','true')) {
            Test-Project (Join-Path $root 'unit_test.regression/CGDK.buffer.unit_test.regression.csproj') "regression-$flavor-bound-$bound" $config @("-p:BufferImplementation=$flavor","-p:BufferBoundCheck=$bound")
        }
    }
}
$nativeBuild = Join-Path $BuildRoot 'native'
Invoke-Logged $CMake @('-S',(Join-Path $root 'interop/native'),'-B',$nativeBuild,'-G','Visual Studio 17 2022','-A','x64') (Join-Path $BuildRoot 'native-configure.log')
foreach ($config in @('Debug','Release')) {
    Invoke-Logged $CMake @('--build',$nativeBuild,'--config',$config,'--parallel','4') (Join-Path $BuildRoot "native-$config.log")
    $native = Join-Path $nativeBuild "$config/buffer_interop.exe"
    $cppWire = Join-Path $BuildRoot "cpp-$config.bin"
    Invoke-Logged $native @('emit',$cppWire) (Join-Path $BuildRoot "cpp-emit-$config.log")
    foreach ($flavor in @('net','core','framework')) {
        Invoke-Logged 'dotnet' @('build',(Join-Path $root 'interop/CGDK.buffer.interop.csproj'),'-c',$config,"-p:BufferImplementation=$flavor",'--artifacts-path',(Join-Path $BuildRoot "interop/$flavor")) (Join-Path $BuildRoot "interop-build-$flavor-$config.log")
        $dll = Join-Path $BuildRoot "interop/$flavor/bin/CGDK.buffer.interop/$($config.ToLowerInvariant())/CGDK.buffer.interop.dll"
        $csWire = Join-Path $BuildRoot "csharp-$flavor-$config.bin"
        Invoke-Logged 'dotnet' @($dll,'read',$cppWire) (Join-Path $BuildRoot "cpp-to-$flavor-$config.log")
        Invoke-Logged 'dotnet' @($dll,'emit',$csWire) (Join-Path $BuildRoot "csharp-emit-$flavor-$config.log")
        Invoke-Logged $native @('read',$csWire) (Join-Path $BuildRoot "$flavor-to-cpp-$config.log")
        if ((Get-FileHash -LiteralPath $cppWire).Hash -ne (Get-FileHash -LiteralPath $csWire).Hash) { throw "Wire bytes differ: $flavor $config" }
        $summary.Add([pscustomobject]@{suite="interop-$flavor";configuration=$config;directions=2;identicalBytes=$true;bytes=(Get-Item -LiteralPath $cppWire).Length})
        Write-Host "interop $flavor $config : both directions passed; identical bytes"
    }
}
$summary | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $BuildRoot 'summary.json') -Encoding UTF8
Write-Host "Results: $BuildRoot"
