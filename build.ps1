[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$GameDir,

    [string]$DotnetRoot = (Join-Path $env:ProgramFiles 'dotnet')
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Find-NightshiftVersion {
    param([string]$Root, [string]$Filter)
    $version = Get-ChildItem -LiteralPath $Root -Directory -Filter $Filter |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+$' } |
        Sort-Object { [version]$_.Name } -Descending |
        Select-Object -First 1
    if (-not $version) { throw "No matching installation ($Filter) found in $Root" }
    return $version.FullName
}

$loader = Join-Path (Get-Item -LiteralPath $GameDir).FullName 'MelonLoader'
$interop = Join-Path $loader 'Il2CppAssemblies'
if (-not (Test-Path -LiteralPath (Join-Path $interop 'Assembly-CSharp.dll'))) {
    throw 'Check -GameDir and start Granny once with MelonLoader to generate Il2CppAssemblies.'
}

$sdk = Find-NightshiftVersion (Join-Path $DotnetRoot 'sdk') '*'
$runtime = Find-NightshiftVersion (Join-Path $DotnetRoot 'shared\Microsoft.NETCore.App') '6.*'
$desktop = Find-NightshiftVersion (Join-Path $DotnetRoot 'shared\Microsoft.WindowsDesktop.App') '6.*'
$compiler = Join-Path $sdk 'Roslyn\bincore\csc.dll'

# Compile against the local game and runtime. Never copy their assemblies into the build.
$references = @(Get-ChildItem -LiteralPath $runtime -File -Filter '*.dll' |
    Where-Object { $_.Name -match '^(System\.|netstandard|mscorlib)' -and $_.Name -notmatch '\.Native\.' } |
    Sort-Object Name | ForEach-Object { $_.FullName })
$references += Join-Path $desktop 'System.Drawing.Common.dll'
foreach ($name in 'MelonLoader', 'Il2CppInterop.Runtime', '0Harmony', 'Il2CppInterop.Common') {
    $references += Join-Path $loader "net6\$name.dll"
}
$gameAssemblies = @(
    'Assembly-CSharp', 'Assembly-CSharp-firstpass', 'Il2Cppmscorlib', 'Il2CppSystem',
    'Il2CppSystem.Core', 'Unity.InputSystem', 'UnityEngine', 'UnityEngine.CoreModule',
    'UnityEngine.InputLegacyModule', 'UnityEngine.IMGUIModule', 'UnityEngine.PhysicsModule',
    'UnityEngine.AudioModule', 'UnityEngine.AIModule', 'UnityEngine.AnimationModule',
    'UnityEngine.UI', 'UnityEngine.UIModule', 'UnityEngine.TextRenderingModule',
    'UnityEngine.ScreenCaptureModule', 'UnityEngine.ImageConversionModule'
)
foreach ($name in $gameAssemblies) {
    $references += Join-Path $interop "$name.dll"
}
foreach ($file in @($compiler) + $references) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing file: $file" }
}

$sourceRoot = Join-Path $PSScriptRoot 'src'
$sources = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -File -Filter '*.cs' |
    Sort-Object Name | ForEach-Object { $_.FullName })
$outputDir = Join-Path $PSScriptRoot 'bin'
[void][System.IO.Directory]::CreateDirectory($outputDir)
$output = Join-Path $outputDir 'Nightshift.dll'
$options = @(
    '-noconfig', '-nologo', '-target:library', '-nostdlib+', '-langversion:latest',
    '-optimize+', '-utf8output', '-define:release', "-out:$output"
)
$options += @($references | ForEach-Object { "-r:$_" })
& (Join-Path $DotnetRoot 'dotnet.exe') $compiler @options @sources
if ($LASTEXITCODE -ne 0) { throw "Compilation failed (exit code $LASTEXITCODE)." }
Write-Output "Built $output"
