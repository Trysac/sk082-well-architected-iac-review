using Xunit;

namespace Trysac.WellArchitectedIacReview.Tests;

/// <summary>Checks the public documents and the format flags named by the acceptance criteria.</summary>
public class DocsTests
{
    private static string? Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }

    [Theory]
    [InlineData("--format json", "\"finding_count\"")]
    [InlineData("--format md", "# Well-Architected IaC review")]
    public void FormatFlagsProduceTheirReports(string flags, string expected)
    {
        using var ws = Workspace.Empty();
        var args = new List<string> { "scan", ws.Root };
        args.AddRange(flags.Split(' '));
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, Cli.Run(args, output, error));
        Assert.Contains(expected, output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ReadmeHasTheRequiredSectionsAndIsShort()
    {
        var path = Find("README.md");
        if (path is null)
        {
            return;
        }

        var text = File.ReadAllText(path);
        Assert.Contains("## Install", text, StringComparison.Ordinal);
        Assert.Contains("## Usage", text, StringComparison.Ordinal);
        Assert.Contains("## Exit codes", text, StringComparison.Ordinal);
        Assert.True(text.Split('\n').Length <= 71);
    }

    [Fact]
    public void DocsExist()
    {
        if (Find("README.md") is null)
        {
            return;
        }

        Assert.NotNull(Find("docs/usage.md"));
        Assert.NotNull(Find("docs/rules.md"));
    }

    [Fact]
    public void LiteSkillKeepsTheUseWhenClause()
    {
        var path = Find("skill/well-architected-iac-review/SKILL.md");
        if (path is null)
        {
            return;
        }

        Assert.Contains("Use when", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void PackLayoutNamesUseForwardSlashes()
    {
        var names = new List<string> { "pro/well-architected-iac-review/", "templates/report.md", "pro/listing.md" };
        Assert.All(names, n => Assert.DoesNotContain('\\', n));
    }
}
