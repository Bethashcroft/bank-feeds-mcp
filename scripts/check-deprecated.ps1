$json = dotnet package list --deprecated --include-transitive --format json
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$report = $json | Out-String | ConvertFrom-Json
$found = @($report.projects.frameworks | ForEach-Object { $_.topLevelPackages; $_.transitivePackages } | Where-Object { $_ })
if ($found.Count -gt 0) { $found | ForEach-Object { Write-Host "Deprecated: $($_.id) $($_.resolvedVersion)" }; exit 1 }
Write-Host "No deprecated packages"
