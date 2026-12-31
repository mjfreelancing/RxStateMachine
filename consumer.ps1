#Requires -Version 7.0
<#
.SYNOPSIS
    Creates a console application that uses the package built from this working copy, for trying it by hand.

.DESCRIPTION
    The package keeps its version between builds, so NuGet's cache would otherwise go on serving an earlier
    build of it. This script:
      1. runs build.ps1, which ends by packing the library; a failed build stops here;
      2. runs dotnet build-server shutdown, which releases files in the cache that a build server still holds.
         It stops every idle .NET build server of the current user, not only those of this repository;
      3. asks which cached version of the package to delete, and deletes it;
      4. asks for a folder and a name, and creates there:
           <name>/nuget.config           takes RxStateMachine from this working copy only
           <name>/<name>.slnx
           <name>/<name>/<name>.csproj   a console application that references the package

    Press Enter at the folder prompt to create nothing. Do that to use an existing consumer again: restore it,
    and it picks up the new build.

    Nothing existing is overwritten, and the folder must be outside the repository, whose build settings would
    otherwise apply to the consumer. Delete the consumer's folder when you have finished with it.

.EXAMPLE
    ./consumer.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:PackageId = 'RxStateMachine'
$script:DefaultName = 'RxStateMachineConsumer'
$script:Project = Join-Path $PSScriptRoot 'src' 'RxStateMachine' 'RxStateMachine.csproj'
$script:PackageFolder = Join-Path $PSScriptRoot 'src' 'RxStateMachine' 'bin' 'Release'

# Runs an external command and turns a non-zero exit code into a failure.
function Invoke-ExternalCommand {
    param([string] $Command, [string[]] $Arguments)

    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "'${Command} $($Arguments -join ' ')' exited with code ${LASTEXITCODE}."
    }
}

# Asks which cached version to delete. Only a version found in the cache is accepted, so nothing else can be deleted.
function Remove-CachedPackage {
    param([string] $PackedVersion)

    # The cache can be moved by configuration, so its location comes from the SDK: "global-packages: <folder>".
    $location = Invoke-ExternalCommand 'dotnet' @('nuget', 'locals', 'global-packages', '--list')
    $cacheFolder = ($location -join '') -replace '^.*?global-packages:\s*', ''
    $packageCache = Join-Path $cacheFolder $script:PackageId.ToLowerInvariant()

    $versions = @(Get-ChildItem -LiteralPath $packageCache -Directory -ErrorAction Ignore | ForEach-Object { $_.Name })
    if ($versions.Count -eq 0) {
        Write-Host "No version of $($script:PackageId) is in the NuGet cache, so there is nothing to delete."
        return
    }

    $isPackedVersionCached = $versions -contains $PackedVersion
    $default = $isPackedVersionCached ? $PackedVersion : 'none'
    Write-Host "Versions of $($script:PackageId) in the NuGet cache: $($versions -join ', '). This build is ${PackedVersion}."

    while ($true) {
        $answer = "$(Read-Host "Version to delete, or 'none' [${default}]")".Trim()
        $version = $answer ? $answer : $default

        if ($version -eq 'none' -or $versions -contains $version) {
            break
        }

        Write-Host "'${version}' is not in the cache." -ForegroundColor Yellow
    }

    if ($version -ne 'none') {
        $versionFolder = Join-Path $packageCache $version
        Remove-Item -LiteralPath $versionFolder -Recurse -Force
        Write-Host "Deleted ${versionFolder}"
    }

    if ($isPackedVersionCached -and $version -ne $PackedVersion) {
        Write-Warning "${PackedVersion} is still in the cache, so a consumer will use that copy rather than this build."
    }
}

