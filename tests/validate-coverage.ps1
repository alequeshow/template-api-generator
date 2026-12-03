param(
    [Parameter(Mandatory = $false)]
    [string]$ReportPath = "TestResults\Coverage\Cobertura.xml",
    [Parameter(Mandatory = $false)]
    [double]$MinimumCoverage = 80
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $ReportPath)) {
    throw "Coverage report not found: $ReportPath"
}

[xml]$report = Get-Content -LiteralPath $ReportPath
$expectedAssemblies = @("Template.Api", "Template.Application", "Template.Security")
$packages = @($report.coverage.packages.package | Where-Object {
    $_.name -in $expectedAssemblies
})
$foundAssemblies = @($packages | ForEach-Object { $_.name } | Sort-Object -Unique)

if (($foundAssemblies -join ",") -ne (($expectedAssemblies | Sort-Object) -join ",")) {
    throw "Expected coverage for Template.Api, Template.Application, and Template.Security; found: $($foundAssemblies -join ', ')"
}

$lines = @($packages | ForEach-Object {
    $_.classes.class | ForEach-Object { $_.lines.line }
})
if ($lines.Count -eq 0) {
    throw "The coverage report contains no executable production lines."
}

$coveredLines = @($lines | Where-Object { [int]$_.hits -gt 0 }).Count
$coverage = 100 * $coveredLines / $lines.Count
Write-Output ("Combined production line coverage: {0:N1}% ({1}/{2} lines)" -f $coverage, $coveredLines, $lines.Count)

if ($coverage -lt $MinimumCoverage) {
    throw ("Coverage {0:N1}% is below the required {1:N1}%." -f $coverage, $MinimumCoverage)
}
