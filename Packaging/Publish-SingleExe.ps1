[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$appDirectory = Join-Path $projectRoot 'ClipDL'
$buildDirectory = Join-Path $projectRoot 'bin\PackageBuild'
$publishDirectory = Join-Path $projectRoot 'bin\SingleExe'
$toolArchive = Join-Path $buildDirectory 'BundledTools.zip'
$toolPaths = @('yt-dlp.exe', 'ffmpeg.exe', 'ffprobe.exe') | ForEach-Object {
    $path = Join-Path $appDirectory "Tools\$_"
    if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or (Get-Item -LiteralPath $path).Length -eq 0) {
        throw "Missing bundled tool: $path"
    }
    $path
}

New-Item -ItemType Directory -Path $buildDirectory -Force | Out-Null
Compress-Archive -LiteralPath $toolPaths -DestinationPath $toolArchive -CompressionLevel Optimal -Force

& dotnet publish (Join-Path $appDirectory 'ClipDL.csproj') -c Release -r win-x64 --self-contained true `
    --artifacts-path $buildDirectory -o $publishDirectory `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=false `
    -p:DebugType=None -p:DebugSymbols=false `
    -p:ClipDLPackaged=true "-p:ClipDLToolArchive=$toolArchive"

if ($LASTEXITCODE -ne 0) { throw "Single-EXE publish failed (exit $LASTEXITCODE)." }
$files = @(Get-ChildItem -LiteralPath $publishDirectory -Force)
if ($files.Count -ne 1 -or $files[0].Name -ne 'ClipDL.exe') {
    throw "Expected only ClipDL.exe in $publishDirectory. Inspect unexpected output before distributing."
}
Write-Host "Prototype: $($files[0].FullName)"
Write-Host ("Size: {0:N1} MB" -f ($files[0].Length / 1MB))
Write-Host 'Release licensing/source-distribution review and clean-machine testing are still required.'
