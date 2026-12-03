# Project record

## Objective

Teams that write Terraform or Bicep want a review against reliability, security and cost pillars without hiring an architect. The library reads `.tf` and `.bicep` files and reports findings per pillar with a score, offline and deterministically.

## Scope

- In scope: the public API documented in [README.md](../README.md): Terraform and Bicep parsing, rules SK082-R01 to R07, JSON and Markdown reports, the `Cli.Run` entry point with exit codes 0, 1 and 2, and the lite sh and awk scripts for R03 to R05.
- Out of scope: formal certification, CloudFormation, and runtime evaluation of infrastructure. Anything that needs dependencies or I/O without an accepted ADR.

## Timeline

| Date | Event |
|---|---|
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric | Value |
|---|---|
| Tokens (input / output) | 1279032 / 355638 |
| Hours (human) | pending measurement |
| Cost (USD) | 2.3934 |

## Factory run sk082 (measured from API usage)

| Date (UTC) | Phase | Model | Batch | Input | Output | Cache write | Cache read | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4358 | 128000 | 0 | 6009 | 0.6447 |
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4358 | 86631 | 0 | 6009 | 0.4378 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | no | 8 | 695 | 9209 | 63778 | 0.0364 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | no | 6 | 778 | 9274 | 45982 | 0.0356 |
| 2026-12-03 | fix-3 | claude-sonnet-5-5 | no | 16 | 2613 | 12983 | 151755 | 0.0738 |
| 2026-12-03 | fix-4 | claude-sonnet-5-5 | no | 6 | 1005 | 11471 | 49878 | 0.0437 |
| 2026-12-03 | audit | claude-sonnet-5-5 | no | 12 | 5106 | 41213 | 138075 | 0.1679 |
| 2026-12-03 | docs | claude-haiku-5-5 | no | 39889 | 9569 | 0 | 0 | 0.0088 |
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4925 | 103718 | 0 | 6009 | 0.5238 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | yes | 16 | 1707 | 40155 | 196424 | 0.0987 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | yes | 14 | 2739 | 40420 | 159009 | 0.1025 |
| 2026-12-03 | audit | claude-sonnet-5-5 | yes | 10 | 1690 | 43686 | 123291 | 0.1020 |
| 2026-12-03 | fix-3 | claude-sonnet-5-5 | yes | 18 | 2097 | 45508 | 240634 | 0.1135 |
| 2026-12-03 | docs | claude-haiku-5-5 | yes | 38543 | 9290 | 0 | 0 | 0.0043 |

Total: $2.3934. Prices: Anthropic list prices. Providers serve the current version of each model id, so the date tells which version answered; versions, launch stages and price sources per line are in the factory's model register (docs/MODELS.md).