# Asks for the folder and the name until they name a new folder outside the repository. Returns the full path of
# that folder, or nothing when no folder is given.
function Read-ConsumerFolder {
    while ($true) {
        # Explorer's "Copy as path" puts quotes around the path.
        $parent = "$(Read-Host 'Folder to create the consumer in (Enter to create nothing)')".Trim().Trim('"')
        if (-not $parent) {
            return
        }

        $name = "$(Read-Host "Name of the consumer [$($script:DefaultName)]")".Trim() -replace '\.csproj$', ''
        if (-not $name) {
            $name = $script:DefaultName
        }

        if ($name -notmatch '^[A-Za-z_][A-Za-z0-9_.-]*$' -or $name.EndsWith('.')) {
            Write-Host "'${name}' cannot be used as a project name." -ForegroundColor Yellow
            continue
        }

        # NuGet refuses a project that references a package with the project's own name.
        if ($name -eq $script:PackageId) {
            Write-Host "The consumer cannot have the same name as the package." -ForegroundColor Yellow
            continue
        }

        try {
            $parent = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($parent)
            $folder = [System.IO.Path]::GetFullPath((Join-Path $parent $name))
        }
        catch {
            Write-Host "'${parent}' is not a usable path. $($_.Exception.Message)" -ForegroundColor Yellow
            continue
        }

        $relative = [System.IO.Path]::GetRelativePath($PSScriptRoot, $folder)
        $isOutside = [System.IO.Path]::IsPathRooted($relative) -or ($relative -split '[\\/]')[0] -eq '..'
        if (-not $isOutside) {
            Write-Host 'Choose a folder outside the repository.' -ForegroundColor Yellow
            continue
        }

        if (Test-Path -LiteralPath $folder) {
            Write-Host "'${folder}' already exists. Choose another folder or name." -ForegroundColor Yellow
            continue
        }

        return $folder
    }
}

# The sources and their mapping are cleared first, so the user's own NuGet configuration cannot change where the
# package comes from. The mapping keeps nuget.org from supplying a published package with the same version.
function Write-NuGetConfig {
    param([string] $Folder)

    $source = [System.Security.SecurityElement]::Escape($script:PackageFolder)
    $content = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local-build" value="${source}" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  </packageSources>
  <disabledPackageSources>
    <clear />
  </disabledPackageSources>
  <packageSourceMapping>
    <clear />
    <packageSource key="local-build">
      <package pattern="$($script:PackageId)" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@
    Set-Content -LiteralPath (Join-Path $Folder 'nuget.config') -Value $content
}

function New-Consumer {
    param([string] $Folder, [string] $PackedVersion)

    $name = Split-Path $Folder -Leaf
    $project = Join-Path $name "${name}.csproj"
    $null = New-Item -ItemType Directory -Path $Folder

    # Run from the consumer's folder, so that its nuget.config applies and the repository's global.json does not.
    Push-Location -LiteralPath $Folder
    try {
        Write-NuGetConfig -Folder $Folder
        Invoke-ExternalCommand 'dotnet' @('new', 'sln', '--name', $name, '--format', 'slnx')
        Invoke-ExternalCommand 'dotnet' @('new', 'console', '--name', $name, '--output', $name)
        Invoke-ExternalCommand 'dotnet' @('sln', "${name}.slnx", 'add', $project)
        Invoke-ExternalCommand 'dotnet' @('add', $project, 'package', $script:PackageId, '--version', $PackedVersion)
    }
    finally {
        Pop-Location
    }
}

try {
    & (Join-Path $PSScriptRoot 'build.ps1')
    if ($LASTEXITCODE -ne 0) {
        throw 'The build failed, so there is no new package to try.'
    }

    $packedVersion = "$(Invoke-ExternalCommand 'dotnet' @('msbuild', $script:Project, '-getProperty:Version'))".Trim()
    $package = Join-Path $script:PackageFolder "$($script:PackageId).${packedVersion}.nupkg"
    if (-not (Test-Path -LiteralPath $package)) {
        throw "The build did not produce '${package}'."
    }

    Write-Host ''
    Invoke-ExternalCommand 'dotnet' @('build-server', 'shutdown')

    Write-Host ''
    Remove-CachedPackage -PackedVersion $packedVersion

    Write-Host ''
    $folder = Read-ConsumerFolder
    if ($folder) {
        New-Consumer -Folder $folder -PackedVersion $packedVersion
        Write-Host ''
        Write-Host "consumer: created ${folder}" -ForegroundColor Green
    }
    else {
        Write-Host 'consumer: no project created. Restore an existing consumer to use the new build.' -ForegroundColor Green
    }

    exit 0
}
catch {
    Write-Host ''
    Write-Host "consumer: failed. $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
