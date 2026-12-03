namespace Trysac.WellArchitectedIacReview;

/// <summary>One review finding.</summary>
/// <param name="Rule">Rule id such as SK082-R01.</param>
/// <param name="Pillar">reliability, security or cost.</param>
/// <param name="Severity">error or warning.</param>
/// <param name="File">Path relative to the scanned directory, with forward slashes.</param>
/// <param name="Line">1-based line of the resource header.</param>
/// <param name="Resource">Resource address.</param>
/// <param name="Message">What was found.</param>
/// <param name="Fix">How to fix it.</param>
public sealed record Finding(string Rule, string Pillar, string Severity, string File, int Line, string Resource, string Message, string Fix);

/// <summary>Metadata of a rule.</summary>
/// <param name="Id">Rule id.</param>
/// <param name="Pillar">Pillar of the rule.</param>
/// <param name="Severity">Severity of its findings.</param>
/// <param name="Title">Short title.</param>
/// <param name="Fix">Generic fix hint.</param>
public sealed record RuleInfo(string Id, string Pillar, string Severity, string Title, string Fix);

/// <summary>An in-memory IaC source file.</summary>
/// <param name="Path">Relative path; the extension (.tf or .bicep) selects the language.</param>
/// <param name="Content">File text.</param>
public sealed record SourceFile(string Path, string Content);

/// <summary>A resource block found in a source file.</summary>
/// <param name="File">Source path.</param>
/// <param name="Line">Line of the header.</param>
/// <param name="Type">Resource type.</param>
/// <param name="Name">Resource name (Terraform label or Bicep symbolic name).</param>
/// <param name="Body">Text between the braces, comments removed.</param>
/// <param name="IsBicep">True for Bicep.</param>
public sealed record IacResource(string File, int Line, string Type, string Name, string Body, bool IsBicep)
{
    /// <summary>Gets the address used in reports.</summary>
    public string Address => IsBicep ? Name : Type + "." + Name;
}

/// <summary>Score of one pillar.</summary>
/// <param name="Pillar">Pillar name.</param>
/// <param name="Score">100 minus 20 per error and 10 per warning, never below 0.</param>
/// <param name="Findings">Number of findings.</param>
public sealed record PillarScore(string Pillar, int Score, int Findings);

/// <summary>Result of a scan.</summary>
/// <param name="FilesScanned">Number of .tf and .bicep files read.</param>
/// <param name="Findings">Findings ordered by file, line and rule.</param>
/// <param name="Scores">One score per reported pillar.</param>
public sealed record ScanResult(int FilesScanned, IReadOnlyList<Finding> Findings, IReadOnlyList<PillarScore> Scores);
