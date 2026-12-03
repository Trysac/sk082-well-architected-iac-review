# Block-scoped text heuristics for Well-Architected rules over Terraform and Bicep

Status: accepted (generated, pending human review)

## Context

The review must cover Terraform and Bicep offline, deterministically and without executing code. An earlier attempt suppressed R04 for a whole resource when any outbound rule existed, which hid inbound open rules, and let regex timeouts escape as crashes. The fixtures could not use .tf or .bicep names in the repository.

## Decision

Parse resource blocks with a small brace matcher that ignores comments and string contents, then apply per-rule regexes to each resource body. R04 checks the innermost block around each match and ignores it only when that block is outbound or egress. Cross-resource rules (S3 encryption companion resources, R07 alarms) use references across the whole scan. Every regex has a timeout, and Scanner turns RegexMatchTimeoutException into a typed WaiacException with code scan_timeout. Fixtures are stored as .txt and restored in a temporary copy.

## Consequences

Terraform and Bicep give equivalent findings with no external parser or dependency. The checks are heuristics: variables, modules and counts are not evaluated, and alarms in other modules are missed. The library has no executable host of its own, so the waiac command is Cli.Run called from a host project.
