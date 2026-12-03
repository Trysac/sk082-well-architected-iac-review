---
name: well-architected-iac-review
description: "Review Terraform and Bicep files against reliability, security and cost pillars: single points of failure, missing backups, public exposure, unencrypted storage, oversized resources. Offline. Use when reviewing Terraform or Bicep architecture before production."
---

# Well-Architected IaC review (lite)

Reviews infrastructure code you own. Nothing is executed and nothing leaves the machine.

## When to use

- "review my Terraform/Bicep architecture", "well-architected"
- before moving a stack to production
- reviewing infrastructure modules

## Agent flow

1. Locate the `.tf` and `.bicep` files.
2. Run `sh scripts/scan.sh DIR`. It prints `file:line: RULE message` and exits 0 (no findings), 1 (findings) or 2 (usage error). It covers R03 unencrypted storage, R04 open public access and R05 no cost tags.
3. Walk `references/pillars-checklist.md` by hand for the other rules (R01, R02, R06, R07).
4. Group findings by pillar and order them by severity and impact.
5. Propose code changes for each finding.
6. Write a Markdown report with a score per pillar (100 minus 20 per error, 10 per warning).

The scripts are heuristics: a finding is a prompt to look, not a verdict.
