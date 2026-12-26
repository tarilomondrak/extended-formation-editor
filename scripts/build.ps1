param([string]$GamePath)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Find-SeaPower.ps1"

if (!$GamePath) {
    $GamePath = Find-SeaPower
}
if (!(Test-Path "$GamePath\BepInEx\core\BepInEx.dll")) {
    throw 'BepInEx 5 reference missing.'
}

$root = Split-Path $PSScriptRoot
dotnet format whitespace "$root\ExtendedFormationEditor.slnx" --no-restore --verify-no-changes
if ($LASTEXITCODE) {
    throw 'Check formatting with: dotnet format whitespace ExtendedFormationEditor.slnx --no-restore'
}

dotnet test "$root\tests" -c Release
if ($LASTEXITCODE) {
    throw 'Tests failed'
}
dotnet build "$root\src" -c Release "-p:GamePath=$GamePath"
if ($LASTEXITCODE) {
    throw 'Build failed'
}

$plugin = "$root\src\bin\Release\netstandard2.1\ExtendedFormationEditor.dll"
$version = [System.Reflection.AssemblyName]::GetAssemblyName($plugin).Version.ToString(3)
$out = "$root\artifacts\$version\ExtendedFormationEditor"
New-Item -ItemType Directory -Force -Path $out | Out-Null
Copy-Item $plugin $out
Copy-Item "$root\mod\_info.ini" $out
Copy-Item "$root\CHANGELOG.md" $out
Copy-Item "$root\LICENSE" "$out\LICENSE.txt"
Write-Host "Keel mod folder ready: $out"
