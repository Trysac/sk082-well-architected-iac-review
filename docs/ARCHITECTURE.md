# Architecture

## Purpose

`Trysac.WellArchitectedIacReview` is a .NET library with a command line entry point. It reviews Terraform and Bicep files against reliability, security and cost pillars: single points of failure, missing backups, public exposure, unencrypted storage, oversized resources. It is offline. The library has no NuGet dependencies; the package targets net10.0.

## Shape

```text
caller code --> Cli.Run / Scanner.Scan / Scanner.ScanSources
                    |
                    +-- Scanner: enumerates and reads .tf and .bicep files
                    +-- IacParser: finds resource blocks by regular expression and brace matching
                    +-- Rules: evaluates SK082-R01 to R07 over all resources
                    +-- Report: renders JSON or Markdown
```

- **Public API**: every `public` type and member of the assembly, including `Cli`, `Scanner`, `IacParser`, `Rules`, `Report`, `Text`, the records in `Models.cs` and `WaiacException`. `internal` types may change without a major version.
- **Parsing**: `IacParser` strips comments, then finds `resource` headers with compiled regular expressions and matches braces. It does not run a full HCL or Bicep grammar and does not resolve variables or modules.
- **Errors**: `WaiacException` carries a stable `Code`. `Cli.Run` writes errors to the error writer and returns exit code 2. Null arguments throw `ArgumentNullException`. `Text.Normalize` throws `BlankInputException`.
- **Side effects**: `Scanner.Scan` reads files from the given directory. `Cli.Run` writes only to the writers it receives. Nothing is executed and no network is used.

## Quality contract

The quality checks are the xUnit tests in `tests/`. See [TESTING.md](TESTING.md). This snapshot does not include a gate script or CI configuration.

## Decisions

No architecture decision records are included in this snapshot.
