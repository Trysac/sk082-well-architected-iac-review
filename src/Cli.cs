namespace Trysac.WellArchitectedIacReview;

/// <summary>The <c>waiac</c> command line: <c>waiac scan DIR [--pillar P] [--format json|md]</c>.</summary>
public static class Cli
{
    /// <summary>One-line usage text.</summary>
    public const string UsageText = "usage: waiac scan DIR [--pillar reliability|security|cost] [--format json|md]";

    /// <summary>Runs the command line.</summary>
    /// <param name="args">Arguments without the program name.</param>
    /// <param name="output">Receives the report.</param>
    /// <param name="error">Receives error messages.</param>
    /// <returns>0 without findings, 1 with findings, 2 on a usage or input error.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        try
        {
            return Execute(args, output);
        }
        catch (WaiacException ex)
        {
            error.Write("waiac: " + ex.Code + ": " + ex.Message + "\n");
            if (ex.Code == "usage")
            {
                error.Write(UsageText + "\n");
            }

            return 2;
        }
    }

    private static WaiacException Usage(string message) => new("usage", message);

    private static int Execute(IReadOnlyList<string> args, TextWriter output)
    {
        if (args.Count == 0)
        {
            throw Usage("a command is required");
        }

        var command = args[0];
        if (command is "--help" or "-h" or "help")
        {
            output.Write(UsageText + "\n");
            return 0;
        }

        if (command != "scan")
        {
            throw Usage("unknown command: " + Strings.Clip(command));
        }

        string? directory = null;
        string? pillar = null;
        var format = "json";
        for (var i = 1; i < args.Count; i++)
        {
            var arg = args[i];
            var name = arg;
            string? value = null;
            var eq = arg.IndexOf('=', StringComparison.Ordinal);
            if (arg.StartsWith("--", StringComparison.Ordinal) && eq > 0)
            {
                name = arg[..eq];
                value = arg[(eq + 1)..];
            }

            if (name is "--pillar" or "--format")
            {
                if (value is null)
                {
                    if (i + 1 >= args.Count)
                    {
                        throw Usage("missing value for " + name);
                    }

                    i++;
                    value = args[i];
                }

                if (name == "--pillar")
                {
                    pillar = value;
                }
                else
                {
                    format = value;
                }
            }
            else if (name.StartsWith('-'))
            {
                throw Usage("unknown option: " + Strings.Clip(name));
            }
            else if (directory is not null)
            {
                throw Usage("only one DIR is accepted");
            }
            else
            {
                directory = arg;
            }
        }

        if (directory is null)
        {
            throw Usage("DIR is required");
        }

        if (format != "json" && format != "md")
        {
            throw Usage("unknown format: " + Strings.Clip(format));
        }

        var result = Scanner.Scan(directory, pillar);
        output.Write(format == "json" ? Report.ToJson(result) : Report.ToMarkdown(result));
        return result.Findings.Count == 0 ? 0 : 1;
    }
}
