using Xunit;

namespace Trysac.WellArchitectedIacReview.Tests;

/// <summary>End-to-end tests of the command line and the reports.</summary>
public class CliTests
{
    private static (int Code, string Out, string Err) Exec(List<string> args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = Cli.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    [Theory]
    [InlineData("R01")]
    [InlineData("R02")]
    [InlineData("R03")]
    [InlineData("R04")]
    [InlineData("R05")]
    [InlineData("R06")]
    [InlineData("R07")]
    public void PositiveFixturesExitOneAndNegativeOnesDoNotReportTheRule(string rule)
    {
        var needle = "\"rule\": \"SK082-" + rule + "\"";
        foreach (var lang in new List<string> { "tf", "bicep" })
        {
            using var positive = Workspace.FromFixture(rule + "/" + lang + "-positive");
            var hit = Exec(new List<string> { "scan", positive.Root, "--format", "json" });
            Assert.Equal(1, hit.Code);
            Assert.Contains(needle, hit.Out, StringComparison.Ordinal);
            using var negative = Workspace.FromFixture(rule + "/" + lang + "-negative");
            var miss = Exec(new List<string> { "scan", negative.Root });
            Assert.DoesNotContain(needle, miss.Out, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void CleanModuleExitsZero()
    {
        foreach (var name in new List<string> { "clean/tf", "clean/bicep" })
        {
            using var ws = Workspace.FromFixture(name);
            var run = Exec(new List<string> { "scan", ws.Root });
            Assert.Equal(0, run.Code);
            Assert.Contains("\"finding_count\": 0", run.Out, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void MarkdownReportGroupsByPillar()
    {
        using var ws = Workspace.FromFixture("R03/tf-positive");
        var run = Exec(new List<string> { "scan", ws.Root, "--format=md", "--pillar=security" });
        Assert.Equal(1, run.Code);
        Assert.Contains("## Security", run.Out, StringComparison.Ordinal);
        Assert.Contains("[error] SK082-R03 `main.tf:2` aws_s3_bucket.logs", run.Out, StringComparison.Ordinal);
        Assert.DoesNotContain("## Cost", run.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkdownShowsNoFindingsForCleanPillars()
    {
        using var ws = Workspace.FromFixture("clean/tf");
        var run = Exec(new List<string> { "scan", ws.Root, "--format", "md" });
        Assert.Equal(0, run.Code);
        Assert.Contains("No findings.", run.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void OutputIsByteIdenticalAcrossRuns()
    {
        using var ws = Workspace.FromFixture("R04/bicep-positive");
        foreach (var format in new List<string> { "json", "md" })
        {
            var first = Exec(new List<string> { "scan", ws.Root, "--format", format });
            var second = Exec(new List<string> { "scan", ws.Root, "--format", format });
            Assert.Equal(first, second);
        }
    }

    [Fact]
    public void UsageErrorsExitTwo()
    {
        using var ws = Workspace.Empty();
        var cases = new List<List<string>>
        {
            new(),
            new() { "frobnicate" },
            new() { "scan" },
            new() { "scan", ws.Root, "--bogus" },
            new() { "scan", ws.Root, "--format" },
            new() { "scan", ws.Root, "extra" },
            new() { "scan", ws.Root, "--format", "xml" },
            new() { "scan", ws.Root, "--pillar", "speed" },
            new() { "scan", Path.Combine(ws.Root, "missing") },
        };
        foreach (var args in cases)
        {
            var run = Exec(args);
            Assert.Equal(2, run.Code);
            Assert.StartsWith("waiac: ", run.Err, StringComparison.Ordinal);
            Assert.Equal(string.Empty, run.Out);
        }
    }

    [Fact]
    public void UsageErrorPrintsTheUsageLine()
    {
        var run = Exec(new List<string>());
        Assert.Contains(Cli.UsageText, run.Err, StringComparison.Ordinal);
        Assert.Contains("waiac: usage:", run.Err, StringComparison.Ordinal);
    }

    [Fact]
    public void HelpExitsZero()
    {
        var run = Exec(new List<string> { "--help" });
        Assert.Equal(0, run.Code);
        Assert.Equal(Cli.UsageText + "\n", run.Out);
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => Cli.Run(null!, TextWriter.Null, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run(new List<string>(), null!, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run(new List<string>(), TextWriter.Null, null!));
        Assert.Throws<ArgumentNullException>(() => Report.ToJson(null!));
        Assert.Throws<ArgumentNullException>(() => Report.ToMarkdown(null!));
    }
}
