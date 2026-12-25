function Find-SeaPower {
    $relative = 'Sea Power_Data\Managed\Seapower-Scripts.dll'
    $roots = @(
        (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
        (Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -ErrorAction SilentlyContinue).InstallPath
        "${env:ProgramFiles(x86)}\Steam"
    )
    $libraries = foreach ($root in ($roots | Where-Object { $_ } | Select-Object -Unique)) {
        $root
        $vdf = Join-Path $root 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($line in Get-Content -LiteralPath $vdf -Encoding UTF8) {
                if ($line -match '^\s*"(?:path|\d+)"\s+"([^"]+)"') {
                    $Matches[1].Replace('\\', '\')
                }
            }
        }
    }
    foreach ($library in ($libraries | Select-Object -Unique)) {
        $manifest = Join-Path $library 'steamapps\appmanifest_1286220.acf'
        if (!(Test-Path -LiteralPath $manifest)) { continue }
        $acf = Get-Content -LiteralPath $manifest -Raw -Encoding UTF8
        if ($acf -match '"installdir"\s+"([^"]+)"') {
            $game = Join-Path $library "steamapps\common\$($Matches[1])"
            if (Test-Path -LiteralPath (Join-Path $game $relative)) { return $game }
        }
    }
    throw 'Sea Power not found. Supply -GamePath pointing to the game directory.'
}
