param(
    [string]$GameDir = $env:CLOVERPIT_DIR
)

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    $GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\CloverPit'
}

dotnet run --project (Join-Path $PSScriptRoot 'CloverMod.Tests.csproj') `
    -c Release `
    -p:GameDir="$GameDir"
exit $LASTEXITCODE
