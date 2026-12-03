using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Trysac.WellArchitectedIacReview;

/// <summary>The SK082 rules. All checks are static text heuristics; nothing is executed.</summary>
public static class Rules
{
    /// <summary>Reliability pillar name.</summary>
    public const string PillarReliability = "reliability";

    /// <summary>Security pillar name.</summary>
    public const string PillarSecurity = "security";

    /// <summary>Cost pillar name.</summary>
    public const string PillarCost = "cost";

    /// <summary>Severity of findings that should block a release.</summary>
    public const string SeverityError = "error";

    /// <summary>Severity of findings that should be fixed soon.</summary>
    public const string SeverityWarning = "warning";

    private const RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex HaRx = Rx("""\bmulti_?az\s*[:=]\s*true\b|\bzone_?redundant\s*[:=]\s*true\b|\bavailability_type\s*=\s*"regional"|\breplicate_source_db\b|\bmode\s*[:=]\s*['"](?:zoneredundant|samezone)['"]|\breplica_?count\b""");

    private static readonly Regex BackupRx = Rx("""\b(?:backup_retention_period|backup_?retention_?days|retained_backups|retention_?days)\s*[:=]\s*[1-9]""");

    private static readonly Regex EncryptionRx = Rx("""\b(?:encrypted|storage_encrypted|infrastructure_encryption_enabled|requireinfrastructureencryption|enable_disk_encryption)\s*[:=]\s*true\b|\bkms_key_id\b|\bkms_key_arn\b|\bserver_side_encryption_configuration\b|\bcustomer_managed_key\b|\bdisk_encryption_set_id\b|\bdiskencryptionsetid\b|\bdefault_kms_key_name\b|\bencryption\s*[:=]?\s*\{""");

    private static readonly Regex PublicRx = Rx("""0\.0\.0\.0/0|::/0|\bsource_?address_?prefix(?:es)?\s*[:=]\s*\[?\s*['"]\*['"]|\bacl\s*=\s*"public-read|\bpublic_?network_?access(?:_enabled)?\s*[:=]\s*(?:true\b|['"]enabled['"])|\bpublicly_accessible\s*=\s*true\b|\ballow_?(?:nested_items_to_be_public|blob_public_access|blobpublicaccess)\s*[:=]\s*true\b""");

    private static readonly Regex OutboundRx = Rx("""\bdirection\s*[:=]\s*['"]outbound['"]|\btype\s*[:=]\s*['"]egress['"]""");

    private static readonly Regex TagRx = Rx("""\b(?:tags|labels)\b\s*[:={]""");

    private static readonly Regex EnvRx = Rx("""\b(?:environment|env|stage)\s*[:=]\s*['"]([^'"]+)['"]""");

    private static readonly Regex NonProdRx = Rx("""(?<![A-Za-z0-9])(?:dev|development|test|testing|staging|stage|qa|sandbox|nonprod|non-prod|uat)(?![A-Za-z0-9])""");

    private static readonly Regex SizeKeyRx = Rx("""\b(?:instance_class|instance_type|machine_type|vm_size|vmsize|size|sku_name|skuname)\s*[:=]\s*['"]([^'"]+)['"]""");

    private static readonly Regex AwsSizeRx = Rx("""\.(\d{1,3})xlarge\b""");

    private static readonly Regex MetalRx = Rx("""\.metal\b""");

    private static readonly Regex AzureSizeRx = Rx("""standard_[a-z]+(\d{1,3})""");

    private static readonly Regex GcpSizeRx = Rx("""-(?:standard|highmem|highcpu)-(\d{1,3})\b""");

    private static readonly Regex CompanionRx = Rx("""aws_s3_bucket\.([A-Za-z0-9_-]+)""");

    private static readonly HashSet<string> Databases = new(StringComparer.OrdinalIgnoreCase)
    {
        "aws_db_instance",
        "azurerm_postgresql_flexible_server",
        "azurerm_mysql_flexible_server",
        "azurerm_mssql_database",
        "google_sql_database_instance",
        "Microsoft.DBforPostgreSQL/flexibleServers",
        "Microsoft.DBforMySQL/flexibleServers",
        "Microsoft.Sql/servers/databases",
    };

