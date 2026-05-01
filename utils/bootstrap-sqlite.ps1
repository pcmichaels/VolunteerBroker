param(
    [string]$Project = "src/VolunteerBroker.DbBootstrap/VolunteerBroker.DbBootstrap.csproj"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Path $PSScriptRoot -Parent
Push-Location $repoRoot
try {
    dotnet run --project $Project --configuration Debug
}
finally {
    Pop-Location
}
