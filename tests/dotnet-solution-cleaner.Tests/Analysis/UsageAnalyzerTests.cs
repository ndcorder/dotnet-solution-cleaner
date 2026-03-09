using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Tests.Helpers;

namespace DotnetSolutionCleaner.Tests.Analysis;

public class UsageAnalyzerTests
{
    [Fact]
    public void FindUnusedPackages_DetectsUnused()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var analyzer = new UsageAnalyzer(fs);
        var unused = analyzer.FindUnusedPackages(solution);

        // ProjectA has Serilog but no using Serilog;
        Assert.True(unused.ContainsKey("ProjectA"));
        Assert.Contains(unused["ProjectA"], p => p.Id == "Serilog");
    }

    [Fact]
    public void FindUnusedPackages_UsedPackageNotReported()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var analyzer = new UsageAnalyzer(fs);
        var unused = analyzer.FindUnusedPackages(solution);

        // Newtonsoft.Json is used in ProjectA
        if (unused.TryGetValue("ProjectA", out var unusedA))
            Assert.DoesNotContain(unusedA, p => p.Id == "Newtonsoft.Json");
    }

    [Fact]
    public void IsLikelyUsed_ExactMatch_ReturnsTrue()
    {
        var usings = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Serilog" };
        Assert.True(UsageAnalyzer.IsLikelyUsed("Serilog", usings));
    }

    [Fact]
    public void IsLikelyUsed_PrefixMatch_ReturnsTrue()
    {
        var usings = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Microsoft.Extensions.Logging"
        };
        Assert.True(UsageAnalyzer.IsLikelyUsed("Microsoft.Extensions.Logging", usings));
    }

    [Fact]
    public void IsLikelyUsed_SubNamespaceUsed_ReturnsTrue()
    {
        var usings = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Newtonsoft.Json.Linq"
        };
        Assert.True(UsageAnalyzer.IsLikelyUsed("Newtonsoft.Json", usings));
    }

    [Fact]
    public void IsLikelyUsed_NoMatch_ReturnsFalse()
    {
        var usings = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "System", "System.Linq" };
        Assert.False(UsageAnalyzer.IsLikelyUsed("Serilog", usings));
    }

    [Fact]
    public void IsLikelyUsed_CaseInsensitive()
    {
        var usings = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "serilog" };
        Assert.True(UsageAnalyzer.IsLikelyUsed("Serilog", usings));
    }

    [Fact]
    public void FindUnusedPackages_ProjectWithNoCsFiles_ReportsAllAsUnused()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/Test.sln", """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Empty", "src\Empty\Empty.csproj", "{GUID}"
            EndProject
            """);
        fs.AddFile("/solution/src/Empty/Empty.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="Unused.Package" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """);

        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var analyzer = new UsageAnalyzer(fs);
        var unused = analyzer.FindUnusedPackages(solution);

        Assert.True(unused.ContainsKey("Empty"));
        Assert.Contains(unused["Empty"], p => p.Id == "Unused.Package");
    }
}
