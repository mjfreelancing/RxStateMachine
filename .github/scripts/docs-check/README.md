# Scripts: docs-check

Validates the documentation set and regenerates the ADR index. The repository has no CI yet, so it is
run by hand before a change is offered for review, and by the `adr` and `prd-delivery` skills.

## What it checks

- **ADR front matter** — every file in `Docs/adr/` except `README.md` must be named
  `ADR-NNNN-kebab-case-title.md` and carry `id`, `title`, `status`, `date` (`yyyy-mm-dd`) and `area`,
  with the `id` matching the file number. `status` is one of `proposed`, `accepted`, `rejected`,
  `deprecated` or `superseded`; `area` is one of `core`, `api`, `build`, `testing`, `process` or
  `cross-cutting`. Front matter is limited to flat `key: value` pairs and simple lists, because the
  script parses it without a YAML library; anything else is an error.
- **The generated index** — the block between `<!-- BEGIN GENERATED INDEX -->` and
  `<!-- END GENERATED INDEX -->` in `Docs/adr/README.md` must match what the script generates from the
  front matter: sections by area, by status and by related PRD. With no ADRs the index says
  "No records yet."
- **Relative links** — every Markdown link in `Docs/` and `.github/` (recursively) and in the root
  `README.md` must resolve. Links inside fenced code blocks, absolute URLs and bare anchors are ignored.
- **Instruction citations** — an `ADR-NNNN` in `.github/instructions/` or `.github/copilot-instructions.md`
  must name an ADR that exists and is `accepted`.
- **Document identifiers in code** — a `PRD-NNNN` or `ADR-NNNN` in a code or configuration file
  (`.cs`, `.csproj`, `.props`, `.targets`, `.json`, `.yml`, `.editorconfig`, `.ps1` and similar; the full
  list is in the script) is an error wherever the file lives, because the source layout is not fixed.
  Markdown is exempt, so a developer guide beside the code may cite an ADR.

Never checked: any `fixtures/` folder (its documents are broken on
purpose), and — for the code scan — `.git/`, `Docs/`, `.github/` and any `bin/`, `obj/`,
`node_modules/`, `TestResults/`, `.vs/` or `.idea/` folder.

## Running it

Run from the repository root with PowerShell 7:

```powershell
pwsh ./.github/scripts/docs-check/docs-check.ps1
```

| Mode                 | Flags     | Effect                                                                             |
| -------------------- | --------- | ---------------------------------------------------------------------------------- |
| Check                | none      | Reports errors; changes nothing. Exit code 1 when anything fails.                  |
| Regenerate the index | `-Update` | Rewrites the generated block in `Docs/adr/README.md`, then checks everything else. |

`-Root <path>` checks a different repository root (the default is three folders above the script).

## Tests

[Pester](https://pester.dev/) 5, against the fixtures in `fixtures/good` and `fixtures/bad`:

```powershell
Invoke-Pester -Path ./.github/scripts/docs-check/docs-check.Tests.ps1 -Output Detailed
```

Each test copies a fixture to a temporary folder first, so `-Update` and the edits the tests make never
touch a tracked file. The good fixture's index is committed already generated; after changing its ADRs,
regenerate it with `pwsh ./.github/scripts/docs-check/docs-check.ps1 -Root ./.github/scripts/docs-check/fixtures/good -Update`.

Keep usage guidance in this README and behaviour rules in `docs-check.ps1`.
