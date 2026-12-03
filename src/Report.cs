using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Trysac.WellArchitectedIacReview;

/// <summary>Renders scan results as JSON or Markdown with a stable layout.</summary>
public static class Report
{
    /// <summary>Renders the result as indented JSON ending with a newline.</summary>
    /// <param name="result">The scan result.</param>
    /// <returns>The JSON text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
    public static string ToJson(ScanResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            w.WriteStartObject();
            w.WriteNumber("files_scanned", result.FilesScanned);
            w.WriteNumber("finding_count", result.Findings.Count);
            w.WriteStartArray("scores");
            foreach (var s in result.Scores)
            {
                w.WriteStartObject();
                w.WriteString("pillar", s.Pillar);
                w.WriteNumber("score", s.Score);
                w.WriteNumber("findings", s.Findings);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteStartArray("findings");
            foreach (var f in result.Findings)
            {
                w.WriteStartObject();
                w.WriteString("rule", f.Rule);
                w.WriteString("pillar", f.Pillar);
                w.WriteString("severity", f.Severity);
                w.WriteString("file", f.File);
                w.WriteNumber("line", f.Line);
                w.WriteString("resource", f.Resource);
                w.WriteString("message", f.Message);
                w.WriteString("fix", f.Fix);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    /// <summary>Renders the result as Markdown, findings grouped by pillar and ordered by severity.</summary>
    /// <param name="result">The scan result.</param>
    /// <returns>The Markdown text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
    public static string ToMarkdown(ScanResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var sb = new StringBuilder();
        sb.Append("# Well-Architected IaC review\n\n");
        sb.Append("Files scanned: ").Append(Inv(result.FilesScanned)).Append('\n');
        sb.Append("Findings: ").Append(Inv(result.Findings.Count)).Append("\n\n");
        sb.Append("## Scores\n\n| Pillar | Score | Findings |\n|---|---|---|\n");
        foreach (var s in result.Scores)
        {
            sb.Append("| ").Append(s.Pillar).Append(" | ").Append(Inv(s.Score)).Append(" | ").Append(Inv(s.Findings)).Append(" |\n");
        }

        foreach (var s in result.Scores)
        {
            sb.Append("\n## ").Append(char.ToUpperInvariant(s.Pillar[0])).Append(s.Pillar[1..]).Append("\n\n");
            var items = result.Findings
                .Where(f => f.Pillar == s.Pillar)
                .OrderBy(f => f.Severity == Rules.SeverityError ? 0 : 1)
                .ThenBy(f => f.File, StringComparer.Ordinal)
                .ThenBy(f => f.Line)
                .ToList();
            if (items.Count == 0)
            {
                sb.Append("No findings.\n");
            }

            foreach (var f in items)
            {
                sb.Append("- [").Append(f.Severity).Append("] ").Append(f.Rule).Append(" `").Append(f.File).Append(':').Append(Inv(f.Line)).Append("` ")
                    .Append(f.Resource).Append(": ").Append(f.Message).Append("\n  Fix: ").Append(f.Fix).Append('\n');
            }
        }

        return sb.ToString();
    }

    private static string Inv(int value) => value.ToString(CultureInfo.InvariantCulture);
}
