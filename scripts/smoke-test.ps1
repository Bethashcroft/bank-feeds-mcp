param([string] $SavePageTo)

$ErrorActionPreference = "Stop"

$address = "http://127.0.0.1:5080"
$project = @("--file", "$PSScriptRoot/../docker-compose.yml", "--project-name", "bank-feeds-smoke-test")
$summary = @"
select concat_ws(', ',
    (select count(*) from transactions) || ' transactions',
    (select count(*) from quarantined_rows) || ' quarantined',
    (select count(*) from imports where status = 'loaded') || ' files loaded',
    (select count(*) from imports where status = 'skipped') || ' files skipped',
    (select 'late sale on ' || booked_on from transactions where booked_at = '2026-03-31T23:30:00Z'))
"@

$november = "30 Nov 2026      36,444.91     13,637.76     27,085.91     22,996.76"
$lastQuarter = "2026-07-01 to 2026-09-30: 37397.12 to 41639.29"
$latestMonth = "2026-11-01: 22996.76"
$shownOnPage = @(
    "Three things worth a closer look in November 2026",
    "31 Aug 2026: 1 row was held back from larkspur-current/2026-08.csv.",
    "November 2026</th><td>\S+36,444.91</td><td>\S+13,637.76</td><td>\S+27,085.91</td><td>\S+22,996.76</td>",
    "62 payments, biggest first",
    "20/03/2026,CASH DEPOSIT,N/A,"
)

function Invoke-Compose {
    docker compose @project @args
    if ($LASTEXITCODE -ne 0) { throw "docker compose $args failed with exit code $LASTEXITCODE" }
}

function Start-Everything {
    Invoke-Compose up --build --detach --wait mcp
    $printed = Invoke-Compose logs --no-log-prefix loader
    if ($printed -notcontains $november) { throw "The loader did not print: $november" }
}

function Invoke-Tool($name, $arguments) {
    $body = @{ jsonrpc = "2.0"; id = 1; method = "tools/call"; params = @{ name = $name; arguments = $arguments } } | ConvertTo-Json -Depth 5
    $headers = @{ Accept = "application/json, text/event-stream" }
    $response = Invoke-WebRequest -Uri "$address/mcp" -Method Post -ContentType "application/json" -Headers $headers -Body $body -UseBasicParsing
    $json = $response.Content -split "`n" | Where-Object { $_ -match "^data: |^\{" } | Select-Object -Last 1
    return ($json -replace "^data: ", "" | ConvertFrom-Json).result.structuredContent
}

function Assert-LastQuarter {
    $quarter = (Invoke-Tool "get_definitions" @{}).dates.lastQuarter
    $cash = (Invoke-Tool "get_cash_flow" @{ from = $quarter.from.Substring(0, 7); to = $quarter.to.Substring(0, 7) }).total
    $actual = "$($quarter.from) to $($quarter.to): $($cash.opening) to $($cash.closing)"
    if ($actual -ne $lastQuarter) { throw "Expected: $lastQuarter. Actual: $actual." }
    Write-Host "As expected from the MCP server: $actual"
}

function Read-PageInChrome {
    $chrome = Get-Command "google-chrome", "$env:ProgramFiles/Google/Chrome/Application/chrome.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $chrome) { throw "Install Google Chrome to check the page." }
    $browserFolder = Join-Path ([IO.Path]::GetTempPath()) "bank-feeds-page-$(New-Guid)"
    return & $chrome.Source --headless=new --no-sandbox --disable-gpu "--user-data-dir=$browserFolder" --virtual-time-budget=20000 --dump-dom "$address/" | Out-String
}

function Assert-Page {
    $page = Read-PageInChrome
    foreach ($text in $shownOnPage) {
        if ($page -notmatch $text) { throw "The page does not show: $text" }
    }
    $latest = (Invoke-RestMethod -Uri "$address/figures.json" -UseBasicParsing).months[-1]
    $actual = "$($latest.month): $($latest.cash.total.closing)"
    if ($actual -ne $latestMonth) { throw "Expected on the page: $latestMonth. Actual: $actual." }
    Write-Host "As expected on the page: $actual"
}

function Save-Page($folder) {
    New-Item -ItemType Directory -Force $folder | Out-Null
    Copy-Item "$PSScriptRoot/../src/BankFeeds.Mcp/wwwroot/*" $folder -Recurse -Force
    Invoke-WebRequest -Uri "$address/figures.json" -OutFile "$folder/figures.json" -UseBasicParsing
    Write-Host "Saved the page to $folder"
}

function Assert-Summary($expected) {
    $actual = Invoke-Compose exec --no-TTY db psql --username bankfeeds --dbname bankfeeds --tuples-only --no-align --command $summary
    if ($actual -ne $expected) { throw "Expected: $expected. Actual: $actual." }
    Write-Host "As expected: $actual"
}

try {
    Invoke-Compose down --volumes
    Start-Everything
    Assert-Summary "736 transactions, 11 quarantined, 36 files loaded, 1 files skipped, late sale on 2026-04-01"
    Invoke-Compose down
    Start-Everything
    Assert-Summary "736 transactions, 11 quarantined, 36 files loaded, 38 files skipped, late sale on 2026-04-01"
    Assert-LastQuarter
    Assert-Page
    if ($SavePageTo) { Save-Page $SavePageTo }
}
finally {
    docker compose @project down --volumes --rmi local
}
