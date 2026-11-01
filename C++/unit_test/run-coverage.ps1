param(
    [Parameter(Mandatory=$true)][string]$CoverageTool,
    [string]$BuildRoot = (Join-Path $env:TEMP 'CGDK.buffer.cpp-coverage'),
    [string[]]$PackagePrefix = @(),
    [string]$CMake = 'cmake',
    [ValidateRange(0,100)][double]$MinimumLineCoverage = 80
)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force $BuildRoot | Out-Null
$BuildRoot=(Resolve-Path -LiteralPath $BuildRoot).Path
$build=Join-Path $BuildRoot 'build'
$configure=@('-S',$PSScriptRoot,'-B',$build,'-G','Visual Studio 17 2022','-A','x64','-DCGDK_BUFFER_BUILD_BENCHMARKS=OFF')
if($PackagePrefix.Count){$configure+=('-DCMAKE_PREFIX_PATH='+($PackagePrefix -join ';'))}
& $CMake @configure *> (Join-Path $BuildRoot 'configure.log')
if($LASTEXITCODE -ne 0){throw 'C++ coverage configure failed; inspect configure.log'}
& $CMake --build $build --config Debug --parallel 4 *> (Join-Path $BuildRoot 'build.log')
if($LASTEXITCODE -ne 0){Get-Content (Join-Path $BuildRoot 'build.log') -Tail 30;throw 'C++ coverage build failed'}
$settings=Join-Path $BuildRoot 'native-settings.xml'
'<Configuration><CodeCoverage><EnableDynamicNativeInstrumentation>True</EnableDynamicNativeInstrumentation><EnableStaticNativeInstrumentation>True</EnableStaticNativeInstrumentation><Sources><Include><Source>.*[\\/]include[\\/]cgdk[\\/].*</Source></Include></Sources></CodeCoverage></Configuration>' | Set-Content $settings -Encoding UTF8
$originalPath=$env:PATH
try {
    foreach($prefix in $PackagePrefix){$env:PATH=(Join-Path $prefix 'debug/bin')+';'+$env:PATH}
    & $CoverageTool collect --nologo -s $settings -f cobertura -o (Join-Path $BuildRoot 'coverage.cobertura.xml') (Join-Path $build 'unit_test.function/Debug/CGDK.buffer.unit_test.function.exe') *> (Join-Path $BuildRoot 'tests.log')
    if($LASTEXITCODE -ne 0){Get-Content (Join-Path $BuildRoot 'tests.log') -Tail 30;throw 'C++ tests or native collection failed'}
} finally {$env:PATH=$originalPath}
[xml]$xml=Get-Content (Join-Path $BuildRoot 'coverage.cobertura.xml') -Raw
$line=[double]::Parse($xml.coverage.'line-rate',[Globalization.CultureInfo]::InvariantCulture)*100
[pscustomobject]@{configuration='Debug';linePercent=$line;covered=[int]$xml.coverage.'lines-covered';valid=[int]$xml.coverage.'lines-valid';minimum=$MinimumLineCoverage;scope='Instrumented CGDK headers; uninstantiated templates and Unreal excluded by build, not report filters'} | ConvertTo-Json | Set-Content (Join-Path $BuildRoot 'summary.json') -Encoding UTF8
Write-Host ('C++ line: {0:F2}%; report: {1}' -f $line,(Join-Path $BuildRoot 'coverage.cobertura.xml'))
if($line -lt $MinimumLineCoverage){throw "C++ line coverage below $MinimumLineCoverage%"}
