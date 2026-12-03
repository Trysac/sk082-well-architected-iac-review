using System.Text;
using System.Text.RegularExpressions;

namespace Trysac.WellArchitectedIacReview;

/// <summary>Extracts resource blocks from Terraform and Bicep text without executing anything.</summary>
public static class IacParser
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex TerraformHeader = new(
        """^[ \t]*resource[ \t]+"([^"]+)"[ \t]+"([^"]+)"[ \t]*\{""",
        RegexOptions.Multiline | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex BicepHeader = new(
        """^[ \t]*resource[ \t]+([A-Za-z_]\w*)[ \t]+'([^'@]+)(?:@[^']*)?'[ \t]*=[ \t]*(?:if[ \t]*\([^)\r\n]*\)[ \t]*|\[[ \t]*for[ \t][^{\r\n]*)?\{""",
        RegexOptions.Multiline | RegexOptions.CultureInvariant,
        RegexTimeout);

    /// <summary>Parses the resource blocks of one file.</summary>
    /// <param name="path">File path; a .bicep extension selects Bicep, anything else Terraform.</param>
    /// <param name="content">File text.</param>
    /// <returns>The resources in source order.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="RegexMatchTimeoutException">The header search timed out.</exception>
    public static IReadOnlyList<IacResource> Parse(string path, string content)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(content);
        var bicep = path.EndsWith(".bicep", StringComparison.OrdinalIgnoreCase);
        var text = StripComments(content, bicep);
        var header = bicep ? BicepHeader : TerraformHeader;
        var resources = new List<IacResource>();
        var position = 0;
        var counted = 0;
        var line = 1;
        while (position < text.Length)
        {
            var match = header.Match(text, position);
            if (!match.Success)
            {
                break;
            }

            for (; counted < match.Index; counted++)
            {
                if (text[counted] == '\n')
                {
                    line++;
                }
            }

            var open = match.Index + match.Length - 1;
            var close = FindClose(text, open, bicep);
            var body = text.Substring(open + 1, close - open - 1);
            var type = bicep ? match.Groups[2].Value : match.Groups[1].Value;
            var name = bicep ? match.Groups[1].Value : match.Groups[2].Value;
            resources.Add(new IacResource(path, line, type, name, body, bicep));
            position = Math.Min(text.Length, close + 1);
        }

        return resources;
    }

    private static string StripComments(string content, bool bicep)
    {
        var quote = bicep ? '\'' : '"';
        var sb = new StringBuilder(content.Length);
        var inString = false;
        for (var i = 0; i < content.Length; i++)
        {
            var c = content[i];
            if (inString)
            {
                sb.Append(c);
                if (c == '\\' && i + 1 < content.Length)
                {
                    i++;
                    sb.Append(content[i]);
                }
                else if (c == quote || c == '\n')
                {
                    inString = false;
                }

                continue;
            }

            if (c == quote)
            {
                inString = true;
                sb.Append(c);
                continue;
            }

            var next = i + 1 < content.Length ? content[i + 1] : '\0';
            if ((c == '#' && !bicep) || (c == '/' && next == '/'))
            {
                while (i + 1 < content.Length && content[i + 1] != '\n')
                {
                    i++;
                }

                continue;
            }

            if (c == '/' && next == '*')
            {
                i += 2;
                while (i < content.Length && !(content[i] == '*' && i + 1 < content.Length && content[i + 1] == '/'))
                {
                    if (content[i] == '\n')
                    {
                        sb.Append('\n');
                    }

                    i++;
                }

                i++;
                continue;
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static int FindClose(string text, int open, bool bicep)
    {
        var quote = bicep ? '\'' : '"';
        var depth = 0;
        var inString = false;
        for (var i = open; i < text.Length; i++)
        {
            var c = text[i];
            if (inString)
            {
                if (c == '\\')
                {
                    i++;
                }
                else if (c == quote || c == '\n')
                {
                    inString = false;
                }

                continue;
            }

            if (c == quote)
            {
                inString = true;
            }
            else if (c == '{')
            {
                depth++;
            }
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return text.Length;
    }
}
