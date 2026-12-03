# Usage

```
waiac scan DIR [--pillar reliability|security|cost] [--format json|md]
```

- `DIR` is scanned recursively for `.tf` and `.bicep` files. The folders `.terraform`, `.git` and `node_modules` and symbolic links are skipped.
- `--pillar` keeps one pillar in findings and scores.
- `--format` is `json` (default) or `md`. Both are byte-identical across runs on the same input.
- `waiac --help` prints the usage line and exits 0.

`waiac` is implemented by `Cli.Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)` and returns the exit code. The library has no executable project of its own: a host project calls `Cli.Run` from `Main`.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | No findings |
| 1 | Findings (any severity) |
| 2 | Usage error or input error; the message is `waiac: CODE: text` on the error stream |

## Limits

At most 5000 files, 1 MiB per file and 20000 resources per scan; each regex has a 2 second timeout. Exceeding a limit is exit code 2.

## Output

JSON has `files_scanned`, `finding_count`, `scores` (pillar, score, findings) and `findings` (rule, pillar, severity, file, line, resource, message, fix). A pillar score is 100 minus 20 per error and 10 per warning, never below 0. Markdown groups findings by pillar, errors first.
