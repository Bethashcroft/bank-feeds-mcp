$ErrorActionPreference = "Stop"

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
    $response = Invoke-WebRequest -Uri "http://127.0.0.1:5080/mcp" -Method Post -ContentType "application/json" -Headers $headers -Body $body -UseBasicParsing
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
}
finally {
    docker compose @project down --volumes --rmi local
}
