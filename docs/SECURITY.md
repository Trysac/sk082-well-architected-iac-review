# Security notes

## Threat model

`Trysac.WellArchitectedIacReview` reads files from a directory chosen by the caller. It does not execute the reviewed code, make network calls or read environment variables.

### Defended

- **Code execution**: the reviewed Terraform and Bicep text is only matched with regular expressions and is never run.
- **Network and environment**: the library and the lite scripts make no network calls and read no environment variables.
- **Symbolic links and reparse points**: skipped during enumeration (`ReparsePoint` and `System` attributes are excluded).
- **Resource exhaustion**: at most 5000 files, 1 MiB per file and 20000 resources per scan; each regular expression has a 2 second timeout, and a timeout becomes `WaiacException` with code `scan_timeout`, so `Cli.Run` returns exit code 2.
- **Untrusted input**: invalid input raises explicit exceptions with stable codes; errors are clipped to 60 characters when echoed.
- **Dependencies**: the library has no NuGet dependencies; test packages are pinned in `tests/packages.lock.json`.

### Not defended

- **Accuracy**: the rules are static text heuristics. They can miss problems (false negatives) and report resources that are configured correctly (false positives). Variables, modules, locals and provider defaults are not resolved.
- **Confidentiality of input**: values such as a size or a rule source address are copied into finding messages, clipped to 60 characters. Reports can therefore contain text from the reviewed files.
- **Hostile files at the limits**: a scan may still take up to the configured limits in time and memory.
- **Lite scripts**: the sh and awk scripts use grep and awk patterns and have fewer checks than the library.
- **Supply chain of the build**: this snapshot contains no CI workflow, dependency audit or secret scan configuration.

To report a vulnerability, see [SECURITY.md](../SECURITY.md).
