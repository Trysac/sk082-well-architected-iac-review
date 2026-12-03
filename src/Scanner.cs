using System.Text;
using System.Text.RegularExpressions;

namespace Trysac.WellArchitectedIacReview;

/// <summary>Reads Terraform and Bicep files and reviews them against the SK082 rules. Offline and deterministic.</summary>
public static class Scanner
{
    /// <summary>Maximum number of files per scan.</summary>
    public const int MaxFiles = 5000;

    /// <summary>Maximum size of one file in bytes.</summary>
    public const long MaxFileBytes = 1_048_576;

    /// <summary>Maximum number of resources per scan.</summary>
    public const int MaxResources = 20000;

    private static readonly HashSet<string> SkippedDirectories = new(StringComparer.Ordinal) { ".terraform", ".git", "node_modules" };

    /// <summary>Scans a directory recursively for .tf and .bicep files.</summary>
    /// <param name="directory">Directory to scan.</param>
    /// <param name="pillar">Optional pillar filter: reliability, security or cost.</param>
    /// <returns>The scan result.</returns>
    /// <exception cref="WaiacException">Invalid input, a limit is exceeded, a file cannot be read or analysis times out.</exception>
    public static ScanResult Scan(string directory, string? pillar)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new WaiacException("usage", "a directory is required");
        }

        if (!Directory.Exists(directory))
        {
            throw new WaiacException("not_found", "directory not found: " + Strings.Clip(directory));
        }

        ValidatePillar(pillar);
        var files = new List<SourceFile>();
        try
        {
            var root = Path.GetFullPath(directory);
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System,
            };
            var paths = Directory.EnumerateFiles(root, "*", options)
                .Select(p => Path.GetRelativePath(root, p).Replace('\\', '/'))
                .Where(IsIacFile)
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();
            if (paths.Count > MaxFiles)
            {
                throw new WaiacException("too_many_files", "more than " + MaxFiles.ToString(System.Globalization.CultureInfo.InvariantCulture) + " IaC files");
            }

            foreach (var relative in paths)
            {
                var full = Path.Combine(root, relative);
                if (new FileInfo(full).Length > MaxFileBytes)
                {
                    throw new WaiacException("file_too_large", "file exceeds the size limit: " + Strings.Clip(relative));
                }

                files.Add(new SourceFile(relative, File.ReadAllText(full, Encoding.UTF8)));
            }
        }
        catch (IOException ex)
        {
            throw new WaiacException("io_error", "cannot read the directory", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new WaiacException("io_error", "access denied while reading the directory", ex);
        }

        return ScanSources(files, pillar);
    }

    /// <summary>Reviews in-memory sources.</summary>
    /// <param name="files">The files.</param>
    /// <param name="pillar">Optional pillar filter.</param>
    /// <returns>The scan result.</returns>
    /// <exception cref="WaiacException">Invalid pillar, too many resources or analysis timeout.</exception>
    public static ScanResult ScanSources(IReadOnlyList<SourceFile> files, string? pillar)
    {
        ArgumentNullException.ThrowIfNull(files);
        ValidatePillar(pillar);
        try
        {
            var resources = new List<IacResource>();
            foreach (var file in files.OrderBy(f => f.Path, StringComparer.Ordinal))
            {
                resources.AddRange(IacParser.Parse(file.Path, file.Content));
                if (resources.Count > MaxResources)
                {
                    throw new WaiacException("too_many_resources", "too many resources in one scan");
                }
            }

            var findings = Rules.Evaluate(resources)
                .Where(f => pillar is null || f.Pillar == pillar)
                .OrderBy(f => f.File, StringComparer.Ordinal)
                .ThenBy(f => f.Line)
                .ThenBy(f => f.Rule, StringComparer.Ordinal)
                .ToList();
            IReadOnlyList<string> wanted = pillar is null ? Rules.Pillars : new List<string> { pillar };
            var scores = wanted.Select(p =>
            {
                var items = findings.Where(f => f.Pillar == p).ToList();
                var penalty = items.Sum(f => f.Severity == Rules.SeverityError ? 20 : 10);
                return new PillarScore(p, Math.Max(0, 100 - penalty), items.Count);
            }).ToList();
            return new ScanResult(files.Count, findings, scores);
        }
        catch (RegexMatchTimeoutException ex)
        {
            throw new WaiacException("scan_timeout", "analysis timed out", ex);
        }
    }

    private static void ValidatePillar(string? pillar)
    {
        if (pillar is not null && !Rules.Pillars.Contains(pillar))
        {
            throw new WaiacException("invalid_pillar", "unknown pillar: " + Strings.Clip(pillar));
        }
    }

    private static bool IsIacFile(string relative)
    {
        if (!relative.EndsWith(".tf", StringComparison.OrdinalIgnoreCase) && !relative.EndsWith(".bicep", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !relative.Split('/').Any(segment => SkippedDirectories.Contains(segment));
    }
}
