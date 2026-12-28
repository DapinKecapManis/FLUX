# Linux and macOS packages, built on Windows too: Releases\FLUX-<version>-<system>.tar.gz.
# They are unsigned; a .dmg can only be made on a Mac (build-portable.ps1).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$releases = New-Item -ItemType Directory -Force (Join-Path $root 'Releases')

foreach ($target in @(
    @{ Runtime = 'linux-x64'; Name = 'linux-x64' },
    @{ Runtime = 'osx-arm64'; Name = 'macos-arm64' },
    @{ Runtime = 'osx-x64'; Name = 'macos-intel' })) {
    Write-Host "===== $($target.Name) ====="
    $stage = Join-Path $root "publish\$($target.Name)"
    Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
    $mac = $target.Runtime.StartsWith('osx')
    $appDir = if ($mac) { Join-Path $stage 'FLUX.app\Contents\MacOS' } else { Join-Path $stage 'FLUX' }
    dotnet publish src\Flux.App\Flux.App.csproj -c Release -r $target.Runtime --self-contained true -m:1 -p:FluxRelease=true -p:DebugType=none -p:PublishReadyToRun=true -o $appDir
    if ($LASTEXITCODE -ne 0) { throw "Build $($target.Name) gagal" }
    try { & "$PSScriptRoot\fetch-portable-engines.ps1" -Runtime $target.Runtime -Destination (Join-Path $appDir 'engines') }
    catch { Write-Warning "Engine bawaan tidak ikut di $($target.Name): $_" }
    if ($mac) {
        $resources = New-Item -ItemType Directory -Force (Join-Path $stage 'FLUX.app\Contents\Resources')
        Copy-Item installer\macos\flux.icns $resources
        $short = ($version -split '-')[0]
        $plist = (Get-Content installer\macos\Info.plist -Raw -Encoding UTF8).Replace('__VERSION__', $short).Replace('__BUNDLE_VERSION__', $short)
        [IO.File]::WriteAllText((Join-Path $stage 'FLUX.app\Contents\Info.plist'), $plist)
    }
    Copy-Item LICENSE, THIRD-PARTY-NOTICES.md $stage
    $out = Join-Path $releases "FLUX-$version-$($target.Name).tar.gz"
    dotnet run --no-cache build\tools\make-tar.cs -- $stage $out
    if ($LASTEXITCODE -ne 0) { throw "Packing $($target.Name) gagal" }
    Write-Host "OK  $out"
}
