# Rules

All rules are text heuristics over resource blocks. They do not evaluate variables, modules or `count`. Findings point at the resource header line.

## SK082-R01

**What:** a database without multi-AZ, zone redundancy or a replica (reliability, warning). **Why:** one zone failure takes the database down. **Fix:** `multi_az = true`, `zone_redundant = true`, `highAvailability.mode: 'ZoneRedundant'` or a replica. **Caveat:** replicas declared as separate resources or in modules are not linked.

## SK082-R02

**What:** no backup retention of at least one day (reliability, warning). **Why:** no point-in-time recovery. **Fix:** `backup_retention_period`, `backup_retention_days` or `backupRetentionDays` greater than 0. **Caveat:** a value from a variable counts as missing.

## SK082-R03

**What:** storage (S3 bucket, EBS volume, EFS, RDS instance, Azure storage account or disk) without encryption (security, error). **Why:** data at rest is readable if media or snapshots leak. **Fix:** `storage_encrypted`, `encrypted = true`, a KMS key, an S3 encryption configuration resource, or an `encryption` block in Bicep. **Caveat:** Azure encrypts by default; the rule asks for an explicit declaration.

## SK082-R04

**What:** open public access: `0.0.0.0/0`, `::/0`, source prefix `*`, `public-read`, public network access enabled, `publicly_accessible = true`, public blob access (security, error). Outbound and egress rules are ignored: the innermost block around the match is checked, so an outbound rule never hides an inbound one. **Why:** exposes the resource to the internet. **Fix:** restrict sources and disable public access. **Caveat:** intentionally public endpoints such as a load balancer on 443 are reported.

## SK082-R05

**What:** a compute, database, storage or cluster resource without `tags` (or `labels`) (cost, warning). **Why:** spend cannot be allocated. **Fix:** add tags such as cost-center and environment. **Caveat:** provider-level default tags are not seen.

## SK082-R06

**What:** a size of 2xlarge or more, `.metal`, Azure `Standard_*` with 8 or more vCPUs, or GCP `standard`, `highmem`, `highcpu` with 8 or more, in a non-production resource (cost, warning). Non-production comes from an `environment`, `env` or `stage` value, otherwise from the resource name or file path (dev, test, staging, qa, sandbox, uat). **Fix:** use a smaller size outside production. **Caveat:** Azure database SKUs under a plain `name` key are not read.

## SK082-R07

**What:** a database, virtual machine or load balancer that no alarm, metric alert or diagnostic setting references (reliability, warning). **Fix:** add `aws_cloudwatch_metric_alarm`, `azurerm_monitor_metric_alert`, a diagnostic setting, or `Microsoft.Insights/metricAlerts`. **Caveat:** alarms in other modules are not seen.
