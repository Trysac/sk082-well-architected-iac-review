# well-architected-iac-review

Review Terraform and Bicep files against the reliability, security and cost pillars: single points of failure, missing backups, public exposure, unencrypted storage, oversized resources. Offline: no network, no environment reads, the reviewed code is never executed.

Teams that write Terraform or Bicep want a review against these pillars without hiring an architect. The library reads `.tf` and `.bicep` files as text, applies seven heuristic rules (SK082-R01 to R07) and reports findings per pillar with a score.

## Install

```
dotnet add package Trysac.WellArchitectedIacReview
```

The package contains the library and the `Cli.Run` entry point. This repository does not produce a standalone `waiac` executable: a host project must call `Cli.Run`.

The lite skill in `skill/well-architected-iac-review/` needs no build. Its POSIX sh script `scripts/scan.sh` covers rules R03 to R05 using grep and awk only.

## Usage

```csharp
using Trysac.WellArchitectedIacReview;

var code = Cli.Run(
    new List<string> { "scan", "infra", "--format", "md" },
    Console.Out,
    Console.Error);
Console.WriteLine("exit code: " + code);
```

The arguments follow the grammar `scan DIR [--pillar reliability|security|cost] [--format json|md]`. A Markdown finding has this form:

```
- [error] SK082-R03 `main.tf:1` aws_s3_bucket.logs: storage has no encryption configured
  Fix: Enable encryption at rest, preferably with a customer managed key.
```

The rules are R01 database without multi-AZ or replica, R02 no backup retention, R03 unencrypted storage, R04 open public access, R05 no cost tags, R06 large size in non-production, R07 no alarm or diagnostic setting. Each rule is a text heuristic; see the caveats in [docs/SECURITY.md](docs/SECURITY.md).

## Public API

- `Cli.Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)` returns the exit code. `Cli.UsageText` holds the usage line.
- `Scanner.Scan(string directory, string? pillar)` reads a directory recursively and returns a `ScanResult`.
- `Scanner.ScanSources(IReadOnlyList<SourceFile> files, string? pillar)` reviews in-memory files.
- `IacParser.Parse(string path, string content)` returns the `IacResource` blocks of one file.
- `Rules.Evaluate(IReadOnlyList<IacResource> resources)` and `Rules.Catalog` expose the rules.
- `Report.ToJson(ScanResult)` and `Report.ToMarkdown(ScanResult)` render reports.
- `Text.Normalize(string)` throws `BlankInputException` for blank input.
- Errors derive from `WaiacException`, whose `Code` is one of `usage`, `not_found`, `invalid_pillar`, `file_too_large`, `too_many_files`, `too_many_resources`, `io_error`, `scan_timeout`.

Options: `--pillar` filters findings and scores to one pillar; `--format` selects `json` (default) or `md`. `--flag=value` is accepted.

Limits: at most 5000 files, 1 MiB per file, 20000 resources per scan, and a 2 second timeout per regular expression. Only `.tf` and `.bicep` files are read, as UTF-8. Directories named `.terraform`, `.git` and `node_modules` are skipped, and reparse points and system files are not followed.

Scores start at 100 per pillar and lose 20 per error and 10 per warning, never below 0.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | No findings |
| 1 | One or more findings |
| 2 | Usage error (bad flag, missing or unreadable directory, limit exceeded) |

Security notes and the threat model: [docs/SECURITY.md](docs/SECURITY.md).
