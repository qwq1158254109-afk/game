# Offline, project-local narrative check. This script does not install or fetch dependencies.
# The only writes are to a NEW scratch folder. Inspect the diff before copying output to Unity.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$InkArchive,
    [string]$UnityCore,
    [string]$Scratch = (Join-Path ([IO.Path]::GetTempPath()) ('RainCourt-' + [guid]::NewGuid().ToString('N'))),
    [string]$ProjectRoot = (Join-Path $PSScriptRoot '..\..')
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $ProjectRoot).Path
$map=Join-Path $root 'Assets\Scripts\CampusYard'
$ink=(Resolve-Path -LiteralPath $InkArchive).Path
if((Get-FileHash -LiteralPath $ink -Algorithm SHA256).Hash -ne '9BD0A0AED2D45B146046ECBF5A38FFE66CBAD3B2E29101942ED5E749FBE8ABF1'){
    throw 'Expected the reviewed inkle/ink v1.2.1 source archive. Do not skip hash verification.'
}
$yarn=@(Get-ChildItem -LiteralPath "$root\Library\PackageCache" -Directory -Filter 'dev.yarnspinner.unity@*' |
    Where-Object { (Get-Content -LiteralPath "$($_.FullName)\package.json" -Raw | ConvertFrom-Json).version -eq '3.2.8' })
if($yarn.Count -ne 1){throw 'Expected a single Yarn Spinner 3.2.8 in this project cache.'}
if(!$UnityCore){
    $hint=Select-String -LiteralPath "$root\Assembly-CSharp.csproj" -Pattern '<HintPath>([^<]*UnityEngine.CoreModule.dll)</HintPath>' | Select-Object -First 1
    if(!$hint){throw 'Supply -UnityCore with your installed UnityEngine.CoreModule.dll path.'}
    $UnityCore=$hint.Matches[0].Groups[1].Value
}
$core=(Resolve-Path -LiteralPath $UnityCore).Path
if([IO.Path]::GetFileName($core) -ne 'UnityEngine.CoreModule.dll'){throw 'Wrong Unity math assembly'}
$scratchPath=[IO.Path]::GetFullPath($Scratch)
if((Test-Path -LiteralPath $scratchPath) -or $scratchPath.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){
    throw 'Use a new scratch directory outside the project.'
}
Write-Host "Output: $scratchPath\out"
$utf8=[Text.UTF8Encoding]::new($false)
[IO.Directory]::CreateDirectory("$scratchPath\out") | Out-Null
$previous=@{}
$envs=@{DOTNET_CLI_HOME="$scratchPath\.cli"; DOTNET_CLI_TELEMETRY_OPTOUT='1'; DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1'; DOTNET_NOLOGO='1'; DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1'; NUGET_PACKAGES="$scratchPath\.nuget"}
foreach($k in $envs.Keys){$previous[$k]=[Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k,$envs[$k])}
Push-Location -LiteralPath $scratchPath
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=[IO.Compression.ZipFile]::OpenRead($ink)
    try {
        $cs=@($zip.Entries | Where-Object FullName -Match '^ink-1\.2\.1/(compiler|ink-engine-runtime)/[a-zA-Z0-9_ .\-/]+\.cs$')
        if($cs.Count -ne 98){throw 'Unexpected Ink source file count'}
        foreach($e in $cs + $zip.GetEntry('ink-1.2.1/LICENSE.txt')){
            $target=[IO.Path]::GetFullPath((Join-Path $scratchPath $e.FullName))
            if(!$target.StartsWith("$scratchPath\ink-1.2.1\",[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid entry'}
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($e,$target,$false)
        }
    } finally { $zip.Dispose() }
    [IO.File]::WriteAllText("$scratchPath\NuGet.Config",'<configuration><packageSources><clear/></packageSources></configuration>',$utf8)
    [IO.File]::WriteAllText("$scratchPath\global.json",'{"sdk":{"version":"9.0.100","rollForward":"latestFeature"}}',$utf8)
    Copy-Item -LiteralPath "$PSScriptRoot\ExportRain.cs","$PSScriptRoot\CheckMap.cs","$PSScriptRoot\CheckYarn.cs","$map\RainSpace.cs","$map\Narrative\RainLines.cs" -Destination $scratchPath
    [IO.File]::WriteAllText("$scratchPath\Main.cs",@'
using System;
using System.IO;
using System.Text;
ExportRain.Run(args);
var report = new[]{CheckYarn.Run(Path.Combine(args[1],"RainCourt.yarn")),CheckMap.Run()};
foreach(var line in report) Console.WriteLine(line);
File.AppendAllLines(Path.Combine(args[1],"Checks.txt"), report, new UTF8Encoding(false));
'@,$utf8)
    [IO.File]::WriteAllText("$scratchPath\RainCheck.csproj",@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="ink-1.2.1/compiler/**/*.cs;ink-1.2.1/ink-engine-runtime/**/*.cs;Main.cs;CheckMap.cs;CheckYarn.cs;ExportRain.cs;RainLines.cs;RainSpace.cs"/>
    <Reference Include="$(YarnDir)/*.dll"/>
    <Reference Include="UnityEngine.CoreModule"><HintPath>$(UnityCore)</HintPath></Reference>
  </ItemGroup>
</Project>
'@,$utf8)
    dotnet build .\RainCheck.csproj "-p:YarnDir=$($yarn[0].FullName)\Runtime\DLLs" "-p:UnityCore=$core" --disable-build-servers --nologo -v:minimal
    if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
    dotnet .\bin\Debug\net9.0\RainCheck.dll "$PSScriptRoot\RainCourt.ink" "$scratchPath\out"
    if($LASTEXITCODE -ne 0){throw 'Validation failed. Compare generated RainLines.cs with the map version before a deliberate update.'}
    function Same([string]$left,[string]$right){
        if([IO.File]::ReadAllText($left).Replace(([char]13).ToString(),[String]::Empty) -cne [IO.File]::ReadAllText($right).Replace(([char]13).ToString(),[String]::Empty)){
            throw "Out of date: $left vs $right"
        }
    }
    Same "$map\Narrative\RainLines.cs" "$scratchPath\out\RainLines.cs"
    foreach($file in 'RainCourt.json','RainCourt.yarn','Checks.txt'){
        if(Test-Path -LiteralPath "$PSScriptRoot\Preview\$file"){Same "$PSScriptRoot\Preview\$file" "$scratchPath\out\$file"}
    }
} finally {
    Pop-Location
    foreach($k in $previous.Keys){[Environment]::SetEnvironmentVariable($k,$previous[$k])}
}