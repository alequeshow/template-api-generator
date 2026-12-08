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

try {
    $missing = Join-Path $tempDirectory "missing.xml"
    Test-ReportingResult -Name "missing" -ReportPath $missing -ExpectedStatus "unavailable" -ExpectedCoverage ""

    $malformed = Join-Path $tempDirectory "malformed.xml"
    Set-Content -LiteralPath $malformed -Value "<coverage>" -Encoding UTF8
    Test-ReportingResult -Name "malformed" -ReportPath $malformed -ExpectedStatus "invalid" -ExpectedCoverage ""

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
