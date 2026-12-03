using Xunit;

namespace Trysac.WellArchitectedIacReview.Tests;

/// <summary>Rule, parser and scanner tests.</summary>
public class ScannerTests
{
    private static List<string> Ids(ScanResult result) => result.Findings.Select(f => f.Rule).ToList();

    private static ScanResult Scan(string path, string content, string? pillar = null)
    {
        return Scanner.ScanSources(new List<SourceFile> { new(path, content) }, pillar);
    }

    private static List<string> ScanFixture(string name)
    {
        using var ws = Workspace.FromFixture(name);
        return Ids(Scanner.Scan(ws.Root, null));
    }

    [Theory]
    [InlineData("R01")]
    [InlineData("R02")]
    [InlineData("R03")]
    [InlineData("R04")]
    [InlineData("R05")]
    [InlineData("R06")]
    [InlineData("R07")]
    public void EveryRuleFiresOnEquivalentTerraformAndBicepPositiveFixtures(string rule)
    {
        var id = "SK082-" + rule;
        Assert.Contains(id, ScanFixture(rule + "/tf-positive"));
        Assert.Contains(id, ScanFixture(rule + "/bicep-positive"));
    }

    [Theory]
    [InlineData("R01")]
    [InlineData("R02")]
    [InlineData("R03")]
    [InlineData("R04")]
    [InlineData("R05")]
    [InlineData("R06")]
    [InlineData("R07")]
    public void EveryRuleStaysSilentOnTheNegativeFixtures(string rule)
    {
        var id = "SK082-" + rule;
        Assert.DoesNotContain(id, ScanFixture(rule + "/tf-negative"));
        Assert.DoesNotContain(id, ScanFixture(rule + "/bicep-negative"));
    }

    [Fact]
    public void CleanModulesHaveNoFindings()
    {
        Assert.Empty(ScanFixture("clean/tf"));
        Assert.Empty(ScanFixture("clean/bicep"));
    }

    [Fact]
    public void FindingCarriesFileLineAndAddress()
    {
        using var ws = Workspace.FromFixture("R01/tf-positive");
        var finding = Assert.Single(Scanner.Scan(ws.Root, null).Findings, f => f.Rule == "SK082-R01");
        Assert.Equal("main.tf", finding.File);
        Assert.Equal(2, finding.Line);
        Assert.Equal("aws_db_instance.main", finding.Resource);
        Assert.Equal("reliability", finding.Pillar);
    }

    [Fact]
    public void OutboundRuleDoesNotHideAnInboundOpenRule()
    {
        var tf = """
            resource "azurerm_network_security_group" "web" {
              security_rule {
                name = "out"
                direction = "Outbound"
                source_address_prefix = "*"
              }
              security_rule {
                name = "in"
                direction = "Inbound"
                source_address_prefix = "*"
              }
            }
            """;
        var bicep = """
            resource nsg 'Microsoft.Network/networkSecurityGroups@2023-04-01' = {
              name: 'web'
              properties: {
                securityRules: [
                  {
                    name: 'out'
                    properties: {
                      direction: 'Outbound'
                      sourceAddressPrefix: '*'
                    }
                  }
                  {
                    name: 'in'
                    properties: {
                      direction: 'Inbound'
                      sourceAddressPrefix: '*'
                    }
                  }
                ]
              }
            }
            """;
        Assert.Contains("SK082-R04", Ids(Scan("main.tf", tf)));
        Assert.Contains("SK082-R04", Ids(Scan("main.bicep", bicep)));
    }

    [Fact]
    public void OutboundOnlyRulesAreNotPublicExposure()
    {
        var tf = """
            resource "aws_security_group_rule" "out" {
              type        = "egress"
              cidr_blocks = ["0.0.0.0/0"]
            }
            resource "aws_vpc_security_group_egress_rule" "all" {
              cidr_ipv4 = "0.0.0.0/0"
            }
            """;
        Assert.DoesNotContain("SK082-R04", Ids(Scan("main.tf", tf)));
    }