    private static readonly HashSet<string> Storage = new(StringComparer.OrdinalIgnoreCase)
    {
        "aws_s3_bucket",
        "aws_ebs_volume",
        "aws_efs_file_system",
        "aws_db_instance",
        "azurerm_storage_account",
        "azurerm_managed_disk",
        "Microsoft.Storage/storageAccounts",
        "Microsoft.Compute/disks",
    };

    private static readonly HashSet<string> Monitorable = new(Databases, StringComparer.OrdinalIgnoreCase)
    {
        "aws_instance",
        "aws_lb",
        "azurerm_linux_virtual_machine",
        "azurerm_windows_virtual_machine",
        "Microsoft.Compute/virtualMachines",
        "google_compute_instance",
    };

    private static readonly HashSet<string> Taggable = new(Monitorable, StringComparer.OrdinalIgnoreCase)
    {
        "azurerm_kubernetes_cluster",
        "Microsoft.ContainerService/managedClusters",
        "aws_s3_bucket",
        "aws_ebs_volume",
        "aws_efs_file_system",
        "azurerm_storage_account",
        "azurerm_managed_disk",
        "Microsoft.Storage/storageAccounts",
        "Microsoft.Compute/disks",
    };

    private static readonly HashSet<string> Alarms = new(StringComparer.OrdinalIgnoreCase)
    {
        "aws_cloudwatch_metric_alarm",
        "azurerm_monitor_metric_alert",
        "azurerm_monitor_diagnostic_setting",
        "google_monitoring_alert_policy",
        "Microsoft.Insights/metricAlerts",
        "Microsoft.Insights/diagnosticSettings",
        "Microsoft.Insights/scheduledQueryRules",
    };

    /// <summary>Gets the pillars in report order.</summary>
    public static IReadOnlyList<string> Pillars { get; } = new ReadOnlyCollection<string>(new List<string> { PillarReliability, PillarSecurity, PillarCost });

    /// <summary>Gets the catalog of the seven rules.</summary>
    public static IReadOnlyList<RuleInfo> Catalog { get; } = new ReadOnlyCollection<RuleInfo>(new List<RuleInfo>
    {
        new("SK082-R01", PillarReliability, SeverityWarning, "Database without multi-AZ or replica", "Enable multi-AZ or zone redundancy, or add a read replica."),
        new("SK082-R02", PillarReliability, SeverityWarning, "No backup retention", "Set a backup retention of at least one day."),
        new("SK082-R03", PillarSecurity, SeverityError, "Unencrypted storage", "Enable encryption at rest, preferably with a customer managed key."),
        new("SK082-R04", PillarSecurity, SeverityError, "Open public access", "Restrict sources to known ranges and disable public network access."),
        new("SK082-R05", PillarCost, SeverityWarning, "No cost tags", "Add tags (labels on GCP) such as cost-center and environment."),
        new("SK082-R06", PillarCost, SeverityWarning, "Large size in non-production", "Use a smaller size outside production."),
        new("SK082-R07", PillarReliability, SeverityWarning, "No monitoring or alarm", "Add an alarm, metric alert or diagnostic setting for the resource."),
    });

    /// <summary>Evaluates every rule over the resources of one scan.</summary>
    /// <param name="resources">All resources of the scan, so cross-resource references can be resolved.</param>
    /// <returns>The findings, unsorted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resources"/> is null.</exception>
    /// <exception cref="RegexMatchTimeoutException">A pattern timed out.</exception>
    public static IReadOnlyList<Finding> Evaluate(IReadOnlyList<IacResource> resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        var findings = new List<Finding>();
        var companions = CompanionBuckets(resources);
        var alarmBodies = resources.Where(r => Alarms.Contains(r.Type)).Select(r => r.Body).ToList();
        foreach (var r in resources)
        {
            if (Databases.Contains(r.Type))
            {
                if (!HaRx.IsMatch(r.Body))
                {
                    Add(findings, "SK082-R01", r, "database has no multi-AZ, zone-redundant or replica configuration");
                }

                if (!BackupRx.IsMatch(r.Body))
                {
                    Add(findings, "SK082-R02", r, "database has no backup retention configured");
                }
            }

            if (Storage.Contains(r.Type) && !IsEncrypted(r, companions))
            {
                Add(findings, "SK082-R03", r, "storage has no encryption configured");
            }

            var open = FindPublic(r);
            if (open is not null)
            {
                Add(findings, "SK082-R04", r, "public access is open: " + Strings.Clip(open));
            }

            if (Taggable.Contains(r.Type) && !TagRx.IsMatch(r.Body))
            {
                Add(findings, "SK082-R05", r, "resource has no cost allocation tags");
            }

            var large = FindLargeSize(r);
            if (large is not null && IsNonProduction(r))
            {
                Add(findings, "SK082-R06", r, "non-production resource uses a large size: " + Strings.Clip(large));
            }

            if (Monitorable.Contains(r.Type) && !IsMonitored(r, alarmBodies))
            {
                Add(findings, "SK082-R07", r, "no alarm or diagnostic setting references this resource");
            }
        }

        return findings;
    }

