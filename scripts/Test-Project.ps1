[CmdletBinding()]
param(
    [switch]$SkipDocker,
    [switch]$KeepContainersRunning
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$stackStartedForTest = $false
$failures = [System.Collections.Generic.List[string]]::new()

function Write-Step {
    param([string]$Message)
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Invoke-CheckedCommand {
    param(
        [string]$Name,
        [scriptblock]$Command
    )

    try {
        & $Command
        if ($LASTEXITCODE -ne $null -and $LASTEXITCODE -ne 0) {
            throw "$Name exited with code $LASTEXITCODE"
        }
        Write-Host "PASS - $Name" -ForegroundColor Green
    }
    catch {
        $failures.Add("$Name`: $($_.Exception.Message)")
        Write-Host "FAIL - $Name`: $($_.Exception.Message)" -ForegroundColor Red
    }
}

function Get-HttpStatus {
    param(
        [string]$Url,
        [string]$Method = "GET",
        [string]$Body = $null
    )

    try {
        $outputFile = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), "sy-http-status-$([guid]::NewGuid()).txt")
        $errorFile = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), "sy-http-error-$([guid]::NewGuid()).txt")
        $argumentString = "--silent --show-error --max-time 15 --output NUL --write-out `"%{http_code}`" --request $Method"
        if ($null -ne $Body) {
            $argumentString += " --header `"Content-Type: application/json`" --data `"$Body`""
        }
        $argumentString += " `"$Url`""

        $process = Start-Process -FilePath "curl.exe" -ArgumentList $argumentString -Wait -NoNewWindow -PassThru `
            -RedirectStandardOutput $outputFile -RedirectStandardError $errorFile

        $statusText = Get-Content -Path $outputFile -Raw -ErrorAction SilentlyContinue
        Remove-Item -Path $outputFile, $errorFile -Force -ErrorAction SilentlyContinue

        if ($process.ExitCode -ne 0 -and [string]::IsNullOrWhiteSpace($statusText)) {
            throw "curl.exe exited with code $($process.ExitCode)"
        }
        return [int]$statusText.Trim()
    }
    catch {
        throw
    }
}

Set-Location $repoRoot

Write-Step "Checking required tools"
$requiredTools = @("dotnet", "npm", "node")
if (-not $SkipDocker) {
    $requiredTools += "docker"
}

foreach ($tool in $requiredTools) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        $failures.Add("Missing required tool: $tool")
        Write-Host "FAIL - Missing required tool: $tool" -ForegroundColor Red
    }
    else {
        Write-Host "PASS - Found $tool" -ForegroundColor Green
    }
}

Write-Step "Backend restore, build, and tests"
Invoke-CheckedCommand "Backend restore" {
    dotnet restore "sy_api/sy_api.slnx" --source "https://api.nuget.org/v3/index.json"
}
Invoke-CheckedCommand "Backend build" {
    dotnet build "sy_api/sy_api.slnx" --no-restore
}
Invoke-CheckedCommand "Backend tests" {
    dotnet test "sy_api/Tests/Tests.csproj" --no-build --no-restore
}

Write-Step "Frontend install, lint, tests, and build"
$frontendDirectory = Join-Path $repoRoot "sy_website"
Push-Location $frontendDirectory
try {
    Invoke-CheckedCommand "Frontend clean install" {
        npm ci
    }
    Invoke-CheckedCommand "Frontend lint" {
        npm run lint
    }
    Invoke-CheckedCommand "Frontend tests" {
        npm test
    }
    Invoke-CheckedCommand "Frontend build" {
        npm run build
    }
}
finally {
    Pop-Location
}

if (-not $SkipDocker) {
    Write-Step "Docker Compose runtime smoke"

    try {
        docker info *> $null
        if ($LASTEXITCODE -ne 0) {
            throw "Docker daemon is not running"
        }

        Invoke-CheckedCommand "Docker Compose configuration" {
            docker compose config
        }

        Invoke-CheckedCommand "Docker Compose build and start" {
            docker compose up -d --build
            $script:stackStartedForTest = $true
        }

        if ($stackStartedForTest) {
            $healthy = $false
            for ($attempt = 1; $attempt -le 30; $attempt++) {
                try {
                    $status = Get-HttpStatus "http://127.0.0.1:8080/healthz"
                    if ($status -eq 200) {
                        $healthy = $true
                        break
                    }
                }
                catch {
                }
                Start-Sleep -Seconds 2
            }

            if ($healthy) {
                Write-Host "PASS - API health endpoint" -ForegroundColor Green
            }
            else {
                $failures.Add("API health endpoint did not become healthy")
                Write-Host "FAIL - API health endpoint" -ForegroundColor Red
            }

            $checks = @{
                "Website root" = "http://127.0.0.1:8080/"
                "Albums API" = "http://127.0.0.1:8080/api/albums"
                "Album SPA deep link" = "http://127.0.0.1:8080/albums/abc"
            }

            foreach ($check in $checks.GetEnumerator()) {
                try {
                    $status = Get-HttpStatus $check.Value
                    if ($status -eq 200) {
                        Write-Host "PASS - $($check.Key) (HTTP 200)" -ForegroundColor Green
                    }
                    else {
                        $failures.Add("$($check.Key) returned HTTP $status")
                        Write-Host "FAIL - $($check.Key) (HTTP $status)" -ForegroundColor Red
                    }
                }
                catch {
                    $failures.Add("$($check.Key): $($_.Exception.Message)")
                    Write-Host "FAIL - $($check.Key): $($_.Exception.Message)" -ForegroundColor Red
                }
            }

            try {
                $status = Get-HttpStatus "http://127.0.0.1:8080/api/telegram/webhook" "POST" "{}"
                if ($status -eq 401) {
                    Write-Host "PASS - Telegram webhook rejects missing secret (HTTP 401)" -ForegroundColor Green
                }
                else {
                    $failures.Add("Telegram webhook missing-secret check returned HTTP $status")
                    Write-Host "FAIL - Telegram webhook missing-secret check (HTTP $status)" -ForegroundColor Red
                }
            }
            catch {
                $failures.Add("Telegram webhook smoke check: $($_.Exception.Message)")
                Write-Host "FAIL - Telegram webhook smoke check: $($_.Exception.Message)" -ForegroundColor Red
            }
        }
    }
    catch {
        $failures.Add("Docker runtime smoke: $($_.Exception.Message)")
        Write-Host "FAIL - Docker runtime smoke: $($_.Exception.Message)" -ForegroundColor Red
    }
}

if ($stackStartedForTest -and -not $KeepContainersRunning) {
    Write-Step "Stopping test containers"
    try {
        docker compose down
        Write-Host "PASS - Docker Compose stopped" -ForegroundColor Green
    }
    catch {
        $failures.Add("Stopping Docker Compose: $($_.Exception.Message)")
        Write-Host "FAIL - Stopping Docker Compose: $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Step "Test summary"
if ($failures.Count -eq 0) {
    Write-Host "PASS - Project test completed successfully" -ForegroundColor Green
    exit 0
}

Write-Host "FAIL - $($failures.Count) check(s) failed:" -ForegroundColor Red
foreach ($failure in $failures) {
    Write-Host "  - $failure" -ForegroundColor Red
}
exit 1