    [Theory]
    [InlineData("publicly_accessible = true")]
    [InlineData("acl = \"public-read\"")]
    [InlineData("public_network_access_enabled = true")]
    [InlineData("allow_nested_items_to_be_public = true")]
    [InlineData("cidr_blocks = [\"::/0\"]")]
    public void OtherPublicExposurePatternsAreFound(string line)
    {
        var tf = "resource \"aws_thing\" \"x\" {\n  " + line + "\n}\n";
        Assert.Contains("SK082-R04", Ids(Scan("main.tf", tf)));
    }

    [Fact]
    public void PublicNetworkAccessDisabledIsFine()
    {
        var tf = "resource \"aws_thing\" \"x\" {\n  public_network_access_enabled = false\n  publicly_accessible = false\n}\n";
        Assert.DoesNotContain("SK082-R04", Ids(Scan("main.tf", tf)));
    }

    [Fact]
    public void BackupRetentionOfZeroIsAFinding()
    {
        var tf = "resource \"aws_db_instance\" \"d\" {\n  multi_az = true\n  backup_retention_period = 0\n}\n";
        var ids = Ids(Scan("main.tf", tf));
        Assert.Contains("SK082-R02", ids);
        Assert.DoesNotContain("SK082-R01", ids);
    }

    [Theory]
    [InlineData("aws_instance", "instance_type = \"m5.metal\"", true)]
    [InlineData("aws_instance", "instance_type = \"m5.2xlarge\"", true)]
    [InlineData("aws_instance", "instance_type = \"m5.xlarge\"", false)]
    [InlineData("azurerm_linux_virtual_machine", "size = \"Standard_D8s_v3\"", true)]
    [InlineData("azurerm_linux_virtual_machine", "size = \"Standard_B2s\"", false)]
    [InlineData("google_compute_instance", "machine_type = \"n2-standard-16\"", true)]
    [InlineData("google_compute_instance", "machine_type = \"n2-standard-2\"", false)]
    public void LargeSizesAreFlaggedInNonProduction(string type, string size, bool expected)
    {
        var tf = "resource \"" + type + "\" \"dev_box\" {\n  " + size + "\n  tags = {}\n  labels = {}\n}\n";
        Assert.Equal(expected, Ids(Scan("main.tf", tf)).Contains("SK082-R06"));
    }

    [Fact]
    public void ProductionEnvironmentTagSuppressesTheSizeRule()
    {
        var tf = "resource \"aws_instance\" \"dev_box\" {\n  instance_type = \"m5.4xlarge\"\n  tags = { Environment = \"prod\" }\n}\n";
        Assert.DoesNotContain("SK082-R06", Ids(Scan("main.tf", tf)));
        var unnamed = "resource \"aws_instance\" \"app\" {\n  instance_type = \"m5.4xlarge\"\n  tags = {}\n}\n";
        Assert.DoesNotContain("SK082-R06", Ids(Scan("main.tf", unnamed)));
        Assert.Contains("SK082-R06", Ids(Scan("staging/main.tf", unnamed)));
    }

    [Fact]
    public void ParserIgnoresCommentsAndBracesInStrings()
    {
        var text = "# resource \"aws_s3_bucket\" \"x\" {\nresource \"aws_s3_bucket\" \"y\" { // trailing\n  /* block\n  comment */\n  bucket = \"a { b\"\n}\n";
        var resource = Assert.Single(IacParser.Parse("a.tf", text));
        Assert.Equal("y", resource.Name);
        Assert.Equal(2, resource.Line);
        Assert.Contains("a { b", resource.Body, StringComparison.Ordinal);
        Assert.Equal("aws_s3_bucket.y", resource.Address);
    }

    [Fact]
    public void ParserHandlesUnbalancedBlocks()
    {
        var resource = Assert.Single(IacParser.Parse("a.tf", "resource \"aws_instance\" \"a\" {\n  tags = {\n"));
        Assert.Equal("aws_instance", resource.Type);
    }

    [Fact]
    public void ParserReadsBicepVariants()
    {
        var text = """
            resource old 'Microsoft.Storage/storageAccounts@2023-01-01' existing = {
              name: 'x'
            }
            resource many 'Microsoft.Storage/storageAccounts@2023-01-01' = [for i in range(0, 2): {
              name: 'x${i}'
            }]
            resource cond 'Microsoft.Storage/storageAccounts@2023-01-01' = if (deploy) {
              name: 'y'
            }
            """;
        var resources = IacParser.Parse("main.bicep", text);
        Assert.Equal(new List<string> { "many", "cond" }, resources.Select(r => r.Name).ToList());
        Assert.All(resources, r => Assert.Equal("Microsoft.Storage/storageAccounts", r.Type));
        Assert.Equal("many", resources[0].Address);
    }

