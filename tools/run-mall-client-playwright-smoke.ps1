[CmdletBinding()]
param(
    [string]$ClientUrl = $(if ($env:MALL_CLIENT_URL) { $env:MALL_CLIENT_URL } else { "http://localhost:5136/" }),
    [string]$ApiUrl = $(if ($env:MALL_API_URL) { $env:MALL_API_URL } else { "http://localhost:5025/" }),
    [switch]$SkipBuild,
    [switch]$SkipServerStart,
    [switch]$InstallBrowsers,
    [switch]$Headed,
    [int]$SlowMoMs = 0,
    [int]$PauseAfterMs = 0,
    [string]$Channel = $(if ($env:MALL_PLAYWRIGHT_CHANNEL) { $env:MALL_PLAYWRIGHT_CHANNEL } else { "msedge" }),
    [string]$ClientLaunchProfile,
    [string]$ApiLaunchProfile
)

$ErrorActionPreference = "Stop"

function Normalize-Url([string]$url) {
    if ([string]::IsNullOrWhiteSpace($url)) { throw "URL is empty." }
    if (-not $url.EndsWith("/")) { $url += "/" }
    return $url
}

function Wait-Port([int]$port, [int]$timeoutSec = 60) {
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        try {
            $client = New-Object System.Net.Sockets.TcpClient
            $iar = $client.BeginConnect("127.0.0.1", $port, $null, $null)
            if ($iar.AsyncWaitHandle.WaitOne(250)) {
                $client.EndConnect($iar)
                $client.Dispose()
                return
            }
            $client.Dispose()
        } catch {
            # ignore
        }
        Start-Sleep -Milliseconds 250
    }
    throw "Timed out waiting for port $port to open."
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $repoRoot

$ClientUrl = Normalize-Url $ClientUrl
$ApiUrl = Normalize-Url $ApiUrl

$clientUri = [Uri]$ClientUrl
$apiUri = [Uri]$ApiUrl

if (-not $ClientLaunchProfile) {
    $ClientLaunchProfile = $(if ($clientUri.Scheme -eq "https") { "https" } else { "http" })
}
if (-not $ApiLaunchProfile) {
    $ApiLaunchProfile = $(if ($apiUri.Scheme -eq "https") { "https" } else { "http" })
}

if (-not $SkipBuild) {
    dotnet build .\Mall.sln -v minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet build Mall.sln failed with exit code $LASTEXITCODE" }
    dotnet build .\Mall.PlaywrightTests\Mall.PlaywrightTests.csproj -v minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet build Mall.PlaywrightTests failed with exit code $LASTEXITCODE" }
}

$playwrightScript = Join-Path $repoRoot "Mall.PlaywrightTests\bin\Debug\net9.0\playwright.ps1"
if ($InstallBrowsers) {
    if (-not (Test-Path $playwrightScript)) {
        throw "Playwright install script not found at: $playwrightScript. Run build once to generate it."
    }

    powershell -ExecutionPolicy Bypass -File $playwrightScript install
    if ($LASTEXITCODE -ne 0) { throw "Playwright browser install failed with exit code $LASTEXITCODE" }
}

$apiProcess = $null
$clientProcess = $null

try {
    if (-not $SkipServerStart) {
        if (-not (Test-NetConnection -ComputerName "127.0.0.1" -Port $apiUri.Port -InformationLevel Quiet)) {
            $apiProcess = Start-Process -FilePath "dotnet" `
                -ArgumentList @("run", "--project", ".\\Mall.Api", "--no-build", "--no-restore", "--launch-profile", $ApiLaunchProfile) `
                -WorkingDirectory $repoRoot `
                -NoNewWindow -PassThru
            Wait-Port -port $apiUri.Port -timeoutSec 90
        }

        if (-not (Test-NetConnection -ComputerName "127.0.0.1" -Port $clientUri.Port -InformationLevel Quiet)) {
            $clientProcess = Start-Process -FilePath "dotnet" `
                -ArgumentList @("run", "--project", ".\\Mall.Client", "--no-build", "--no-restore", "--launch-profile", $ClientLaunchProfile) `
                -WorkingDirectory $repoRoot `
                -NoNewWindow -PassThru
            Wait-Port -port $clientUri.Port -timeoutSec 90
        }
    }

    $env:MALL_CLIENT_URL = $ClientUrl
    $env:MALL_API_URL = $ApiUrl
    $env:MALL_PLAYWRIGHT_CHANNEL = $Channel

    if ($Headed) {
        $env:MALL_PLAYWRIGHT_HEADLESS = "false"
    } else {
        $env:MALL_PLAYWRIGHT_HEADLESS = "true"
    }

    if ($SlowMoMs -gt 0) {
        $env:MALL_PLAYWRIGHT_SLOWMO_MS = "$SlowMoMs"
    } else {
        Remove-Item Env:\MALL_PLAYWRIGHT_SLOWMO_MS -ErrorAction SilentlyContinue
    }

    if ($PauseAfterMs -gt 0) {
        $env:MALL_PLAYWRIGHT_PAUSE_AFTER_MS = "$PauseAfterMs"
    } else {
        Remove-Item Env:\MALL_PLAYWRIGHT_PAUSE_AFTER_MS -ErrorAction SilentlyContinue
    }

    dotnet test .\Mall.PlaywrightTests\Mall.PlaywrightTests.csproj -v minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed with exit code $LASTEXITCODE" }
}
finally {
    if ($clientProcess) {
        try { Stop-Process -Id $clientProcess.Id -Force -ErrorAction SilentlyContinue } catch {}
    }
    if ($apiProcess) {
        try { Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue } catch {}
    }
}
