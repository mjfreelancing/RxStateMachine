#Requires -Version 7.0
<#
.SYNOPSIS
    Validates the documentation set and regenerates the ADR index.

.DESCRIPTION
    Checks, and fails on:
      - an ADR whose front matter is missing, unsupported or invalid;
      - a generated ADR index that is out of date;
      - a broken relative link in Markdown under docs/ or .github/, or in the root README.md or AGENTS.md;
      - an instruction file (.github/instructions/ or AGENTS.md) citing an ADR that
        does not exist or is not accepted;
      - a PRD or ADR identifier written into code or configuration anywhere outside the documentation;
      - a part of a C# example (the lines between blank lines) in the root README.md or the package readme
        that is not found, line for line, in a file under samples/ (whole-line comments are ignored on
        both sides).

    Front matter is limited to flat key: value pairs and simple lists. This script parses it itself
    rather than depending on a YAML module, and rejects anything else.

    Any fixtures/ folder is never checked.

.PARAMETER Root
    Repository root. Defaults to three levels above this script.

.PARAMETER Update
    Rewrites the generated index in docs/adr/README.md instead of failing when it is out of date.

.EXAMPLE
    pwsh ./.github/scripts/docs-check/docs-check.ps1

.EXAMPLE
    pwsh ./.github/scripts/docs-check/docs-check.ps1 -Update
