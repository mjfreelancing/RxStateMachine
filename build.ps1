#Requires -Version 7.0
<#
.SYNOPSIS
    Builds and checks the repository: the one way to check a change, on a developer machine and in CI.

.DESCRIPTION
    With no arguments, runs these steps in order, all in the Release configuration:
      1. restore;
      2. build of every target framework, with warnings as errors;
      3. the test suite on every target framework;
      4. the formatting check (dotnet format --verify-no-changes);
      5. docs-check, then its Pester tests;
      6. every sample, run; a sample that exits non-zero fails the step;
      7. pack, with package validation.

    The script stops at the first step that fails, names it, and exits with code 1. Pester 5 must be
    installed; the script checks for it before the first step and never installs anything itself.

    In this run NuGet Audit's warnings (NU1900-NU1905) stay warnings, so a newly disclosed advisory or an
    unreachable vulnerability source never fails it. The rules are in docs/standards/build.md (rules 1
    and 10).

.PARAMETER Audit
    Runs only the audit: a restore in which NuGet Audit's warnings are errors.

.EXAMPLE
    ./build.ps1

.EXAMPLE
    ./build.ps1 -Audit
#>
[CmdletBinding()]
param(
    [switch] $Audit
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:Solution = Join-Path $PSScriptRoot 'RxStateMachine.slnx'
$script:Configuration = 'Release'
$script:DocsCheckFolder = Join-Path $PSScriptRoot '.github/scripts/docs-check'
$script:SamplesFolder = Join-Path $PSScriptRoot 'samples'

# Runs one named step. Any failure inside it stops the script with the step's name and exit code 1.
function Invoke-Step {
    param([string] $Name, [scriptblock] $Action)

    Write-Host ''
    Write-Host "==> ${Name}" -ForegroundColor Cyan

    try {
        & $Action
    }
    catch {
        Write-Host ''
        Write-Host "build: step '${Name}' failed. $($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }
}

# Runs an external command and turns a non-zero exit code into a failure.
function Invoke-ExternalCommand {
    param([string] $Command, [string[]] $Arguments)

    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "'${Command} $($Arguments -join ' ')' exited with code ${LASTEXITCODE}."
    }
}

# Pester 5 runs the docs-check tests. A missing Pester is reported with how to install it, never installed.
function Get-Pester5 {
    $pester = Get-Module -ListAvailable -Name Pester |
        Where-Object { $_.Version.Major -eq 5 } |
        Sort-Object -Property Version -Descending |
        Select-Object -First 1

    if (-not $pester) {
        throw ('Pester 5 is not installed. Install it with: ' +
            'Install-Module -Name Pester -MinimumVersion 5.0.0 -MaximumVersion 5.99.99 -Scope CurrentUser -SkipPublisherCheck')
    }

    return $pester
}

function Invoke-DocsCheckTests {
    param([psmoduleinfo] $Pester)

    Import-Module -ModuleInfo $Pester -Force

    $configuration = New-PesterConfiguration
    $configuration.Run.Path = Join-Path $script:DocsCheckFolder 'docs-check.Tests.ps1'
    $configuration.Run.PassThru = $true
    # Lists each test by name, so the output says what was checked.
    $configuration.Output.Verbosity = 'Detailed'

    $result = Invoke-Pester -Configuration $configuration
    if ($result.Result -ne 'Passed') {
        throw "$($result.FailedCount) Pester test(s) failed."
    }
}

Push-Location $PSScriptRoot
try {
    if ($Audit) {
        # Clearing WarningsNotAsErrors makes NuGet Audit's warnings errors under TreatWarningsAsErrors.
        Invoke-Step 'Audit' {
            Invoke-ExternalCommand 'dotnet' @('restore', $script:Solution, '--force', '-p:WarningsNotAsErrors=')
        }

        Write-Host ''
        Write-Host 'build: audit passed.' -ForegroundColor Green
        exit 0
    }

    $script:Pester = $null
    Invoke-Step 'Check prerequisites' {
        $script:Pester = Get-Pester5
        Write-Host "Pester $($script:Pester.Version)"
    }

    Invoke-Step 'Restore' {
        Invoke-ExternalCommand 'dotnet' @('restore', $script:Solution)
    }

    Invoke-Step 'Build' {
        Invoke-ExternalCommand 'dotnet' @('build', $script:Solution, '--configuration', $script:Configuration, '--no-restore')
    }

    Invoke-Step 'Test' {
        Invoke-ExternalCommand 'dotnet' @('test', $script:Solution, '--configuration', $script:Configuration, '--no-build')
    }

    Invoke-Step 'Check formatting' {
        Invoke-ExternalCommand 'dotnet' @('format', $script:Solution, '--verify-no-changes', '--no-restore')
    }

    Invoke-Step 'Check documentation' {
        $powerShell = [System.Environment]::ProcessPath
        Invoke-ExternalCommand $powerShell @('-NoProfile', '-File', (Join-Path $script:DocsCheckFolder 'docs-check.ps1'))
    }

    Invoke-Step 'Test the documentation check' {
        Invoke-DocsCheckTests -Pester $script:Pester
    }

    # The samples are built with the solution; each runs to completion and exits 0 when it worked
    # (docs/standards/testing.md, rule 27).
    Invoke-Step 'Run the samples' {
        $samples = Get-ChildItem -Path $script:SamplesFolder -Filter '*.csproj' -Recurse | Sort-Object -Property FullName
        foreach ($sample in $samples) {
            # Coloured, so that the script's own lines stand out from what the sample prints.
            Write-Host ''
            Write-Host "Running $($sample.BaseName)" -ForegroundColor Magenta
            Invoke-ExternalCommand 'dotnet' @('run', '--project', $sample.FullName, '--configuration', $script:Configuration, '--no-build')
            Write-Host "[+] $($sample.BaseName)" -ForegroundColor Green
        }
    }

    Invoke-Step 'Pack' {
        Invoke-ExternalCommand 'dotnet' @('pack', $script:Solution, '--configuration', $script:Configuration, '--no-build')
    }

    Write-Host ''
    Write-Host 'build: all steps passed.' -ForegroundColor Green
    exit 0
}
finally {
    Pop-Location
}
