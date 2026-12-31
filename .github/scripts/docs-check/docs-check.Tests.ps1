#Requires -Version 7.0

BeforeAll {
    . (Join-Path $PSScriptRoot 'docs-check.ps1')
    $script:fixtures = Join-Path $PSScriptRoot 'fixtures'

    # Every test works on a copy, so -Update and the edits below never touch a tracked file.
    function New-FixtureCopy {
        param([string] $Name)

        $target = Join-Path $TestDrive ("{0}-{1}" -f $Name, [guid]::NewGuid().ToString('N').Substring(0, 8))
        Copy-Item -Path (Join-Path $script:fixtures $Name) -Destination $target -Recurse

        $script:Root = (Resolve-Path -LiteralPath $target).Path
        return $script:Root
    }

    function Set-FixtureFile {
        param([string] $RelativePath, [string] $Value)

        $path = Join-Path $script:Root $RelativePath
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
        [IO.File]::WriteAllText($path, $Value)
    }

    function Get-Errors {
        param([scriptblock] $Check)

        $errors = [System.Collections.Generic.List[string]]::new()
        & $Check $errors | Out-Null
        return ($errors -join "`n")
    }

    # Runs the whole check on the current copy. Many tests expect it to report errors, so what it prints is kept back,
    # and shown only when the exit code is not the expected one.
    function Assert-ExitCode {
        param([int] $Expected, [switch] $UpdateIndex)

        $output = @(Invoke-DocsCheck -RepositoryRoot $script:Root -UpdateIndex:$UpdateIndex 6>&1)
        $printed = @($output | Where-Object { $_ -is [System.Management.Automation.InformationRecord] })
        $exitCode = $output | Where-Object { $_ -isnot [System.Management.Automation.InformationRecord] }

        $exitCode | Should -Be $Expected -Because "docs-check printed:`n$($printed -join "`n")`n"
    }
}

