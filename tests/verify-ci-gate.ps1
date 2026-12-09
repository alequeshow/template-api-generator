$ErrorActionPreference = "Stop"

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$tempDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ("ci-gate-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempDirectory | Out-Null

function Write-CoberturaReport {
    param(
        [string]$Path,
        [int]$TotalLines,
        [int]$CoveredLines
    )

    $lines = for ($i = 1; $i -le $TotalLines; $i++) {
        $hits = if ($i -le $CoveredLines) { 1 } else { 0 }
        "          <line number=`"$i`" hits=`"$hits`" />"
    }

    $content = @"
<?xml version="1.0" encoding="utf-8"?>
<coverage>
  <packages>
    <package name="Template.Api">
      <classes>
        <class name="Template.Api.Sample">
          <lines>
$($lines -join "`n")
          </lines>
        </class>
      </classes>
    </package>
    <package name="Template.Application">
      <classes />
    </package>
    <package name="Template.Security">
      <classes />
    </package>
  </packages>
</coverage>
"@
    Set-Content -LiteralPath $Path -Value $content -Encoding UTF8
}

function Test-ReportingResult {
    param(
        [string]$Name,
        [string]$ReportPath,
        [string]$ExpectedStatus,
        [string]$ExpectedCoverage
    )

    $outputPath = Join-Path $tempDirectory "$Name.output"
    Set-Content -LiteralPath $outputPath -Value "" -Encoding UTF8
    & "$PSScriptRoot\validate-coverage.ps1" -ReportPath $ReportPath -ReportingMode -GitHubOutput $outputPath
    if ($LASTEXITCODE -ne 0) {
        throw "$Name reporting mode exited with code $LASTEXITCODE."
    }

    $values = @{}
    Get-Content -LiteralPath $outputPath | ForEach-Object {
        if ($_ -match "^([^=]+)=(.*)$") {
            $values[$Matches[1]] = $Matches[2]
        }
    }
    if ($values.coverage_status -ne $ExpectedStatus) {
        throw "${Name}: expected status ${ExpectedStatus}, got $($values.coverage_status)."
    }
    if ($ExpectedCoverage -ne "*" -and $values.coverage -ne $ExpectedCoverage) {
        throw "${Name}: expected coverage ${ExpectedCoverage}, got $($values.coverage)."
    }
    Write-Output "PASS $Name"
}

function Test-GateResult {
    param(
        [string]$Name,
        [hashtable]$Overrides,
        [int]$ExpectedExitCode,
        [string[]]$ExpectedRows
    )

    $settings = @{
        CHANGES_RESULT = "success"
        FRONTEND_SELECTED = "true"
        BACKEND_SELECTED = "true"
        FRONTEND_RESULT = "success"
        BACKEND_RESULT = "success"
        FRONTEND_BUILD = "success"
        BACKEND_BUILD = "success"
        FRONTEND_TEST = "success"
        BACKEND_TEST = "success"
        FRONTEND_COVERAGE_STATUS = "valid"
        BACKEND_COVERAGE_STATUS = "valid"
        FRONTEND_COVERAGE = "80"
        BACKEND_COVERAGE = "91.29955947136564"
    }
    foreach ($key in $Overrides.Keys) {
        $settings[$key] = $Overrides[$key]
    }
    foreach ($key in $settings.Keys) {
        [Environment]::SetEnvironmentVariable($key, $settings[$key])
    }

    $summaryPath = Join-Path $tempDirectory "$Name.summary"
    $env:GITHUB_STEP_SUMMARY = $summaryPath.Replace('\', '/')
    $output = (& bash --noprofile --norc -e -o pipefail $gateScriptPath 2>&1 | Out-String)
    $exitCode = $LASTEXITCODE
    $summary = (Get-Content -LiteralPath $summaryPath -Raw) -replace '[ \t]*\|[ \t]*', ' | '
    if ($exitCode -ne $ExpectedExitCode) {
        throw "${Name}: expected gate exit code $ExpectedExitCode, got $exitCode. Output: $output"
    }
    foreach ($row in $ExpectedRows) {
        if (-not $output.Contains($row) -or -not $summary.Contains($row)) {
            throw "${Name}: missing row '$row' in gate output or summary."
        }
    }
    if ($ExpectedExitCode -ne 0 -and $output.Contains("All selected application checks and coverage thresholds passed.")) {
        throw "${Name}: failed gate reported success."
    }
    Write-Output "PASS gate $Name"
}

try {
    $missing = Join-Path $tempDirectory "missing.xml"
    Test-ReportingResult -Name "missing" -ReportPath $missing -ExpectedStatus "unavailable" -ExpectedCoverage ""

    $malformed = Join-Path $tempDirectory "malformed.xml"
    Set-Content -LiteralPath $malformed -Value "<coverage>" -Encoding UTF8
    Test-ReportingResult -Name "malformed" -ReportPath $malformed -ExpectedStatus "invalid" -ExpectedCoverage ""

    $malformedHits = Join-Path $tempDirectory "malformed-hits.xml"
    Write-CoberturaReport -Path $malformedHits -TotalLines 1 -CoveredLines 1
    $malformedHitsContent = (Get-Content -LiteralPath $malformedHits -Raw).Replace('hits="1"', 'hits="not-a-number"')
    Set-Content -LiteralPath $malformedHits -Value $malformedHitsContent -Encoding UTF8
    Test-ReportingResult -Name "malformed-hits" -ReportPath $malformedHits -ExpectedStatus "invalid" -ExpectedCoverage ""

    $below = Join-Path $tempDirectory "below.xml"
    Write-CoberturaReport -Path $below -TotalLines 100 -CoveredLines 79
    Test-ReportingResult -Name "below-80" -ReportPath $below -ExpectedStatus "valid" -ExpectedCoverage "*"

    $at = Join-Path $tempDirectory "at.xml"
    Write-CoberturaReport -Path $at -TotalLines 100 -CoveredLines 80
    Test-ReportingResult -Name "exactly-80" -ReportPath $at -ExpectedStatus "valid" -ExpectedCoverage "*"

    $above = Join-Path $tempDirectory "above.xml"
    Write-CoberturaReport -Path $above -TotalLines 100 -CoveredLines 81
    Test-ReportingResult -Name "above-80" -ReportPath $above -ExpectedStatus "valid" -ExpectedCoverage "*"

    $nearBoundary = Join-Path $tempDirectory "near-boundary.xml"
    Write-CoberturaReport -Path $nearBoundary -TotalLines 1001 -CoveredLines 801
    Test-ReportingResult -Name "near-boundary" -ReportPath $nearBoundary -ExpectedStatus "valid" -ExpectedCoverage "*"

    $workflowPath = Join-Path $repositoryRoot ".github\workflows\ci.yml"
    $workflow = Get-Content -LiteralPath $workflowPath -Raw
    $gateMatch = [regex]::Match($workflow, '(?ms)^      - name: Enforce selected application coverage\r?\n.*?^        run: \|\r?\n(?<script>(?:^          .*(?:\r?\n|$)|^\s*\r?\n)+)')
    if (-not $gateMatch.Success) {
        throw "Could not extract the CI gate script from ci.yml."
    }
    $gateScriptPath = Join-Path $tempDirectory "ci-gate.sh"
    $gateScript = [regex]::Replace($gateMatch.Groups["script"].Value, '(?m)^ {10}', '')
    $gateScript = $gateScript.Replace('/tmp/ci-gate-table', (Join-Path $tempDirectory "ci-gate-table").Replace('\', '/'))
    [System.IO.File]::WriteAllText($gateScriptPath, $gateScript.Replace("`r`n", "`n"), [System.Text.UTF8Encoding]::new($false))

    $frontendLowRow = "Frontend | selected | success | 43.4733257661748% | Below 80%"
    $backendPassRow = "Backend | selected | success | 91.29955947136564% | At/above 80%"
    Test-GateResult -Name "frontend-below-threshold" -Overrides @{ FRONTEND_COVERAGE = "43.4733257661748" } -ExpectedExitCode 1 -ExpectedRows @($frontendLowRow, $backendPassRow)
    Test-GateResult -Name "backend-below-threshold" -Overrides @{ BACKEND_COVERAGE = "79.999" } -ExpectedExitCode 1 -ExpectedRows @("Frontend | selected | success | 80% | At/above 80%", "Backend | selected | success | 79.999% | Below 80%")
    Test-GateResult -Name "at-and-above-threshold" -Overrides @{} -ExpectedExitCode 0 -ExpectedRows @("Frontend | selected | success | 80% | At/above 80%", $backendPassRow)
    Test-GateResult -Name "missing-coverage" -Overrides @{ FRONTEND_COVERAGE_STATUS = "unavailable"; FRONTEND_COVERAGE = "" } -ExpectedExitCode 1 -ExpectedRows @("Frontend | selected | success | unavailable | unavailable", $backendPassRow)
    Test-GateResult -Name "selected-job-failure" -Overrides @{ FRONTEND_RESULT = "failure" } -ExpectedExitCode 1 -ExpectedRows @("Frontend | selected | failure | 80% | At/above 80%", $backendPassRow)
    Test-GateResult -Name "unselected-job-skipped" -Overrides @{ FRONTEND_SELECTED = "false"; FRONTEND_RESULT = "skipped" } -ExpectedExitCode 0 -ExpectedRows @("Frontend | unselected | skipped | N/A | Not applicable", $backendPassRow)
    Test-GateResult -Name "unselected-job-not-skipped" -Overrides @{ FRONTEND_SELECTED = "false" } -ExpectedExitCode 1 -ExpectedRows @("Frontend | unselected | success | N/A | Not applicable", $backendPassRow)
    Test-GateResult -Name "classification-failed" -Overrides @{ CHANGES_RESULT = "failure" } -ExpectedExitCode 1 -ExpectedRows @("Frontend | unknown | success | unknown | Unknown selection", "Backend | unknown | success | unknown | Unknown selection")

    $vitestPath = Join-Path $repositoryRoot "src\Template.Frontend\Template.Frontend.React\vitest.config.ts"
    $vitest = Get-Content -LiteralPath $vitestPath -Raw

    if ($workflow -notmatch "At/above 80%" -or $workflow -notmatch "Not applicable" -or $workflow -notmatch "Unknown selection") {
        throw "CI gate table or failure states are missing from ci.yml."
    }
    if ($vitest -match "thresholds\s*:") {
        throw "Vitest still contains application-level coverage thresholds."
    }
    if ($workflow -match "npm publish|dotnet publish|deploy|release") {
        throw "CI workflow contains a deployment, publish, or release operation."
    }

    Write-Output "PASS workflow contract and no-deployment checks"
}
finally {
    Remove-Item -LiteralPath $tempDirectory -Recurse -Force
}
