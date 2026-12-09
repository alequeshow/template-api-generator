param(
    [Parameter(Mandatory = $false)]
    [string]$ReportPath = "TestResults\Coverage\Cobertura.xml",
    [Parameter(Mandatory = $false)]
    [double]$MinimumCoverage = 80,
    [Parameter(Mandatory = $false)]
    [switch]$ReportingMode,
    [Parameter(Mandatory = $false)]
    [string]$GitHubOutput
)

$ErrorActionPreference = "Stop"

function Write-ReportResult {
    param(
        [string]$Status,
        [double]$Coverage = -1,
        [string]$GitHubOutput
    )

    $coverageText = if ($Status -eq "valid") { $Coverage.ToString([System.Globalization.CultureInfo]::InvariantCulture) } else { "" }
    Write-Output ("Coverage status: {0}" -f $Status)
    if ($Status -eq "valid") {
        Write-Output ("Combined production line coverage: {0}% ({1}/{2} lines)" -f $Coverage.ToString([System.Globalization.CultureInfo]::InvariantCulture), $script:CoveredLines, $script:TotalLines)
    }
    if ($GitHubOutput) {
        Add-Content -LiteralPath $GitHubOutput -Value "coverage_status=$Status"
        Add-Content -LiteralPath $GitHubOutput -Value "coverage=$coverageText"
    }
}

if (-not (Test-Path -LiteralPath $ReportPath)) {
    if ($ReportingMode) {
        Write-ReportResult -Status "unavailable" -GitHubOutput $GitHubOutput
        exit 0
    }
    throw "Coverage report not found: $ReportPath"
}

try {
    [xml]$report = Get-Content -LiteralPath $ReportPath
}
catch {
    if ($ReportingMode) {
        Write-ReportResult -Status "invalid" -GitHubOutput $GitHubOutput
        exit 0
    }
    throw "Coverage report is unreadable: $ReportPath"
}

$expectedAssemblies = @("Template.Api", "Template.Application", "Template.Security")
try {
    $packages = @($report.coverage.packages.package | Where-Object {
        $_.name -in $expectedAssemblies
    })
}
catch {
    $packages = @()
}
$foundAssemblies = @($packages | ForEach-Object { $_.name } | Sort-Object -Unique)

if (($foundAssemblies -join ",") -ne (($expectedAssemblies | Sort-Object) -join ",")) {
    if ($ReportingMode) {
        Write-ReportResult -Status "invalid" -GitHubOutput $GitHubOutput
        exit 0
    }
    throw "Expected coverage for Template.Api, Template.Application, and Template.Security; found: $($foundAssemblies -join ', ')"
}

$lines = @($packages | ForEach-Object {
    $_.classes.class | ForEach-Object { $_.lines.line }
} | Where-Object { $null -ne $_ })
if ($lines.Count -eq 0) {
    if ($ReportingMode) {
        Write-ReportResult -Status "invalid" -GitHubOutput $GitHubOutput
        exit 0
    }
    throw "The coverage report contains no executable production lines."
}

$invalidHits = @($lines | Where-Object {
    $parsedHits = 0
    -not [long]::TryParse([string]$_.hits, [ref]$parsedHits)
})
if ($invalidHits.Count -gt 0) {
    if ($ReportingMode) {
        Write-ReportResult -Status "invalid" -GitHubOutput $GitHubOutput
        exit 0
    }
    throw "The coverage report contains a nonnumeric or out-of-range line hit count."
}

$coveredLines = @($lines | Where-Object { [long]$_.hits -gt 0 }).Count
$script:CoveredLines = $coveredLines
$script:TotalLines = $lines.Count
$coverage = 100 * $coveredLines / $lines.Count

if ($ReportingMode) {
    Write-ReportResult -Status "valid" -Coverage $coverage -GitHubOutput $GitHubOutput
    exit 0
}

Write-Output ("Combined production line coverage: {0:N1}% ({1}/{2} lines)" -f $coverage, $coveredLines, $lines.Count)

if ($coverage -lt $MinimumCoverage) {
    throw ("Coverage {0:N1}% is below the required {1:N1}%." -f $coverage, $MinimumCoverage)
}
