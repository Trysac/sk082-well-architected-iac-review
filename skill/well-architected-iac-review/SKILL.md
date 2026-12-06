---
name: well-architected-iac-review
description: "Review Terraform and Bicep files against reliability, security and cost pillars: single points of failure, missing backups, public exposure, unencrypted storage, oversized resources. Offline. Use when reviewing Terraform or Bicep architecture before production."
metadata:
  version: "1.0.0"
---

# Well-Architected IaC review (lite)

Reviews infrastructure code you own. Nothing is executed and nothing leaves the machine.

## When to use

- "review my Terraform/Bicep architecture", "well-architected"
- before moving a stack to production
- reviewing infrastructure modules

## When NOT to use

- A specific plan with deletes and replacements: use terraform-plan-review.
- Secrets in the IaC: use iac-secrets-review.
- Cost of a pending change: use iac-cost-impact-review.
- Kubernetes manifests or Helm charts: use k8s-manifest-review or helm-chart-review.
- A formal provider Well-Architected review: this is an offline file check against three pillars, not the provider tool.

## Agent flow

1. Locate the `.tf` and `.bicep` files.
2. Run `sh scripts/scan.sh DIR`. It prints `file:line: RULE message` and exits 0 (no findings), 1 (findings) or 2 (usage error). It covers R03 unencrypted storage, R04 open public access and R05 no cost tags.
3. Walk `references/pillars-checklist.md` by hand for the other rules (R01, R02, R06, R07).
4. Group findings by pillar and order them by severity and impact.
5. Propose code changes for each finding.
6. Write a Markdown report with a score per pillar (100 minus 20 per error, 10 per warning).

The scripts are heuristics: a finding is a prompt to look, not a verdict.
