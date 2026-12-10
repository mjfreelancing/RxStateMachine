#Requires -Version 7.0
<#
.SYNOPSIS
    Measures test coverage of the RxStateMachine library and writes a report to CoverageReport/.

.DESCRIPTION
    Runs the test suite on every target framework with the Microsoft code coverage collector, limited to
    the RxStateMachine assembly by coverage.runsettings, then merges the results with ReportGenerator
    (pinned in .config/dotnet-tools.json) into CoverageReport/:
      - index.html, the HTML report;
      - Summary.txt, line and branch coverage per class;
      - SummaryGithub.md, the same summary as Markdown tables, which CI shows in the job summary;
      - Cobertura.xml, the merged results, for finding exact gaps.

    CoverageReport/ is ignored by git and replaced on every run. Coverage is informational: no number
    fails this script (docs/standards/testing.md rules 21 and 23).

.PARAMETER NoOpen
    Does not open the HTML report when the run finishes; for agents and headless shells.

.EXAMPLE
    ./coverage.ps1

.EXAMPLE
    ./coverage.ps1 -NoOpen
#>
[CmdletBinding()]
param(
    [switch] $NoOpen
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:Solution = Join-Path $PSScriptRoot 'RxStateMachine.slnx'
$script:Settings = Join-Path $PSScriptRoot 'coverage.runsettings'
$script:ReportFolder = Join-Path $PSScriptRoot 'CoverageReport'
$script:ResultsFolder = Join-Path $script:ReportFolder 'TestResults'

# Runs an external command and turns a non-zero exit code into a failure.
function Invoke-ExternalCommand {
    param([string] $Command, [string[]] $Arguments)

    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "'${Command} $($Arguments -join ' ')' exited with code ${LASTEXITCODE}."
    }
}

Push-Location $PSScriptRoot
try {
    if (Test-Path -LiteralPath $script:ReportFolder) {
        Remove-Item -LiteralPath $script:ReportFolder -Recurse -Force
    }

    Invoke-ExternalCommand 'dotnet' @('tool', 'restore')

    Invoke-ExternalCommand 'dotnet' @(
        'test', $script:Solution,
        '--configuration', 'Release',
        '--settings', $script:Settings,
        '--collect', 'Code Coverage;Format=cobertura',
        '--results-directory', $script:ResultsFolder
    )

    $results = @(Get-ChildItem -LiteralPath $script:ResultsFolder -Recurse -Filter '*.cobertura.xml')
    if ($results.Count -eq 0) {
        throw "The test run produced no coverage results in '$($script:ResultsFolder)'."
    }

    $reportList = ($results | ForEach-Object { $_.FullName }) -join ';'
    Invoke-ExternalCommand 'dotnet' @(
        'tool', 'run', 'reportgenerator',
        "-reports:${reportList}",
        "-targetdir:$($script:ReportFolder)",
        '-reporttypes:Html;TextSummary;MarkdownSummaryGithub;Cobertura'
    )

    $index = Join-Path $script:ReportFolder 'index.html'
    Write-Host ''
    Write-Host "coverage: report written to $($script:ReportFolder)" -ForegroundColor Green
    Get-Content -LiteralPath (Join-Path $script:ReportFolder 'Summary.txt') | Write-Host

    if (-not $NoOpen) {
        Invoke-Item -LiteralPath $index
    }
}
catch {
    Write-Host ''
    Write-Host "coverage: failed. $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
finally {
    Pop-Location
}
