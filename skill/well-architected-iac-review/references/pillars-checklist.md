# Checklist by pillar

## Reliability

- R01: every database has multi-AZ, zone redundancy or a replica.
- R02: every database has a backup retention of at least one day.
- R07: every database, virtual machine and load balancer has an alarm or diagnostic setting.

## Security

- R03: buckets, disks, file systems and database storage are encrypted at rest.
- R04: no `0.0.0.0/0`, `::/0` or source prefix `*` on inbound rules; no public network access or public blob access. Outbound rules are fine.

## Cost

- R05: every billable resource has tags (labels on GCP) such as cost-center and environment.
- R06: non-production resources do not use 2xlarge or larger sizes.
