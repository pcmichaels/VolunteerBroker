param(
    [switch]$NoOpenBrowser,
    [int]$ApiStartupTimeoutSeconds = 420,
    [int]$WebStartupTimeoutSeconds = 480
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Test-CommandExists {
    param([Parameter(Mandatory = $true)][string]$CommandName)
    return $null -ne (Get-Command -Name $CommandName -ErrorAction SilentlyContinue)
}

function Resolve-DockerCli {
    if (Test-CommandExists -CommandName "docker") {
        return "docker"
    }

    $commonDockerCliPath = "C:\Program Files\Docker\Docker\resources\bin\docker.exe"
    if (Test-Path -Path $commonDockerCliPath -PathType Leaf) {
        $dockerDir = Split-Path -Path $commonDockerCliPath -Parent
        $env:Path = "$dockerDir;$env:Path"
        return $commonDockerCliPath
    }

    return $null
}

function Test-DockerEngineRunning {
    param([Parameter(Mandatory = $true)][string]$DockerCli)

    try {
        & $DockerCli info | Out-Null
        return $true
    }
    catch {
        return $false
    }
}

function Wait-ForHttpReady {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$Url,
        [int]$TimeoutSeconds = 120
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5
            if ($response.StatusCode -ge 200 -and $response.StatusCode -lt 500) {
                Write-Host "$Name is ready at $Url"
                return
            }
        }
        catch {
            Start-Sleep -Seconds 2
            continue
        }

        Start-Sleep -Seconds 2
    }

    throw "Timed out waiting for $Name at $Url"
}

function Show-ComposeDiagnostics {
    param(
        [Parameter(Mandatory = $true)][string]$ComposeFilePath,
        [Parameter(Mandatory = $true)][string]$ComposeProjectName
    )

    Write-Host ""
    Write-Host "Compose service status:" -ForegroundColor Yellow
    docker compose -f $ComposeFilePath -p $ComposeProjectName ps | Out-Host

    Write-Host ""
    Write-Host "Recent API logs:" -ForegroundColor Yellow
    docker compose -f $ComposeFilePath -p $ComposeProjectName logs --tail 120 api | Out-Host

    Write-Host ""
    Write-Host "Recent web logs:" -ForegroundColor Yellow
    docker compose -f $ComposeFilePath -p $ComposeProjectName logs --tail 120 web | Out-Host
}

$dockerCli = Resolve-DockerCli
if ($null -eq $dockerCli) {
    Write-Host "Docker is required but was not found in PATH (or common Docker Desktop install path)." -ForegroundColor Red
    exit 1
}

if (-not (Test-DockerEngineRunning -DockerCli $dockerCli)) {
    Write-Host "Docker CLI was found, but Docker Engine is not running. Start Docker Desktop and retry." -ForegroundColor Red
    exit 1
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$apiProjectPath = Join-Path $repoRoot "src/VolunteerBroker.Api"
$webProjectPath = Join-Path $repoRoot "src/web"
$dbDirPath = Join-Path $repoRoot "data/db"
$dbFilePath = Join-Path $dbDirPath "volunteer-broker.dev.db"
$composeFilePath = Join-Path $repoRoot ".docker-compose.dev.generated.yml"
$composeProjectName = "volunteerbroker-dev"

if (-not (Test-Path -Path $apiProjectPath -PathType Container)) {
    throw "API project directory not found: $apiProjectPath"
}

if (-not (Test-Path -Path $webProjectPath -PathType Container)) {
    throw "Web project directory not found: $webProjectPath"
}

New-Item -Path $dbDirPath -ItemType Directory -Force | Out-Null
if (-not (Test-Path -Path $dbFilePath -PathType Leaf)) {
    New-Item -Path $dbFilePath -ItemType File -Force | Out-Null
}

Write-Host "Database path prepared at $dbFilePath"
Write-Host "Running clean Docker rebuild and startup..."

$composeYaml = @"
services:
  api:
    image: mcr.microsoft.com/dotnet/sdk:10.0
    working_dir: /workspace
    command: >
      bash -lc "dotnet restore VolunteerBroker.sln &&
      dotnet build VolunteerBroker.sln --no-restore &&
      dotnet run --project src/VolunteerBroker.Api --launch-profile http --no-build --urls=http://0.0.0.0:5085"
    volumes:
      - ./:/workspace
      - ./data/db:/workspace/data/db
    ports:
      - "5085:5085"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - Sqlite__ConnectionString=Data Source=/workspace/data/db/volunteer-broker.dev.db
      - Sqlite__MigrationsPath=/workspace/data/sqlite/migrations

  web:
    image: node:lts
    working_dir: /workspace/src/web
    command: >
      sh -lc "npm ci &&
      npm run dev -- --host 0.0.0.0 --port 5173"
    environment:
      - VITE_API_BASE_URL=http://localhost:5085
    volumes:
      - ./:/workspace
    ports:
      - "5173:5173"
    depends_on:
      - api
"@

Set-Content -Path $composeFilePath -Value $composeYaml -Encoding UTF8

Push-Location $repoRoot
try {
    docker compose -f $composeFilePath -p $composeProjectName down --volumes --remove-orphans | Out-Host
    docker compose -f $composeFilePath -p $composeProjectName up --build --force-recreate -d | Out-Host

    Write-Host "Waiting for API health endpoint..."
    try {
        Wait-ForHttpReady -Name "API" -Url "http://localhost:5085/health" -TimeoutSeconds $ApiStartupTimeoutSeconds
    }
    catch {
        Show-ComposeDiagnostics -ComposeFilePath $composeFilePath -ComposeProjectName $composeProjectName
        throw
    }

    Write-Host "Waiting for web app..."
    try {
        Wait-ForHttpReady -Name "Web app" -Url "http://localhost:5173" -TimeoutSeconds $WebStartupTimeoutSeconds
    }
    catch {
        Show-ComposeDiagnostics -ComposeFilePath $composeFilePath -ComposeProjectName $composeProjectName
        throw
    }

    if (-not $NoOpenBrowser) {
        Start-Process "http://localhost:5173"
    }

    Write-Host ""
    Write-Host "Volunteer Broker is running in Docker."
    Write-Host "Web: http://localhost:5173"
    Write-Host "API: http://localhost:5085"
    Write-Host ""
    Write-Host "Follow logs:"
    Write-Host "  docker compose -f `"$composeFilePath`" -p $composeProjectName logs -f"
    Write-Host ""
    Write-Host "Stop services:"
    Write-Host "  docker compose -f `"$composeFilePath`" -p $composeProjectName down --volumes"
}
finally {
    Pop-Location
}
