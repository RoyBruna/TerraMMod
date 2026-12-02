param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$TerrariaDir = "",
    [switch]$ManagedOnly,
    [switch]$PackageZip
)

$ErrorActionPreference = "Stop"

$root = $PSScriptRoot

if ([string]::IsNullOrWhiteSpace($TerrariaDir)) {
    $candidates = @(
        "C:\Program Files (x86)\Steam\steamapps\common\Terraria",
        "C:\Program Files\Steam\steamapps\common\Terraria",
        "D:\Steam\steamapps\common\Terraria",
        "D:\SteamLibrary\steamapps\common\Terraria",
        "E:\Steam\steamapps\common\Terraria",
        "E:\SteamLibrary\steamapps\common\Terraria"
    )
    try {
        $regSteam = (Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -Name "SteamPath" -ErrorAction SilentlyContinue).SteamPath
        if (-not [string]::IsNullOrWhiteSpace($regSteam)) {
            $steamWin = $regSteam -replace '/', '\'
            $candidates += (Join-Path $steamWin "steamapps\common\Terraria")
            $vdfReg = Join-Path $steamWin "steamapps\libraryfolders.vdf"
            if (Test-Path $vdfReg) {
                Select-String -Path $vdfReg -Pattern '"path"\s+"([^"]+)"' | ForEach-Object {
                    $lib = $_.Matches[0].Groups[1].Value -replace '\\\\', '\'
                    $candidates += (Join-Path $lib "steamapps\common\Terraria")
                }
            }
        }
    } catch {}

    $vdf = "C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf"
    if (Test-Path $vdf) {
        Select-String -Path $vdf -Pattern '"path"\s+"([^"]+)"' | ForEach-Object {
            $lib = $_.Matches[0].Groups[1].Value -replace '\\\\', '\'
            $candidates += (Join-Path $lib "steamapps\common\Terraria")
        }
    }
    foreach ($c in ($candidates | Select-Object -Unique)) {
        if (Test-Path (Join-Path $c "Terraria.exe")) {
            $TerrariaDir = $c
            break
        }
    }
}

if ([string]::IsNullOrWhiteSpace($TerrariaDir) -or -not (Test-Path (Join-Path $TerrariaDir "Terraria.exe"))) {
    throw "Terraria.exe not found. Pass -TerrariaDir 'path\to\Terraria'."
}

$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnetCmd) {
    throw ".NET SDK not found. Install it via: winget install Microsoft.DotNet.SDK.8"
}

Write-Host "Using Terraria directory: $TerrariaDir"

Write-Host "`n[1/3] Building TerrariaModMenu.Core (net48/x86, $Configuration)"
dotnet build (Join-Path $root "src\TerrariaModMenu.Core\TerrariaModMenu.Core.csproj") `
    -c $Configuration -p:Platform=x86 -p:TerrariaDir="$TerrariaDir"
if ($LASTEXITCODE -ne 0) { throw "Core build failed ($LASTEXITCODE)." }

Write-Host "`n[2/3] Building TerraMMod Zero-Injection Launcher (net48/x86, $Configuration)"
dotnet build (Join-Path $root "src\TerrariaModMenu.Launcher\TerrariaModMenu.Launcher.csproj") `
    -c $Configuration -p:Platform=x86
if ($LASTEXITCODE -ne 0) { throw "Launcher build failed ($LASTEXITCODE)." }

$launcherExeBuilt = Join-Path $root "src\TerrariaModMenu.Launcher\bin\x86\$Configuration\TerraMMod.exe"
$peBytes = [System.IO.File]::ReadAllBytes($launcherExeBuilt)
$peHeaderOffset = [BitConverter]::ToInt32($peBytes, 0x3C)
$charsOffset = $peHeaderOffset + 22
$peChars = [BitConverter]::ToUInt16($peBytes, $charsOffset)
if (($peChars -band 0x0020) -eq 0) {
    $newChars = [uint16]($peChars -bor 0x0020)
    $peBytes[$charsOffset] = [byte]($newChars -band 0xFF)
    $peBytes[$charsOffset + 1] = [byte](($newChars -shr 8) -band 0xFF)
    $checksumOffset = $peHeaderOffset + 88
    $peBytes[$checksumOffset] = 0
    $peBytes[$checksumOffset + 1] = 0
    $peBytes[$checksumOffset + 2] = 0
    $peBytes[$checksumOffset + 3] = 0
    [System.IO.File]::WriteAllBytes($launcherExeBuilt, $peBytes)
}
Write-Host "Applied IMAGE_FILE_LARGE_ADDRESS_AWARE (4GB x86) to TerraMMod.exe"

$builtNative = $false
if (-not $ManagedOnly) {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $vsPath = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
        $msbuild = if ($vsPath) { Join-Path $vsPath "MSBuild\Current\Bin\MSBuild.exe" } else { "" }
        if (-not [string]::IsNullOrWhiteSpace($msbuild) -and (Test-Path $msbuild)) {
            $toolset = "v145"
            $vcTargetsBase = Join-Path $vsPath "MSBuild\Microsoft\VC"
            if (Test-Path (Join-Path $vcTargetsBase "v180")) { $toolset = "v145" }
            elseif (Test-Path (Join-Path $vcTargetsBase "v170")) { $toolset = "v143" }
            elseif (Test-Path (Join-Path $vcTargetsBase "v160")) { $toolset = "v142" }

            Write-Host "`n[Optional] Building Legacy Native Attach Injector (Win32/x86, $Configuration, Toolset=$toolset)"
            & $msbuild (Join-Path $root "src\TerrariaModMenu.Bootstrapper\TerrariaModMenu.Bootstrapper.vcxproj") `
                /t:Build /p:Configuration=$Configuration /p:Platform=Win32 /p:PlatformToolset=$toolset /m /v:minimal
            if ($LASTEXITCODE -eq 0) {
                & $msbuild (Join-Path $root "src\TerrariaModMenu.Injector\TerrariaModMenu.Injector.vcxproj") `
                    /t:Build /p:Configuration=$Configuration /p:Platform=Win32 /p:PlatformToolset=$toolset /m /v:minimal
                if ($LASTEXITCODE -eq 0) { $builtNative = $true }
            }
        }
    }
    if (-not $builtNative) {
        Write-Host "`n[Info] Visual Studio C++ tools not detected - skipped optional legacy injector (TerraMMod.exe ready)."
    }
}