#>
[CmdletBinding()]
param(
    [string] $Root,
    [switch] $Update
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:AdrStatuses = @('proposed', 'accepted', 'rejected', 'deprecated', 'superseded')

# The order here is the order of the "By area" sections in the generated index; the value is the heading.
$script:AdrAreaLabels = [ordered]@{
    'core'          = 'Core'
    'api'           = 'API'
    'build'         = 'Build'
    'testing'       = 'Testing'
    'process'       = 'Process'
    'cross-cutting' = 'Cross-cutting'
}
$script:AdrAreas = @($script:AdrAreaLabels.Keys)
$script:RequiredAdrFields = @('id', 'title', 'status', 'date', 'area')

$script:IndexStartMarker = '<!-- BEGIN GENERATED INDEX -->'
$script:IndexEndMarker = '<!-- END GENERATED INDEX -->'

# Markdown whose relative links must resolve: everything under these folders, plus these files.
$script:LinkScopeDirectories = @('docs', '.github')
$script:LinkScopeFiles = @('README.md', 'AGENTS.md')

# Instruction files whose ADR citations must name an accepted record.
$script:InstructionDirectory = '.github/instructions'
$script:InstructionFiles = @('AGENTS.md')

# Readmes whose C# examples must be taken from a sample, and where the samples live.
$script:ExampleReadmeFiles = @('README.md', 'src/RxStateMachine/README.md')
$script:SamplesDirectory = 'samples'

# The info strings that mark a fenced block as C#.
$script:CSharpFenceLanguages = @('csharp', 'cs', 'c#')

# The code scan covers the whole repository except these top-level folders (git's own store, the
# documentation itself, and the agent configuration) ...
$script:CodeScanExcludedRootDirectories = @('.git', 'docs', '.github')

# ... and these folders wherever they appear (build output, restored packages, IDE state, test results).
$script:CodeScanExcludedDirectoryNames = @('bin', 'obj', 'node_modules', 'TestResults', '.vs', '.idea')

# Code and configuration only. Markdown is exempt, so a developer guide beside the code may cite an ADR.
$script:BannedReferenceExtensions = @(
    '.cs', '.csx', '.razor', '.cshtml',
    '.csproj', '.sln', '.slnx', '.props', '.targets', '.runsettings', '.config',
    '.json', '.xml', '.yml', '.yaml', '.editorconfig',
    '.ps1', '.psm1', '.psd1', '.sh'
)

function Join-RepoPath {
    param([string] $Root, [string] $RelativePath)

    return (Join-Path $Root ($RelativePath -replace '/', [IO.Path]::DirectorySeparatorChar))
}

function Get-RelativeDisplayPath {
    param([string] $Root, [string] $Path)

    $rootWithSeparator = $Root.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if ($Path.StartsWith($rootWithSeparator, [StringComparison]::OrdinalIgnoreCase)) {
        $Path = $Path.Substring($rootWithSeparator.Length)
    }

    # Forward slashes, so messages read the same on every platform.
    return $Path.Replace('\', '/')
}

function Test-ExcludedDocumentPath {
    param([string] $RelativePath)

    # A fixtures/ folder holds deliberately broken documents for the tests.
    return ($RelativePath -match '(^|/)fixtures/')
}

function Remove-ScalarComment {
    param([string] $Value)

    # A comment is a '#' separated from the value by at least two spaces, so a '#' inside a value survives.
    return ($Value -replace '\s{2,}#.*$', '').Trim()
}

function ConvertTo-ListItems {
    param([string] $Value)

    $inner = $Value.Trim()
    if ($inner.StartsWith('[') -and $inner.EndsWith(']')) {
        $inner = $inner.Substring(1, $inner.Length - 2)
    }

    $items = @()
    foreach ($part in ($inner -split ',')) {
        $item = $part.Trim().Trim('"').Trim("'")
        if ($item) {
            $items += $item
        }
    }

    return $items
}

function Get-AdrFrontMatter {
    param([string] $Path, $Errors)

    $displayPath = Get-RelativeDisplayPath -Root $script:Root -Path $Path
    $lines = @([IO.File]::ReadAllLines($Path))
    $values = @{}

    if ($lines.Count -lt 3 -or $lines[0].Trim() -ne '---') {
        $Errors.Add("${displayPath}: no front matter block; the file must start with '---'")
        return $values
    }

    $endIndex = -1
    for ($index = 1; $index -lt $lines.Count; $index++) {
        if ($lines[$index].Trim() -eq '---') {
            $endIndex = $index
            break
        }
    }

    if ($endIndex -lt 0) {
        $Errors.Add("${displayPath}: the front matter block is not closed with '---'")
        return $values
    }

    $listKey = $null

    for ($index = 1; $index -lt $endIndex; $index++) {
        $line = $lines[$index]
        $lineNumber = $index + 1

        if ([string]::IsNullOrWhiteSpace($line)) {
            continue
        }

        if ($line -match '^\s*-\s*(?<item>.*)$') {
            if (-not $listKey) {
                $Errors.Add("${displayPath}:${lineNumber}: a list item appears without a key")
                continue
            }

            $item = Remove-ScalarComment -Value $Matches['item']
            if ($item) {
                $values[$listKey] += $item
            }

            continue
        }

        if ($line -match '^(?<key>[A-Za-z][A-Za-z0-9_-]*):[ \t]*(?<value>.*)$') {
            $key = $Matches['key']
            $rawValue = $Matches['value']
            $listKey = $null

            if ($values.ContainsKey($key)) {
                $Errors.Add("${displayPath}:${lineNumber}: the key '${key}' is declared twice")
                continue
            }

            if ([string]::IsNullOrWhiteSpace($rawValue)) {
                $values[$key] = @()
                $listKey = $key
                continue
            }

            $value = Remove-ScalarComment -Value $rawValue
            if ($value.StartsWith('[')) {
                # Coerce to an array: a function returning an empty array emits nothing, which would store $null.
                $values[$key] = @(ConvertTo-ListItems -Value $value)
            }
            else {
                $values[$key] = $value
            }

            continue
        }

        $Errors.Add("${displayPath}:${lineNumber}: unsupported front matter; only 'key: value', an inline list '[a, b]' or '- item' lines are allowed")
    }

    return $values
}

function Get-AdrRecord {
    param([string] $Path, $Errors)

    $displayPath = Get-RelativeDisplayPath -Root $script:Root -Path $Path
    $fileName = [IO.Path]::GetFileName($Path)
    $values = Get-AdrFrontMatter -Path $Path -Errors $Errors

    foreach ($field in $script:RequiredAdrFields) {
        if (-not $values.ContainsKey($field)) {
            $Errors.Add("${displayPath}: the required field '${field}' is missing")
        }
    }

    if ($fileName -notmatch '^ADR-(?<number>\d{4})-(?<slug>[a-z0-9-]+)\.md$') {
        $Errors.Add("${displayPath}: the file name must be ADR-NNNN-kebab-case-title.md")
        return $null
    }

    $number = $Matches['number']
    $expectedId = "ADR-${number}"

    if ($values.ContainsKey('id') -and $values['id'] -ne $expectedId) {
        $Errors.Add("${displayPath}: id '$($values['id'])' does not match the file name; expected '${expectedId}'")
    }

    if ($values.ContainsKey('status') -and $script:AdrStatuses -notcontains $values['status']) {
        $Errors.Add("${displayPath}: status '$($values['status'])' is not one of $($script:AdrStatuses -join ', ')")
    }

    if ($values.ContainsKey('area') -and $script:AdrAreas -notcontains $values['area']) {
        $Errors.Add("${displayPath}: area '$($values['area'])' is not one of $($script:AdrAreas -join ', ')")
    }

    if ($values.ContainsKey('date') -and $values['date'] -notmatch '^\d{4}-\d{2}-\d{2}$') {
        $Errors.Add("${displayPath}: date '$($values['date'])' is not yyyy-mm-dd")
    }

    $relatedPrds = @()
    if ($values.ContainsKey('related-prds')) {
        $relatedPrds = @($values['related-prds'] | Where-Object { $_ })
    }

    return [pscustomobject]@{
        Id          = if ($values.ContainsKey('id')) { $values['id'] } else { $expectedId }
        Number      = $number
        Title       = if ($values.ContainsKey('title')) { $values['title'] } else { '' }
        Status      = if ($values.ContainsKey('status')) { $values['status'] } else { '' }
        Area        = if ($values.ContainsKey('area')) { $values['area'] } else { '' }
        RelatedPrds = $relatedPrds
        FileName    = $fileName
        Path        = $Path
        DisplayPath = $displayPath
    }
}

function Get-AdrRecords {
    param($Errors)

    $adrDirectory = Join-RepoPath -Root $script:Root -RelativePath 'docs/adr'
    $records = @()

    if (-not (Test-Path $adrDirectory)) {
        return $records
    }

    # Every Markdown file here is an ADR except the guide, so a misnamed file is reported rather than
    # silently skipped. The template lives with the `adr` skill.
    $files = @(
        Get-ChildItem -Path $adrDirectory -Filter '*.md' -File |
        Where-Object { $_.Name -ne 'README.md' } |
        Sort-Object Name
    )

    foreach ($file in $files) {
        $record = Get-AdrRecord -Path $file.FullName -Errors $Errors
        if ($record) {
            $records += $record
        }
    }

    return $records
}

function Format-MarkdownCell {
    param([string] $Value)

    return ($Value -replace '\|', '\|')
}

function Format-MarkdownRow {
    param([string[]] $Cells, [int[]] $Widths)

    $padded = for ($column = 0; $column -lt $Cells.Count; $column++) {
        $Cells[$column].PadRight($Widths[$column])
    }

    return '| ' + ($padded -join ' | ') + ' |'
}

function Format-MarkdownTable {
    param([string[]] $Header, [object[]] $Rows)

    # Every cell is padded to the width of its column, and a column is never narrower than the three
    # dashes a delimiter row needs. That is how Markdown formatters lay tables out, so formatting the
    # README on save leaves the index alone and this check still compares equal.
    $widths = for ($column = 0; $column -lt $Header.Count; $column++) {
        $width = $Header[$column].Length
        foreach ($row in $Rows) {
            $cellWidth = ([string] $row[$column]).Length
            if ($cellWidth -gt $width) {
                $width = $cellWidth
            }
        }
        [Math]::Max($width, 3)
    }

    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add((Format-MarkdownRow -Cells $Header -Widths $widths))

    $delimiters = @(for ($column = 0; $column -lt $Header.Count; $column++) { '-' * $widths[$column] })
    $lines.Add((Format-MarkdownRow -Cells $delimiters -Widths $widths))

    foreach ($row in $Rows) {
        $cells = @(for ($column = 0; $column -lt $Header.Count; $column++) { [string] $row[$column] })
        $lines.Add((Format-MarkdownRow -Cells $cells -Widths $widths))
    }

    return $lines
}

function Format-AdrIndex {
    param($Records, [string] $Eol)

    # An empty series arrives as $null, which StrictMode would trip over below.
    $Records = @($Records | Where-Object { $null -ne $_ })

    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add('')
    $lines.Add('_Generated from the ADR front matter by `.github/scripts/docs-check/docs-check.ps1`. Do not edit by hand._')
    $lines.Add('')

    if ($Records.Count -eq 0) {
        $lines.Add('No records yet. The first record takes `ADR-0001`.')
        $lines.Add('')
        return ($lines -join $Eol)
    }

    $lines.Add('## By area')
    $lines.Add('')

    foreach ($area in $script:AdrAreas) {
        $areaRecords = @($Records | Where-Object { $_.Area -eq $area } | Sort-Object Number)
        if ($areaRecords.Count -eq 0) {
            continue
        }

        $lines.Add("### $($script:AdrAreaLabels[$area])")
        $lines.Add('')

        $rows = @(
            foreach ($record in $areaRecords) {
                $title = Format-MarkdownCell -Value $record.Title
                , @("[$($record.Id)]($($record.FileName))", $title, $record.Status)
            }
        )

        foreach ($line in (Format-MarkdownTable -Header @('ADR', 'Title', 'Status') -Rows $rows)) {
            $lines.Add($line)
        }

        $lines.Add('')
    }

    $lines.Add('## By status')
    $lines.Add('')

    foreach ($status in $script:AdrStatuses) {
        $statusRecords = @($Records | Where-Object { $_.Status -eq $status } | Sort-Object Number)
        if ($statusRecords.Count -eq 0) {
            continue
        }

        $statusLabel = $status.Substring(0, 1).ToUpperInvariant() + $status.Substring(1)
        $lines.Add("### ${statusLabel} ($($statusRecords.Count))")
        $lines.Add('')

        foreach ($record in $statusRecords) {
            $lines.Add("- [$($record.Id)]($($record.FileName)) — $($record.Title)")
        }

        $lines.Add('')
    }

    $prdRecords = @($Records | Where-Object { $_.RelatedPrds.Count -gt 0 })
    $prdIds = @($prdRecords | ForEach-Object { $_.RelatedPrds } | Sort-Object -Unique)

    $lines.Add('## By PRD')
    $lines.Add('')

    if ($prdIds.Count -eq 0) {
        $lines.Add('No ADR names a related PRD yet.')
        $lines.Add('')
    }
    else {
        $rows = @(
            foreach ($prdId in $prdIds) {
                $links = @(
                    $prdRecords |
                    Where-Object { $_.RelatedPrds -contains $prdId } |
                    Sort-Object Number |
                    ForEach-Object { "[$($_.Id)]($($_.FileName))" }
                )
                , @($prdId, ($links -join ', '))
            }
        )

        foreach ($line in (Format-MarkdownTable -Header @('PRD', 'ADRs') -Rows $rows)) {
            $lines.Add($line)
        }

        $lines.Add('')
    }

    return ($lines -join $Eol)
}

function Get-PreferredLineEnding {
    param([string] $Content)

    $crlfCount = ([regex]::Matches($Content, "`r`n")).Count
    $lfCount = ([regex]::Matches($Content, "(?<!`r)`n")).Count

    if ($lfCount -gt $crlfCount) {
        return "`n"
    }

    return "`r`n"
}

function Test-AdrIndex {
    param($Records, [switch] $Write, $Errors)

    $readmePath = Join-RepoPath -Root $script:Root -RelativePath 'docs/adr/README.md'
    if (-not (Test-Path $readmePath)) {
        $Errors.Add('docs/adr/README.md is missing; it holds the hand-written guide and the generated index')
        return
    }

    $content = [IO.File]::ReadAllText($readmePath)
    $startIndex = $content.IndexOf($script:IndexStartMarker, [StringComparison]::Ordinal)
    $endIndex = $content.IndexOf($script:IndexEndMarker, [StringComparison]::Ordinal)

    if ($startIndex -lt 0 -or $endIndex -lt 0 -or $endIndex -lt $startIndex) {
        $Errors.Add("docs/adr/README.md: the generated index markers '$($script:IndexStartMarker)' and '$($script:IndexEndMarker)' are missing or out of order")
        return
    }

    $eol = Get-PreferredLineEnding -Content $content
    $generated = Format-AdrIndex -Records $Records -Eol $eol

    $before = $content.Substring(0, $startIndex + $script:IndexStartMarker.Length)
    $after = $content.Substring($endIndex)
    $expected = $before + $eol + $generated + $eol + $after

    $current = $content.Substring($startIndex, $endIndex + $script:IndexEndMarker.Length - $startIndex)
    $wanted = $script:IndexStartMarker + $eol + $generated + $eol + $script:IndexEndMarker

    if ($current -eq $wanted) {
        return
    }

    if (-not $Write) {
        $Errors.Add('docs/adr/README.md: the generated index is out of date; run docs-check -Update')
        return
    }

    [IO.File]::WriteAllText($readmePath, $expected)
    Write-Host 'Updated the generated index in docs/adr/README.md'
}

function Get-MarkdownFilesInScope {
    $files = [System.Collections.Generic.List[string]]::new()

    foreach ($directory in $script:LinkScopeDirectories) {
        $fullPath = Join-RepoPath -Root $script:Root -RelativePath $directory
        if (-not (Test-Path $fullPath)) {
            continue
        }

        foreach ($file in Get-ChildItem -Path $fullPath -Filter '*.md' -File -Recurse -Force) {
            $relativePath = Get-RelativeDisplayPath -Root $script:Root -Path $file.FullName
            if (Test-ExcludedDocumentPath -RelativePath $relativePath) {
                continue
            }

            $files.Add($file.FullName)
        }
    }

    foreach ($relativePath in $script:LinkScopeFiles) {
        $fullPath = Join-RepoPath -Root $script:Root -RelativePath $relativePath
        if (Test-Path -LiteralPath $fullPath -PathType Leaf) {
            $files.Add($fullPath)
        }
    }

    return @($files | Sort-Object -Unique)
}

function Get-MarkdownLinkTargets {
    param([string] $Path)

    $targets = @()
    $inFence = $false
    $fenceMarker = ''

    foreach ($line in [IO.File]::ReadAllLines($Path)) {
        $trimmed = $line.TrimStart()

        if ($trimmed.StartsWith('```') -or $trimmed.StartsWith('~~~')) {
            $marker = $trimmed.Substring(0, 3)
            if (-not $inFence) {
                $inFence = $true
                $fenceMarker = $marker
            }
            elseif ($marker -eq $fenceMarker) {
                $inFence = $false
                $fenceMarker = ''
            }

            continue
        }

        if ($inFence) {
            continue
        }

        foreach ($match in [regex]::Matches($line, '\[[^\]]*\]\((?<target>[^)\s]+)(?:\s+"[^"]*")?\)')) {
            $targets += $match.Groups['target'].Value
        }
    }

    return $targets
}

function Test-MarkdownLinks {
    param($Errors)

    $checked = 0

    foreach ($file in Get-MarkdownFilesInScope) {
        $displayPath = Get-RelativeDisplayPath -Root $script:Root -Path $file

        foreach ($target in (Get-MarkdownLinkTargets -Path $file)) {
            if ([string]::IsNullOrWhiteSpace($target)) {
                continue
            }

            $candidate = $target.Trim()
            if ($candidate.StartsWith('<') -and $candidate.EndsWith('>')) {
                $candidate = $candidate.Substring(1, $candidate.Length - 2)
            }

            if ($candidate.StartsWith('#')) {
                continue
            }

            if ($candidate -match '^[A-Za-z][A-Za-z0-9+.-]*:') {
                continue
            }

            $pathPart = ($candidate -split '#')[0]
            $pathPart = ($pathPart -split '\?')[0]
            $pathPart = [Uri]::UnescapeDataString($pathPart)

            if ([string]::IsNullOrWhiteSpace($pathPart)) {
                continue
            }

            $checked++
            $resolved = Join-Path (Split-Path -Parent $file) ($pathPart -replace '/', [IO.Path]::DirectorySeparatorChar)
            if (-not (Test-Path -LiteralPath $resolved)) {
                $Errors.Add("${displayPath}: broken relative link '${candidate}'")
            }
        }
    }

    return $checked
}

function Get-InstructionFiles {
    $files = [System.Collections.Generic.List[string]]::new()

    $instructionDirectory = Join-RepoPath -Root $script:Root -RelativePath $script:InstructionDirectory
    if (Test-Path $instructionDirectory) {
        foreach ($file in Get-ChildItem -Path $instructionDirectory -Filter '*.md' -File -Recurse -Force) {
            $files.Add($file.FullName)
        }
    }

    foreach ($relativePath in $script:InstructionFiles) {
        $fullPath = Join-RepoPath -Root $script:Root -RelativePath $relativePath
        if (Test-Path -LiteralPath $fullPath -PathType Leaf) {
            $files.Add($fullPath)
        }
    }

    return @($files | Sort-Object -Unique)
}

function Test-InstructionCitations {
    param($Records, $Errors)

    $checked = 0
    $byId = @{}
    foreach ($record in @($Records | Where-Object { $null -ne $_ })) {
        $byId[$record.Id] = $record
    }

    foreach ($file in Get-InstructionFiles) {
        $displayPath = Get-RelativeDisplayPath -Root $script:Root -Path $file

        foreach ($match in [regex]::Matches([IO.File]::ReadAllText($file), 'ADR-(?<number>\d{4})')) {
            $checked++
            $id = "ADR-$($match.Groups['number'].Value)"

            if (-not $byId.ContainsKey($id)) {
                $Errors.Add("${displayPath}: cites ${id}, which does not exist")
                continue
            }

            $status = $byId[$id].Status
            if ($status -ne 'accepted') {
                $Errors.Add("${displayPath}: cites ${id}, which is '${status}' rather than 'accepted'")
            }
        }
    }

    return $checked
}

function Get-CodeFilesInScope {
    $files = [System.Collections.Generic.List[string]]::new()
    $pending = [System.Collections.Generic.Stack[string]]::new()
    $pending.Push($script:Root)

    # A hand-rolled walk, so an excluded folder (.git, node_modules) is pruned rather than enumerated.
    while ($pending.Count -gt 0) {
        $directory = $pending.Pop()

        foreach ($child in [IO.Directory]::EnumerateDirectories($directory)) {
            $name = [IO.Path]::GetFileName($child)

            if ($directory -eq $script:Root -and $script:CodeScanExcludedRootDirectories -contains $name) {
                continue
            }

            if ($script:CodeScanExcludedDirectoryNames -contains $name) {
                continue
            }

            if (([IO.File]::GetAttributes($child) -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                continue
            }

            $pending.Push($child)
        }

        foreach ($file in [IO.Directory]::EnumerateFiles($directory)) {
            if ($script:BannedReferenceExtensions -contains [IO.Path]::GetExtension($file).ToLowerInvariant()) {
                $files.Add($file)
            }
        }
    }

    return @($files | Sort-Object)
}

function Test-BannedReferences {
    param($Errors)

    $checked = 0

    foreach ($file in Get-CodeFilesInScope) {
        $checked++
        $displayPath = Get-RelativeDisplayPath -Root $script:Root -Path $file
        $lineNumber = 0

        foreach ($line in [IO.File]::ReadLines($file)) {
            $lineNumber++
            foreach ($match in [regex]::Matches($line, '\b(PRD|ADR)-\d{3,4}\b')) {
                $Errors.Add("${displayPath}:${lineNumber}: the document identifier '$($match.Value)' is not allowed in code")
            }
        }
    }

    return $checked
}

function Get-ComparableCodeLines {
    param([string[]] $Lines)

    # Only the code has to match: a readme may comment an example differently from its sample, or leave
    # out a sample's comments and the blank lines between them.
    return @(
        foreach ($line in $Lines) {
            $trimmed = $line.TrimEnd()
            if ($trimmed.Trim().Length -eq 0 -or $trimmed.TrimStart().StartsWith('//')) {
                continue
            }

            $trimmed
        }
    )
}

function Get-CSharpExamples {
    param([string] $Path)

    $examples = @()
    $lines = @([IO.File]::ReadAllLines($Path))
    $inFence = $false
    $fenceMarker = ''
    $isCSharp = $false
    $startLine = 0
    $body = [System.Collections.Generic.List[string]]::new()

    for ($index = 0; $index -lt $lines.Count; $index++) {
        $trimmed = $lines[$index].TrimStart()

        if ($trimmed.StartsWith('```') -or $trimmed.StartsWith('~~~')) {
            $marker = $trimmed.Substring(0, 3)

            if (-not $inFence) {
                $inFence = $true
                $fenceMarker = $marker
                $isCSharp = $script:CSharpFenceLanguages -contains $trimmed.Substring(3).Trim().ToLowerInvariant()
                $startLine = $index + 1
                $body.Clear()
                continue
            }

            if ($marker -eq $fenceMarker) {
                if ($isCSharp) {
                    $examples += [pscustomobject]@{ Line = $startLine; Lines = $body.ToArray() }
                }

                $inFence = $false
                $fenceMarker = ''
                continue
            }
        }

        if ($inFence) {
            $body.Add($lines[$index])
        }
    }

    return $examples
}

function Get-ExampleParts {
    param($Example)

    # An example is checked part by part, a part being the lines between blank lines, so one block can show
    # code from several sample files, such as a program and the types it uses.
    $parts = @()
    $partStart = 0
    $partLines = [System.Collections.Generic.List[string]]::new()

    for ($index = 0; $index -le $Example.Lines.Count; $index++) {
        $isBoundary = $index -eq $Example.Lines.Count -or $Example.Lines[$index].Trim().Length -eq 0
        if (-not $isBoundary) {
            if ($partLines.Count -eq 0) {
                $partStart = $Example.Line + $index + 1
            }

            $partLines.Add($Example.Lines[$index])
            continue
        }

        $code = @(Get-ComparableCodeLines -Lines $partLines.ToArray())
        if ($code.Count -gt 0) {
            $parts += [pscustomobject]@{ Line = $partStart; Code = $code }
        }

        $partLines.Clear()
    }

    return $parts
}

function Test-ContainsLineRun {
    param([string[]] $Haystack, [string[]] $Needle)

    # A sample with no code arrives as $null, which StrictMode would trip over below.
    if ($null -eq $Haystack) {
        return $false
    }

    for ($start = 0; $start -le $Haystack.Count - $Needle.Count; $start++) {
        $matched = $true
        for ($offset = 0; $offset -lt $Needle.Count; $offset++) {
            if ($Haystack[$start + $offset] -cne $Needle[$offset]) {
                $matched = $false
                break
            }
        }

        if ($matched) {
            return $true
        }
    }

    return $false
}

function Test-ReadmeExamples {
    param($Errors)

    $samplesPath = Join-RepoPath -Root $script:Root -RelativePath $script:SamplesDirectory
    $sampleFiles = @()
    if (Test-Path -LiteralPath $samplesPath -PathType Container) {
        $sampleFiles = @(
            Get-ChildItem -Path $samplesPath -Filter '*.cs' -File -Recurse |
            Where-Object {
                $relativePath = Get-RelativeDisplayPath -Root $script:Root -Path $_.FullName
                -not ($relativePath -match '(^|/)(bin|obj)/')
            } |
            ForEach-Object { , (Get-ComparableCodeLines -Lines ([IO.File]::ReadAllLines($_.FullName))) }
        )
    }

    $checked = 0

    foreach ($relativePath in $script:ExampleReadmeFiles) {
        $readmePath = Join-RepoPath -Root $script:Root -RelativePath $relativePath
        if (-not (Test-Path -LiteralPath $readmePath -PathType Leaf)) {
            continue
        }

        foreach ($example in (Get-CSharpExamples -Path $readmePath)) {
            $checked++

            foreach ($part in (Get-ExampleParts -Example $example)) {
                $found = $false
                foreach ($sampleLines in $sampleFiles) {
                    if (Test-ContainsLineRun -Haystack $sampleLines -Needle $part.Code) {
                        $found = $true
                        break
                    }
                }

                if (-not $found) {
                    $Errors.Add("${relativePath}:$($part.Line): the C# example is not taken from a sample; no file under $($script:SamplesDirectory)/ contains this part of it, line for line")
                }
            }
        }
    }

    return $checked
}

function Invoke-DocsCheck {
    param([string] $RepositoryRoot, [switch] $UpdateIndex)

    $script:Root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
    $errors = [System.Collections.Generic.List[string]]::new()

    $records = @(Get-AdrRecords -Errors $errors)
    Test-AdrIndex -Records $records -Write:$UpdateIndex -Errors $errors

    $linkCount = Test-MarkdownLinks -Errors $errors
    $citationCount = Test-InstructionCitations -Records $records -Errors $errors
    $fileCount = Test-BannedReferences -Errors $errors
    $exampleCount = Test-ReadmeExamples -Errors $errors

    if ($errors.Count -gt 0) {
        foreach ($message in $errors) {
            Write-Host "ERROR: ${message}" -ForegroundColor Red
        }

        Write-Host "docs-check: $($errors.Count) error(s)" -ForegroundColor Red
        return 1
    }

    Write-Host "docs-check: OK ($($records.Count) ADRs, ${linkCount} links, ${citationCount} ADR citations in instruction files, ${fileCount} code files scanned, ${exampleCount} readme examples)"
    return 0
}

if ($MyInvocation.InvocationName -ne '.') {
    $repositoryRoot = if ($Root) { $Root } else { Join-Path $PSScriptRoot '../../..' }
    exit (Invoke-DocsCheck -RepositoryRoot $repositoryRoot -UpdateIndex:$Update)
}
