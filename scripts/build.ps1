param(
    [switch]$Package,
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$Rest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\VanguardPark\VanguardPark.csproj'
$dist = Join-Path $root 'dist'
$run = $Rest -contains '--run'

function Find-Dotnet {
    $local = Join-Path $root '.dotnet\dotnet.exe'
    if (Test-Path $local) { return $local }
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) {
        $sdks = & $cmd.Source --list-sdks 2>$null
        if ($sdks -match '^(8|9|10)\.') { return $cmd.Source }
    }
    return $null
}

$dotnet = Find-Dotnet
if (-not $dotnet) {
    Write-Host 'Installing the .NET 8 SDK for this user into .dotnet\ ...'
    $installer = Join-Path $env:TEMP 'dotnet-install.ps1'
    Invoke-WebRequest 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installer -UseBasicParsing
    & $installer -Channel 8.0 -InstallDir (Join-Path $root '.dotnet') -NoPath
    $dotnet = Join-Path $root '.dotnet\dotnet.exe'
    if (-not (Test-Path $dotnet)) { throw 'The .NET SDK install did not produce dotnet.exe.' }
}
& $dotnet --version

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
& $dotnet publish $project -c Release -o $dist
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

$exe = Join-Path $dist 'vanguard-park.exe'
if (-not (Test-Path $exe)) { throw 'vanguard-park.exe was not produced.' }
Get-ChildItem $dist -Filter *.pdb | Remove-Item -Force
Write-Host "Built $exe"

if ($Package) {
    $zip = Join-Path $dist 'vanguard-park-win-x64.zip'
    Compress-Archive -Path $exe -DestinationPath $zip -Force
    $hash = (Get-FileHash $exe -Algorithm SHA256).Hash
    "$hash  vanguard-park.exe" | Set-Content (Join-Path $dist 'SHA256SUMS.txt') -Encoding ascii
    Write-Host "Packaged $zip"
}

if ($run) { Start-Process $exe }