    private static Regex Rx(string pattern) => new(pattern, Opt, RegexTimeout);

    private static void Add(List<Finding> findings, string id, IacResource r, string message)
    {
        var info = Catalog.First(c => c.Id == id);
        findings.Add(new Finding(info.Id, info.Pillar, info.Severity, r.File, r.Line, r.Address, message, info.Fix));
    }

    private static HashSet<string> CompanionBuckets(IReadOnlyList<IacResource> resources)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in resources)
        {
            if (!string.Equals(r.Type, "aws_s3_bucket_server_side_encryption_configuration", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (Match m in CompanionRx.Matches(r.Body))
            {
                names.Add(m.Groups[1].Value);
            }
        }

        return names;
    }

    private static bool IsEncrypted(IacResource r, HashSet<string> companions)
    {
        if (EncryptionRx.IsMatch(r.Body))
        {
            return true;
        }

        return string.Equals(r.Type, "aws_s3_bucket", StringComparison.OrdinalIgnoreCase) && companions.Contains(r.Name);
    }

    private static string? FindPublic(IacResource r)
    {
        if (r.Type.Contains("egress", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        foreach (Match m in PublicRx.Matches(r.Body))
        {
            if (!IsOutbound(r.Body, m.Index))
            {
                return m.Value.Trim();
            }
        }

        return null;
    }

    private static bool IsOutbound(string body, int position)
    {
        var open = -1;
        var depth = 0;
        for (var i = position - 1; i >= 0; i--)
        {
            if (body[i] == '}')
            {
                depth++;
            }
            else if (body[i] == '{')
            {
                if (depth == 0)
                {
                    open = i;
                    break;
                }

                depth--;
            }
        }

        var start = 0;
        var end = body.Length;
        var header = string.Empty;
        if (open >= 0)
        {
            start = open + 1;
            end = MatchClose(body, open);
            var lineStart = body.LastIndexOf('\n', open) + 1;
            header = body.Substring(lineStart, open - lineStart).Trim().Trim('"');
        }

        return header.EndsWith("egress", StringComparison.OrdinalIgnoreCase) || OutboundRx.IsMatch(body.AsSpan(start, end - start));
    }

    private static int MatchClose(string body, int open)
    {
        var depth = 0;
        for (var i = open; i < body.Length; i++)
        {
            if (body[i] == '{')
            {
                depth++;
            }
            else if (body[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return body.Length;
    }

    private static string? FindLargeSize(IacResource r)
    {
        foreach (Match m in SizeKeyRx.Matches(r.Body))
        {
            var value = m.Groups[1].Value;
            if (IsLarge(value))
            {
                return value;
            }
        }

        return null;
    }

    private static bool IsLarge(string value)
    {
        return MetalRx.IsMatch(value)
            || AtLeast(AwsSizeRx.Match(value), 2)
            || AtLeast(AzureSizeRx.Match(value), 8)
            || AtLeast(GcpSizeRx.Match(value), 8);
    }

    private static bool AtLeast(Match match, int minimum)
    {
        return match.Success
            && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            && n >= minimum;
    }

    private static bool IsNonProduction(IacResource r)
    {
        var env = EnvRx.Match(r.Body);
        if (env.Success)
        {
            return NonProdRx.IsMatch(env.Groups[1].Value);
        }

        return NonProdRx.IsMatch(r.Name) || NonProdRx.IsMatch(r.File);
    }

    private static bool IsMonitored(IacResource r, List<string> alarmBodies)
    {
        var pattern = r.IsBicep
            ? """(?<![\w.'"])""" + Regex.Escape(r.Name) + @"\b"
            : @"\b" + Regex.Escape(r.Type) + @"\." + Regex.Escape(r.Name) + @"\b";
        var rx = Rx(pattern);
        return alarmBodies.Any(b => rx.IsMatch(b));
    }
}
