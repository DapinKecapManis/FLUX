<#
.SYNOPSIS
  Builds the Windows installer Flux-<version>-win-Setup.exe (Flux's own, src/Flux.Setup) and, with -Portable, the
  portable zip, into -OutputDir.

.DESCRIPTION
  Without -PublishDir the app is published first (Release, self-contained, -p:FluxRelease=true) into
  publish/win-x64, together with the bundled
  small engines rhwp and 7-Zip and the Microsoft C++ runtime DLLs next to rhwp.exe and FLUX.exe
  (fetch-engines.ps1); the large engines are downloaded by the app (engines.json).

  Setup itself (src/Flux.Setup) is published as one self-contained, trimmed program (no .NET needed on the PC);
  build/tools/make-setup.cs appends the publish folder to it as an LZMA payload with a SHA-256 manifest, and the
  engines Setup offers from EngineDownloads. The portable zip adds flux.portable beside FLUX.exe; the installer
  payload does not include this marker.

.PARAMETER Runtime
  win-x64 (default) or win-arm64. The ARM64 build (Flux-<version>-win-arm64-Setup.exe and -Portable.zip) has an ARM64
  Setup, Explorer menu DLL, rhwp, 7-Zip and Unhwp library (fetch-engines.ps1 -Runtime win-arm64, which fails while
  the ARM64 rhwp and Unhwp builds are not pinned yet). They link the C runtime statically: no Microsoft C++ runtime
  DLLs are copied. With -PublishDir and -SetupProgram from an ARM64 build it signs and packs on an x64 PC too
  (build/sign-release.ps1); -CheckOnly runs the ARM64 Setup, so it needs Windows on ARM.

.PARAMETER CertificateThumbprint
  Signs the release (build/sign-windows.ps1): the programs in the publish folder that come unsigned, the Setup
  program (it becomes uninstall.exe) and, after the payload is appended, Setup.exe. The release workflow builds
  without it; build/sign-release.ps1 signs its output on a PC signed in to SimplySign.

.PARAMETER CheckOnly
  Builds Setup around a stub app (fast compression) and runs it in a sandbox: install, update and uninstall into a
  scratch folder with its own registry file, nothing on the PC is touched (CI).

.EXAMPLE
  pwsh build/build-installer.ps1
  pwsh build/build-installer.ps1 -Version 2.0.0 -Portable
  pwsh build/build-installer.ps1 -Version 2.0.0 -Portable -PublishDir app -SetupProgram Flux.Setup.exe -CertificateThumbprint <sha1>
  pwsh build/build-installer.ps1 -CheckOnly
#>
[CmdletBinding()]
param(
    # Defaults to <Version> in Directory.Build.props.
    [string]$Version,
    # A finished publish folder (FLUX.exe, engines\); skips publishing.
    [string]$PublishDir,
    # A finished Setup program (Flux.Setup.exe from an earlier run); skips publishing src/Flux.Setup.
    [string]$SetupProgram,
    [string]$OutputDir = (Join-Path $PSScriptRoot '..\Releases'),
    [switch]$Portable,
    [string]$CertificateThumbprint,
    [switch]$CheckOnly,
    [ValidateSet('win-x64', 'win-arm64')][string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$cache = Join-Path $PSScriptRoot '.cache'

function Invoke-Checked([string]$what, [scriptblock]$command) {
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$what failed with exit code $LASTEXITCODE" }
}

if (-not $Version) {
    $Version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$OutputDir = (Resolve-Path $OutputDir).Path

if ($CheckOnly) {
    # A stand-in app: Setup only needs files, FLUX.exe among them.
    $check = Join-Path $cache 'installer-check'
    Remove-Item $check -Recurse -Force -ErrorAction SilentlyContinue
    $PublishDir = Join-Path $check 'app'
    # Only the small rhwp and 7-Zip are bundled; the app downloads the others when the user picks them. The Microsoft
    # C++ runtime goes next to rhwp.exe and next to FLUX.exe (unhwp.dll imports VCRUNTIME140.dll), so neither needs
    # the Visual C++ Redistributable (#248). The ARM64 builds need none.
    $runtimeTo = @{}
    if ($Runtime -eq 'win-x64') { $runtimeTo = @{ RuntimeTo = $PublishDir } }
    & (Join-Path $PSScriptRoot 'fetch-engines.ps1') -Runtime $Runtime -Only rhwp, 7zip -Destination (Join-Path $PublishDir 'engines') @runtimeTo
}
elseif (-not $PublishDir) {
    $PublishDir = Join-Path $root "publish\$Runtime"
    Remove-Item $PublishDir -Recurse -Force -ErrorAction SilentlyContinue
    $native = @()
    if ($Runtime -eq 'win-arm64') {
        $natives = Join-Path $cache 'win-arm64-native'
        & (Join-Path $PSScriptRoot 'fetch-engines.ps1') -Runtime $Runtime -Only unhwp -Destination $natives
        $native = @("-p:UnhwpNativeLibrary=$(Join-Path $natives 'unhwp\unhwp.dll')")
    }
    Invoke-Checked 'dotnet publish' {
        dotnet publish (Join-Path $root 'src\Flux.App\Flux.App.csproj') -c Release -r $Runtime --self-contained true -m:1 `
            "-p:Version=$Version" -p:PublishReadyToRun=true -p:FluxRelease=true @native -o $PublishDir
    }
    Get-ChildItem $PublishDir -Filter 'lib*.pdb' | Remove-Item
    # rhwp and 7-Zip are bundled (the app downloads the other engines on demand), with the C++ runtime next to them.
    $runtimeTo = @{}
    if ($Runtime -eq 'win-x64') { $runtimeTo = @{ RuntimeTo = $PublishDir } }
    & (Join-Path $PSScriptRoot 'fetch-engines.ps1') -Runtime $Runtime -Only rhwp, 7zip -Destination (Join-Path $PublishDir 'engines') @runtimeTo
}
$PublishDir = (Resolve-Path $PublishDir).Path
if (-not (Test-Path (Join-Path $PublishDir 'FLUX.exe'))) { throw "FLUX.exe is missing in $PublishDir" }
if (-not $CheckOnly) {
    # Without them rhwp and unhwp fail on PCs without the Visual C++ Redistributable (#248). They go into the payload
    # and the portable zip; Setup checks again after unpacking (RuntimeCheck) on the user's PC.
    $required = if ($Runtime -eq 'win-x64') { 'vcruntime140.dll', 'engines\rhwp\msvcp140.dll', 'engines\rhwp\vcruntime140.dll' } else { @('unhwp.dll') }
    foreach ($dll in $required) {
        if (-not (Test-Path (Join-Path $PublishDir $dll))) { throw "$dll is missing in $PublishDir (see fetch-engines.ps1)" }
    }
    # A leftover from a run of the old installer or of Setup would make the zip an "installed" copy.
    foreach ($file in 'uninstall.exe', 'uninstall.json', 'unins000.exe') {
        if (Test-Path (Join-Path $PublishDir $file)) { throw "$file must not be in $PublishDir" }
    }
}

# Setup: one self-contained, trimmed program (src/Flux.Setup).
if (-not $SetupProgram) {
    $setupFolder = Join-Path $cache 'setup'
    Remove-Item $setupFolder -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-Checked 'dotnet publish (setup)' {
        dotnet publish (Join-Path $root 'src\Flux.Setup\Flux.Setup.csproj') -c Release -r $Runtime -p:FluxSetupPublish=true `
            "-p:Version=$Version" -o $setupFolder
    }
    $SetupProgram = Join-Path $setupFolder 'Flux.Setup.exe'
}
$SetupProgram = (Resolve-Path $SetupProgram).Path

# Signed before packing: the app's files are signed inside the payload, and the Setup program's signature carries
# over to the uninstaller (SetupPayload). Setup.exe itself is signed after the payload is appended.
$sign = if ($CertificateThumbprint -and -not $CheckOnly) { Join-Path $PSScriptRoot 'sign-windows.ps1' }
if ($sign) {
    & $sign -Path $PublishDir, $SetupProgram -CertificateThumbprint $CertificateThumbprint
}

# The x64 names are the ones Flux's updater looks for (-win-Setup.exe, -SHA256SUMS.txt). The ARM64 build writes its own
# sums file; a release adds those lines to the x64 one instead (sign-release.ps1).
$prefix = if ($Runtime -eq 'win-x64') { "Flux-$Version-win" } else { "Flux-$Version-$Runtime" }
$setupExe = Join-Path $OutputDir "$prefix-Setup.exe"
Write-Host "pack installer $Version"
$fast = @(if ($CheckOnly) { '--fast' })
Push-Location $root
try {
    Invoke-Checked 'make-setup' { dotnet run --no-cache build/tools/make-setup.cs -- $SetupProgram $PublishDir $Version $setupExe "--runtime=$Runtime" @fast }
}
finally {
    Pop-Location
}
if (-not (Test-Path $setupExe)) { throw "make-setup did not write $setupExe" }
if ($sign) {
    & $sign -Path $setupExe -CertificateThumbprint $CertificateThumbprint
}

if ($CheckOnly) {
    # Install, update and uninstall in a sandbox: a registry file and folders of its own, no administrator rights.
    $sandbox = Join-Path $check 'sandbox'
    function Invoke-Setup([string]$exe, [string[]]$arguments) {
        $process = Start-Process -FilePath $exe -ArgumentList ($arguments + @('/VERYSILENT', '/SUPPRESSMSGBOXES', "/SANDBOX=`"$sandbox`"")) -Wait -PassThru
        if ($process.ExitCode -ne 0) {
            Get-ChildItem (Join-Path $sandbox 'Temp') -Filter '*.log' -ErrorAction SilentlyContinue | ForEach-Object { Get-Content $_.FullName }
            throw "$(Split-Path $exe -Leaf) $arguments failed with exit code $($process.ExitCode)"
        }
    }
    $installed = Join-Path $sandbox 'Program Files\Flux'
    Invoke-Setup $setupExe @('/MERGETASKS=desktopicon')
    foreach ($file in 'FLUX.exe', 'engines\rhwp\rhwp.exe', 'uninstall.exe', 'uninstall.json') {
        if (-not (Test-Path (Join-Path $installed $file))) { throw "Setup did not install $file" }
    }
    $registry = Get-Content (Join-Path $sandbox 'registry.json') -Raw
    if ($registry -notmatch '6F1D3A72-9C4E-4B8A-A5E1-2D7F0B93C4E6\}_is1' -or $registry -notmatch 'uninstall\.exe') { throw 'Setup did not write the uninstall entry' }
    if (-not (Test-Path (Join-Path $sandbox 'Public\Desktop\Flux.lnk'))) { throw 'Setup did not create the desktop shortcut' }
    Invoke-Setup $setupExe @()
    Invoke-Setup (Join-Path $installed 'uninstall.exe') @()
    if (Test-Path $installed) { throw "The uninstaller left $installed" }
    if ((Get-Content (Join-Path $sandbox 'registry.json') -Raw) -match '_is1') { throw 'The uninstaller left the uninstall entry' }
    Write-Host "Setup installs, updates and uninstalls (sandbox: $sandbox)"
    return
}

$files = @($setupExe)
if ($Portable) {
    $zip = Join-Path $OutputDir "$prefix-Portable.zip"
    Remove-Item $zip -ErrorAction SilentlyContinue
    Write-Host "zip  $zip"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($PublishDir, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    # Add only to the archive: the publish folder also supplies Setup's installed payload.
    $archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Update)
    try {
        if (-not $archive.GetEntry('flux.portable')) { $null = $archive.CreateEntry('flux.portable') }
    }
    finally { $archive.Dispose() }
    $files += $zip
}

# Checksums for people who verify their download.
$sums = Join-Path $OutputDir $(if ($Runtime -eq 'win-x64') { "Flux-$Version-SHA256SUMS.txt" } else { "$prefix-SHA256SUMS.txt" })
$files | ForEach-Object { "$((Get-FileHash $_ -Algorithm SHA256).Hash.ToLowerInvariant())  $(Split-Path $_ -Leaf)" } |
    Set-Content $sums -Encoding ascii
Get-Item ($files + $sums) | Format-Table Name, Length