    [Fact]
    public void ParserRejectsNull()
    {
        Assert.Throws<ArgumentNullException>(() => IacParser.Parse(null!, "x"));
        Assert.Throws<ArgumentNullException>(() => IacParser.Parse("a.tf", null!));
        Assert.Throws<ArgumentNullException>(() => Rules.Evaluate(null!));
        Assert.Throws<ArgumentNullException>(() => Scanner.ScanSources(null!, null));
    }

    [Fact]
    public void ScoresPenalizeErrorsAndWarnings()
    {
        var result = Scan("main.tf", "resource \"aws_s3_bucket\" \"a\" {\n  tags = {}\n}\n");
        Assert.Equal(1, result.FilesScanned);
        Assert.Equal(new List<int> { 100, 80, 100 }, result.Scores.Select(s => s.Score).ToList());
        var bare = Scan("main.tf", "resource \"aws_s3_bucket\" \"a\" {\n}\n");
        Assert.Equal(new List<int> { 100, 80, 90 }, bare.Scores.Select(s => s.Score).ToList());
    }

    [Fact]
    public void PillarFilterKeepsOnePillar()
    {
        var result = Scan("main.tf", "resource \"aws_s3_bucket\" \"a\" {\n}\n", "security");
        var score = Assert.Single(result.Scores);
        Assert.Equal("security", score.Pillar);
        Assert.All(result.Findings, f => Assert.Equal("security", f.Pillar));
    }

    [Fact]
    public void InvalidPillarIsATypedError()
    {
        var error = Assert.Throws<WaiacException>(() => Scan("main.tf", "", "bogus"));
        Assert.Equal("invalid_pillar", error.Code);
    }

    [Fact]
    public void DirectoryErrorsAreTyped()
    {
        Assert.Equal("usage", Assert.Throws<WaiacException>(() => Scanner.Scan(" ", null)).Code);
        Assert.Equal("not_found", Assert.Throws<WaiacException>(() => Scanner.Scan("/nonexistent-waiac-dir", null)).Code);
    }

    [Fact]
    public void OversizedFilesAreRejected()
    {
        using var ws = Workspace.Empty();
        ws.Write("big.tf", new string(' ', (int)Scanner.MaxFileBytes + 1));
        Assert.Equal("file_too_large", Assert.Throws<WaiacException>(() => Scanner.Scan(ws.Root, null)).Code);
    }

    [Fact]
    public void ScannerSkipsToolFoldersAndOtherFilesAndOrdersOutput()
    {
        using var ws = Workspace.Empty();
        var bucket = "resource \"aws_s3_bucket\" \"a\" {\n}\n";
        ws.Write(".terraform/modules/x/main.tf", bucket);
        ws.Write("notes.md", bucket);
        ws.Write("vars.tfvars", bucket);
        ws.Write("b/main.tf", bucket);
        ws.Write("a/main.tf", bucket);
        var result = Scanner.Scan(ws.Root, null);
        Assert.Equal(2, result.FilesScanned);
        Assert.Equal("a/main.tf", result.Findings[0].File);
    }

    [Fact]
    public void CatalogListsSevenRules()
    {
        Assert.Equal(7, Rules.Catalog.Count);
        Assert.Equal("SK082-R07", Rules.Catalog[6].Id);
    }

    [Fact]
    public void ExceptionKeepsCodeMessageAndCause()
    {
        var cause = new InvalidOperationException("cause");
        Assert.Equal("waiac_error", new WaiacException().Code);
        Assert.Equal("m", new WaiacException("m").Message);
        Assert.Same(cause, new WaiacException("m", cause).InnerException);
        Assert.Equal("c", new WaiacException("c", "m").Code);
        var full = new WaiacException("c", "m", cause);
        Assert.Equal("c", full.Code);
        Assert.Same(cause, full.InnerException);
    }
}
