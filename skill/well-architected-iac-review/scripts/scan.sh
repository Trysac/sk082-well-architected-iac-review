#!/bin/sh
# Lite review of Terraform and Bicep files: SK082-R03, R04 and R05. Reads files only.
# Usage: sh scan.sh DIR   Output: file:line: RULE message. Exit 0 none, 1 findings, 2 usage.
if [ "$#" -ne 1 ] || [ ! -d "$1" ]; then
  echo "usage: scan.sh DIR" >&2
  exit 2
fi
script_dir=$(dirname "$0")
out=$(find "$1" -type f \( -name '*.tf' -o -name '*.bicep' \) -not -path '*/.terraform/*' -not -path '*/.git/*' -exec awk -f "$script_dir/iac-lite.awk" {} + | sort)
if [ -n "$out" ]; then
  printf '%s\n' "$out"
  exit 1
fi
exit 0
