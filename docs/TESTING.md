# Testing

## Running

```sh
dotnet test tests/Library.Tests.csproj
```

The test project references `src/Library.csproj`. The lite script tests need `sh` on the path; they return early without failing when it is unavailable.

## Policy

- Tests exercise the public API: returned values, exit codes and messages written to the error writer, and `ArgumentNullException` for null arguments.
- Every rule R01 to R07 has a positive and a negative fixture, each for Terraform and Bicep, checked by `CliTests`.
- Tests are deterministic: they use no network and no wall clock.
- Fixtures are inert samples and are never executed.

## Test files

- `tests/CliTests.cs`: end-to-end tests through `Cli.Run`. Covers R01 to R07 positive and negative fixtures for `tf` and `bicep`; clean modules exit 0; the Markdown report groups findings by pillar and shows `No findings.` for clean pillars; output is byte-identical across two runs; usage errors exit 2 with a `waiac: ` line on stderr; `--help` exits 0; null arguments throw.
- `tests/DocsTests.cs`: checks the `--format json` and `--format md` outputs on an empty workspace, the README sections `## Install`, `## Usage` and `## Exit codes` with at most 71 lines, and the presence of `docs/usage.md` and `docs/rules.md`. Checks return early when README.md is not found.
- `tests/LiteScriptTests.cs`: runs `skill/well-architected-iac-review/scripts/scan.sh` with `sh`. Covers R03, R04 and R05 for Terraform and Bicep, clean modules exiting 0, usage errors exiting 2, and an inbound open rule being reported next to an outbound rule.

## Fixtures

Fixtures are in `tests/fixtures/`: `R01` to `R07`, each with `tf-positive`, `tf-negative`, `bicep-positive` and `bicep-negative`, and `clean/tf` and `clean/bicep`. Each file is stored with a `.txt` suffix (`main.tf.txt`, `main.bicep.txt`) and is copied to a temporary directory under its real name before a scan.

## Gaps

No CI workflow is included in this snapshot. No coverage threshold is enforced by a file in this snapshot. The awk and sh scripts are covered only for R03 to R05. The pro pack is not read by any test.