Write-Host "`n[3/3] Staging outputs into dist\"
$distDir    = Join-Path $root "dist"
$payloadDir = Join-Path $distDir "TerraMMod"
$binDir     = Join-Path $distDir "bin"
New-Item -ItemType Directory -Force -Path $payloadDir | Out-Null

$coreOut     = Join-Path $root "src\TerrariaModMenu.Core\bin\x86\$Configuration"
$coreDll     = Join-Path $coreOut "TerrariaModMenu.Core.dll"
$corePdb     = Join-Path $coreOut "TerrariaModMenu.Core.pdb"
$harmonyDll  = Join-Path $coreOut "0Harmony.dll"
$launcherExe = Join-Path $root "src\TerrariaModMenu.Launcher\bin\x86\$Configuration\TerraMMod.exe"

$runningTerraria = Get-Process -Name "Terraria" -ErrorAction SilentlyContinue
if ($runningTerraria) {
    Write-Warning "Terraria.exe (PID=$($runningTerraria.Id)) is running and may lock files. Close Terraria if staging fails."
}

Copy-Item $launcherExe $distDir -Force
Copy-Item $coreDll     $payloadDir -Force
if (Test-Path $harmonyDll) { Copy-Item $harmonyDll $payloadDir -Force }
if ($Configuration -eq "Debug" -and (Test-Path $corePdb)) { Copy-Item $corePdb $payloadDir -Force }

if ($builtNative) {
    New-Item -ItemType Directory -Force -Path $binDir | Out-Null
    $bootDll     = Join-Path $root "src\TerrariaModMenu.Bootstrapper\bin\$Configuration\x86\TerrariaModMenu.Bootstrapper.dll"
    $legacyExe   = Join-Path $root "src\TerrariaModMenu.Injector\bin\$Configuration\x86\TerrariaModMenu.exe"
    Copy-Item $legacyExe $distDir -Force
    Copy-Item $bootDll   $binDir  -Force
    Copy-Item $coreDll   $binDir  -Force
    if (Test-Path $harmonyDll) { Copy-Item $harmonyDll $binDir -Force }
}

if ($PackageZip) {
    $pkgTmp = Join-Path $env:TEMP ("TerraMMod_Pkg_" + [Guid]::NewGuid().ToString("N"))
    $pkgMod = Join-Path $pkgTmp "TerraMMod"
    New-Item -ItemType Directory -Force -Path $pkgMod | Out-Null
    Copy-Item $launcherExe $pkgTmp -Force
    Copy-Item $coreDll     $pkgMod -Force
    if (Test-Path $harmonyDll) { Copy-Item $harmonyDll $pkgMod -Force }
    $zipPath = Join-Path $distDir "TerraMMod-Portable.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path (Join-Path $pkgTmp "*") -DestinationPath $zipPath -Force
    Remove-Item $pkgTmp -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "`nPortable ZIP ready: $zipPath"
}

Write-Host "`nOutput ready in $distDir"
Get-ChildItem $distDir -Recurse -File | Format-Table FullName, Length -AutoSize
