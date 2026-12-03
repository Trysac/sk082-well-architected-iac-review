namespace Trysac.WellArchitectedIacReview.Tests;

/// <summary>A temporary directory, optionally filled from a fixture folder (files stored as name.txt are restored to name).</summary>
internal sealed class Workspace : IDisposable
{
    private Workspace(string root)
    {
        Root = root;
    }

    public string Root { get; }

    public static Workspace Empty()
    {
        var root = Path.Combine(Path.GetTempPath(), "waiac-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return new Workspace(root);
    }

    public static Workspace FromFixture(string name)
    {
        var ws = Empty();
        var source = Locate(name);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            if (relative.EndsWith(".txt", StringComparison.Ordinal))
            {
                relative = relative[..^4];
            }

            ws.Write(relative, File.ReadAllText(file));
        }

        return ws;
    }

    public void Write(string relative, string content)
    {
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    public void Dispose()
    {
        Directory.Delete(Root, true);
    }

    private static string Locate(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "tests", "fixtures", name);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.Combine(dir.FullName, "fixtures", name);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("fixture not found: " + name);
    }
}
