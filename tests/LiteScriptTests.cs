using System.ComponentModel;
using System.Diagnostics;
using Xunit;

namespace Trysac.WellArchitectedIacReview.Tests;

/// <summary>Runs the lite sh and awk scripts (no CLI needed); skipped silently when sh is unavailable.</summary>
public class LiteScriptTests
{
    private static string? FindScript()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "skill", "well-architected-iac-review", "scripts", "scan.sh");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }

    private static (int Code, string Out)? Run(List<string> args)
    {
        var script = FindScript();
        if (script is null)
        {
            return null;
        }

        var info = new ProcessStartInfo("sh")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        info.ArgumentList.Add(script);
        foreach (var arg in args)
        {
            info.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(info);
            if (process is null)
            {
                return null;
            }

            var text = process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            return (process.ExitCode, text);
        }
        catch (Win32Exception)
        {
            return null;
        }
    }

    [Theory]
    [InlineData("R03")]
    [InlineData("R04")]
    [InlineData("R05")]
    public void LiteScriptsFindTheirRulesInTerraformAndBicep(string rule)
    {
        foreach (var lang in new List<string> { "tf", "bicep" })
        {
            using var positive = Workspace.FromFixture(rule + "/" + lang + "-positive");
            var hit = Run(new List<string> { positive.Root });
            if (hit is null)
            {
                return;
            }

            Assert.Equal(1, hit.Value.Code);
            Assert.Contains("SK082-" + rule, hit.Value.Out, StringComparison.Ordinal);
            using var negative = Workspace.FromFixture(rule + "/" + lang + "-negative");
            var miss = Run(new List<string> { negative.Root });
            Assert.DoesNotContain("SK082-" + rule, miss!.Value.Out, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void LiteScriptsExitZeroOnCleanModulesAndTwoOnUsageErrors()
    {
        foreach (var name in new List<string> { "clean/tf", "clean/bicep" })
        {
            using var ws = Workspace.FromFixture(name);
            var clean = Run(new List<string> { ws.Root });
            if (clean is null)
            {
                return;
            }

            Assert.Equal(0, clean.Value.Code);
        }

        Assert.Equal(2, Run(new List<string>())!.Value.Code);
    }

    [Fact]
    public void LiteScriptKeepsInboundOpenRuleNextToOutboundRule()
    {
        using var ws = Workspace.Empty();
        ws.Write("main.tf", "resource \"azurerm_network_security_group\" \"web\" {\n  security_rule {\n    direction = \"Outbound\"\n    source_address_prefix = \"*\"\n  }\n  security_rule {\n    direction = \"Inbound\"\n    source_address_prefix = \"*\"\n  }\n}\n");
        var run = Run(new List<string> { ws.Root });
        if (run is null)
        {
            return;
        }

        Assert.Equal(1, run.Value.Code);
        Assert.Contains("main.tf:7: SK082-R04", run.Value.Out, StringComparison.Ordinal);
    }
}