Describe 'docs-check' {
    Context 'a well-formed set' {
        It 'passes in check mode as committed, with the generated index already current' {
            New-FixtureCopy -Name 'good' | Out-Null

            Assert-ExitCode -Expected 0
        }

        It 'leaves a current index unchanged with -Update' {
            $root = New-FixtureCopy -Name 'good'
            $readmePath = Join-Path $root 'docs/adr/README.md'
            $before = [IO.File]::ReadAllText($readmePath)

            Assert-ExitCode -Expected 0 -UpdateIndex

            [IO.File]::ReadAllText($readmePath) | Should -BeExactly $before
        }

        It 'fails when the generated index is out of date, and -Update fixes it' {
            $root = New-FixtureCopy -Name 'good'

            $readmePath = Join-Path $root 'docs/adr/README.md'
            $content = [IO.File]::ReadAllText($readmePath)
            $content = $content -replace '(?s)<!-- BEGIN GENERATED INDEX -->.*<!-- END GENERATED INDEX -->', "<!-- BEGIN GENERATED INDEX -->`n<!-- END GENERATED INDEX -->"
            [IO.File]::WriteAllText($readmePath, $content)

            Get-Errors { param($e) Test-AdrIndex -Records (Get-AdrRecords -Errors $e) -Errors $e } |
                Should -Match 'generated index is out of date'

            Assert-ExitCode -Expected 1
            Assert-ExitCode -Expected 0 -UpdateIndex
            Assert-ExitCode -Expected 0
        }

        It 'groups the index by the RxStateMachine areas' {
            $root = New-FixtureCopy -Name 'good'
            $content = [IO.File]::ReadAllText((Join-Path $root 'docs/adr/README.md'))

            $content | Should -Match '### Core'
            $content | Should -Match '### API'
            $content | Should -Match '### Accepted \(1\)'
            $content | Should -Match '### Proposed \(1\)'
            $content | Should -Match '\| PRD-0001 \|'
        }

        It 'orders and labels every allowed area' {
            $records = @(
                foreach ($area in @('cross-cutting', 'process', 'testing', 'build', 'api', 'core')) {
                    [pscustomobject]@{
                        Id = "ADR-$area"; Number = $area; Title = $area; Status = 'accepted'; Area = $area
                        RelatedPrds = @(); FileName = "$area.md"
                    }
                }
            )

            $headings = @((Format-AdrIndex -Records $records -Eol "`n") -split "`n" | Where-Object { $_ -match '^### ' -and $_ -notmatch '\(' })

            $headings | Should -Be @('### Core', '### API', '### Build', '### Testing', '### Process', '### Cross-cutting')
        }
    }

    Context 'an empty series' {
        BeforeEach {
            $root = New-FixtureCopy -Name 'good'

            Get-ChildItem -Path (Join-Path $root 'docs/adr') -Filter '*.md' -File |
                Where-Object { $_.Name -ne 'README.md' } |
                ForEach-Object { Remove-Item -LiteralPath $_.FullName }

            # The instruction files cite a record, so they must not cite one that no longer exists.
            Set-FixtureFile -RelativePath '.github/instructions/library.instructions.md' -Value "Operators are pure.`n"
            Set-FixtureFile -RelativePath 'AGENTS.md' -Value "Operators are pure.`n"
        }

        It 'regenerates an empty index and then passes' {
            Assert-ExitCode -Expected 1
            Assert-ExitCode -Expected 0 -UpdateIndex
            Assert-ExitCode -Expected 0

            $content = [IO.File]::ReadAllText((Join-Path $root 'docs/adr/README.md'))
            $content | Should -Match 'No records yet\.'
            $content | Should -Not -Match '## By area'
        }

        It 'formats an index from no records at all' {
            Format-AdrIndex -Records $null -Eol "`n" | Should -Match 'No records yet\.'
            Format-AdrIndex -Records @() -Eol "`n" | Should -Match 'No records yet\.'
        }

        It 'treats a missing docs/adr folder as no records, but still requires the guide' {
            Remove-Item -LiteralPath (Join-Path $root 'docs/adr') -Recurse

            $errors = [System.Collections.Generic.List[string]]::new()
            @(Get-AdrRecords -Errors $errors).Count | Should -Be 0
            $errors.Count | Should -Be 0

            Get-Errors { param($e) Test-AdrIndex -Records @() -Errors $e } | Should -Match 'docs/adr/README.md is missing'
        }
    }

    Context 'front matter' {
        It 'rejects a status outside the allowed set' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Get-AdrRecords -Errors $e } | Should -Match "status 'approved' is not one of"
        }

        It 'requires every required field' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Get-AdrRecords -Errors $e } | Should -Match "ADR-0002-missing-area.md: the required field 'area' is missing"
        }

        It 'rejects an area outside the allowed set' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Get-AdrRecords -Errors $e } |
                Should -Match "area 'frontend' is not one of core, api, build, testing, process, cross-cutting"
        }

        It 'rejects front matter it cannot parse' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Get-AdrRecords -Errors $e } | Should -Match 'ADR-0004-nested-front-matter.md:8: unsupported front matter'
        }

        It 'accepts the valid record in the bad set' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Get-AdrRecords -Errors $e } | Should -Not -Match 'ADR-0005'
        }

        It 'rejects a file name that carries no four-digit number' {
            $root = New-FixtureCopy -Name 'good'

            $adrDirectory = Join-Path $root 'docs/adr'
            Copy-Item -Path (Join-Path $adrDirectory 'ADR-0001-keep-an-accepted-decision.md') -Destination (Join-Path $adrDirectory 'not-numbered.md')

            Get-Errors { param($e) Get-AdrRecords -Errors $e } | Should -Match 'must be ADR-NNNN-kebab-case-title.md'
        }

        It 'rejects a numbered file name that lacks the ADR- prefix' {
            $root = New-FixtureCopy -Name 'good'

            $adrDirectory = Join-Path $root 'docs/adr'
            Rename-Item -LiteralPath (Join-Path $adrDirectory 'ADR-0002-keep-a-proposed-decision.md') -NewName '0002-keep-a-proposed-decision.md'

            Get-Errors { param($e) Get-AdrRecords -Errors $e } |
                Should -Match '0002-keep-a-proposed-decision.md: the file name must be ADR-NNNN-kebab-case-title.md'
        }

        It 'rejects an id that does not match the file name' {
            $root = New-FixtureCopy -Name 'good'

            $path = Join-Path $root 'docs/adr/ADR-0002-keep-a-proposed-decision.md'
            [IO.File]::WriteAllText($path, ([IO.File]::ReadAllText($path) -replace 'id: ADR-0002', 'id: ADR-0007'))

            Get-Errors { param($e) Get-AdrRecords -Errors $e } | Should -Match "id 'ADR-0007' does not match the file name; expected 'ADR-0002'"
        }
    }

    Context 'links' {
        It 'rejects a broken relative link' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Test-MarkdownLinks -Errors $e } | Should -Match "docs/README.md: broken relative link 'missing.md'"
        }

        It 'checks nested docs folders, .github and the root README' {
            New-FixtureCopy -Name 'good' | Out-Null

            Set-FixtureFile -RelativePath 'docs/standards/README.md' -Value "[gone](gone-standards.md)`n"
            Set-FixtureFile -RelativePath '.github/skills/adr/SKILL.md' -Value "[gone](gone-skill.md)`n"
            Set-FixtureFile -RelativePath 'README.md' -Value "[gone](gone-root.md)`n"

            $errors = Get-Errors { param($e) Test-MarkdownLinks -Errors $e }

            $errors | Should -Match 'gone-standards.md'
            $errors | Should -Match 'gone-skill.md'
            $errors | Should -Match 'gone-root.md'
        }

        It 'skips fixtures folders' {
            New-FixtureCopy -Name 'good' | Out-Null

            Set-FixtureFile -RelativePath '.github/scripts/example/fixtures/bad/README.md' -Value "[gone](gone-fixture.md)`n"

            Get-Errors { param($e) Test-MarkdownLinks -Errors $e } | Should -BeNullOrEmpty
        }

        It 'ignores links inside a fenced code block, absolute URLs and bare anchors' {
            $root = New-FixtureCopy -Name 'good'

            $readmePath = Join-Path $root 'docs/README.md'
            $content = [IO.File]::ReadAllText($readmePath)
            $content += "`n``````markdown`nAn example: [not a link](does-not-exist.md).`n```````n"
            $content += "[web](https://example.com/missing.md) and [anchor](#fixture-documents)`n"
            [IO.File]::WriteAllText($readmePath, $content)

            Get-Errors { param($e) Test-MarkdownLinks -Errors $e } | Should -BeNullOrEmpty
        }
    }

    Context 'instruction citations' {
        It 'rejects a citation of an ADR that is not accepted' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Test-InstructionCitations -Records (Get-AdrRecords -Errors $e) -Errors $e } |
                Should -Match ".github/instructions/library.instructions.md: cites ADR-0005, which is 'proposed' rather than 'accepted'"
        }

        It 'checks AGENTS.md and rejects a citation of an ADR that does not exist' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Test-InstructionCitations -Records (Get-AdrRecords -Errors $e) -Errors $e } |
                Should -Match 'AGENTS.md: cites ADR-0099, which does not exist'
        }

        It 'accepts a citation of an accepted ADR' {
            New-FixtureCopy -Name 'good' | Out-Null

            $errors = [System.Collections.Generic.List[string]]::new()
            Test-InstructionCitations -Records (Get-AdrRecords -Errors $errors) -Errors $errors | Should -Be 2
            $errors.Count | Should -Be 0
        }
    }

    Context 'document identifiers in code' {
        It 'rejects a PRD identifier in a code file' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Get-Errors { param($e) Test-BannedReferences -Errors $e } |
                Should -Match "src/Example.cs:5: the document identifier 'PRD-0001' is not allowed in code"
        }

        It 'scans code and configuration wherever it lives outside the documentation' {
            New-FixtureCopy -Name 'good' | Out-Null

            Set-FixtureFile -RelativePath 'Directory.Build.props' -Value "<!-- ADR-0001 -->`n"
            Set-FixtureFile -RelativePath '.editorconfig' -Value "# ADR-0001`n"
            Set-FixtureFile -RelativePath 'tests/Some.Tests/Some.Tests.csproj' -Value "<!-- PRD-0002 -->`n"

            $errors = Get-Errors { param($e) Test-BannedReferences -Errors $e }

            $errors | Should -Match 'Directory.Build.props:1'
            $errors | Should -Match '\.editorconfig:1'
            $errors | Should -Match 'tests/Some.Tests/Some.Tests.csproj:1'
        }

        It 'allows Markdown beside the code to cite an ADR' {
            New-FixtureCopy -Name 'good' | Out-Null

            Set-FixtureFile -RelativePath 'src/DEVELOPER.md' -Value "Operators are pure (ADR-0001).`n"

            Get-Errors { param($e) Test-BannedReferences -Errors $e } | Should -BeNullOrEmpty
        }

        It 'skips the documentation, build output and package folders' {
            New-FixtureCopy -Name 'good' | Out-Null

            foreach ($path in @(
                    'docs/example.json', '.github/workflows/build.yml',
                    'src/bin/Debug/app.json', 'src/obj/project.assets.json', 'node_modules/pkg/index.json',
                    'tests/TestResults/run.xml', '.vs/settings.json'
                )) {
                Set-FixtureFile -RelativePath $path -Value "PRD-0001`n"
            }

            Get-Errors { param($e) Test-BannedReferences -Errors $e } | Should -BeNullOrEmpty
        }
    }

    Context 'readme examples' {
        BeforeEach {
            New-FixtureCopy -Name 'good' | Out-Null

            $sample = "using Shop;`n`n// Create the machine.`nvar order = new Machine();`n`n// Fire.`norder.Fire();`norder.Ship();`n"
            Set-FixtureFile -RelativePath 'samples/Shop/Program.cs' -Value $sample
        }

        It 'accepts an example found in a sample, ignoring blank lines and whole-line comments' {
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`n// A different comment.`nvar order = new Machine();`norder.Fire();`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } | Should -BeNullOrEmpty
        }

        It 'accepts an example whose parts, between blank lines, come from different sample files' {
            Set-FixtureFile -RelativePath 'samples/Shop/Order.cs' -Value "namespace Shop;`n`ninternal enum Order`n{`n    Open`n}`n"
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`nvar order = new Machine();`n`ninternal enum Order`n{`n    Open`n}`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } | Should -BeNullOrEmpty
        }

        It 'reports the part that is not in a sample, by its first line' {
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`nvar order = new Machine();`n`n// A comment.`norder.Cancel();`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } |
                Should -BeExactly 'README.md:4: the C# example is not taken from a sample; no file under samples/ contains this part of it, line for line'
        }

        It 'checks the package readme as well as the root one' {
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`norder.Ship();`n```````n"
            Set-FixtureFile -RelativePath 'src/RxStateMachine/README.md' -Value "Text.`n`n``````cs`norder.Cancel();`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } |
                Should -BeExactly 'src/RxStateMachine/README.md:4: the C# example is not taken from a sample; no file under samples/ contains this part of it, line for line'
        }

        It 'rejects an example whose lines are in the sample but not consecutive' {
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`nvar order = new Machine();`norder.Ship();`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } | Should -Match '^README.md:2: the C# example is not taken from a sample'
        }

        It 'compares indentation and case exactly' {
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`n    order.Fire();`n```````n``````csharp`norder.fire();`n```````n"

            $errors = Get-Errors { param($e) Test-ReadmeExamples -Errors $e }

            $errors | Should -Match 'README.md:2:'
            $errors | Should -Match 'README.md:5:'
        }

        It 'ignores blocks in other languages and readmes outside the list' {
            Set-FixtureFile -RelativePath 'README.md' -Value "``````powershell`n./build.ps1`n```````n"
            Set-FixtureFile -RelativePath 'docs/guide/README.md' -Value "``````csharp`nvar nothing = 0;`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } | Should -BeNullOrEmpty
        }

        It 'rejects every example when there are no samples' {
            Remove-Item -LiteralPath (Join-Path $script:Root 'samples') -Recurse
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`norder.Fire();`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } | Should -Match 'README.md:2: the C# example is not taken from a sample'
        }

        It 'skips build output under the samples' {
            Set-FixtureFile -RelativePath 'samples/Shop/obj/Generated.cs' -Value "order.Cancel();`n"
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`norder.Cancel();`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } | Should -Match 'README.md:2: the C# example is not taken from a sample'
        }

        It 'tolerates a sample with no code' {
            Set-FixtureFile -RelativePath 'samples/Empty/Program.cs' -Value "// Nothing yet.`n"
            Set-FixtureFile -RelativePath 'README.md' -Value "``````csharp`norder.Fire();`n```````n"

            Get-Errors { param($e) Test-ReadmeExamples -Errors $e } | Should -BeNullOrEmpty
        }
    }

    Context 'the whole run' {
        It 'fails the bad set' {
            New-FixtureCopy -Name 'bad' | Out-Null

            Assert-ExitCode -Expected 1
        }
    }
}
