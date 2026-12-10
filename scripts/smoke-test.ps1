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

function Invoke-Compose {
    docker compose @project @args
    if ($LASTEXITCODE -ne 0) { throw "docker compose $args failed with exit code $LASTEXITCODE" }
}

function Start-Everything {
    Invoke-Compose up --build --exit-code-from loader
    $printed = Invoke-Compose logs --no-log-prefix loader
    if ($printed -notcontains $november) { throw "The loader did not print: $november" }
}

function Assert-Summary($expected) {
    Invoke-Compose up --detach --wait db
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
}
finally {
    docker compose @project down --volumes --rmi local
}
