using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Models;

namespace DotnetSolutionCleaner.Tests.Analysis;

public class PackageAnalyzerTests
{
    private static SolutionInfo CreateSolution(params ProjectInfo[] projects)
        => new("/solution/Test.sln", projects.ToList());

    private static ProjectInfo CreateProject(string name, params (string id, string version)[] packages)
        => new($"/solution/src/{name}/{name}.csproj", name,
            new Dictionary<string, string>(),
            packages.Select(p => new PackageReference(p.id, p.version)).ToList(),
            []);

    [Fact]
    public void FindVersionConflicts_DetectsConflicts()
    {
        var solution = CreateSolution(
            CreateProject("A", ("Newtonsoft.Json", "13.0.3"), ("Serilog", "3.1.1")),
            CreateProject("B", ("Newtonsoft.Json", "13.0.1"), ("Serilog", "3.1.1")));

        var analyzer = new PackageAnalyzer();
        var conflicts = analyzer.FindVersionConflicts(solution);

        Assert.Single(conflicts);
        Assert.Equal("Newtonsoft.Json", conflicts[0].PackageId);
        Assert.Equal("13.0.3", conflicts[0].ProjectVersions["A"]);
        Assert.Equal("13.0.1", conflicts[0].ProjectVersions["B"]);
    }

    [Fact]
    public void FindVersionConflicts_NoConflicts_ReturnsEmpty()
    {
        var solution = CreateSolution(
            CreateProject("A", ("Serilog", "3.1.1")),
            CreateProject("B", ("Serilog", "3.1.1")));

        var analyzer = new PackageAnalyzer();
        var conflicts = analyzer.FindVersionConflicts(solution);

        Assert.Empty(conflicts);
    }

    [Fact]
    public void ResolveVersions_PicksHighest()
    {
        var solution = CreateSolution(
            CreateProject("A", ("Newtonsoft.Json", "13.0.3")),
            CreateProject("B", ("Newtonsoft.Json", "13.0.1")));

        var analyzer = new PackageAnalyzer();
        var resolved = analyzer.ResolveVersions(solution);

        Assert.Equal("13.0.3", resolved["Newtonsoft.Json"]);
    }

    [Fact]
    public void ResolveVersions_HandlesPreReleaseVersions()
    {
        var solution = CreateSolution(
            CreateProject("A", ("SomeLib", "2.0.0-preview.1")),
            CreateProject("B", ("SomeLib", "1.5.0")));

        var analyzer = new PackageAnalyzer();
        var resolved = analyzer.ResolveVersions(solution);

        Assert.Equal("2.0.0-preview.1", resolved["SomeLib"]);
    }

    [Fact]
    public void GetPackageMatrix_ReturnsAllPackagesAcrossProjects()
    {
        var solution = CreateSolution(
            CreateProject("A", ("Newtonsoft.Json", "13.0.3"), ("Serilog", "3.1.1")),
            CreateProject("B", ("Newtonsoft.Json", "13.0.1")));

        var analyzer = new PackageAnalyzer();
        var matrix = analyzer.GetPackageMatrix(solution);

        Assert.Equal(2, matrix.Count);
        Assert.True(matrix.ContainsKey("Newtonsoft.Json"));
        Assert.True(matrix.ContainsKey("Serilog"));
        Assert.Equal(2, matrix["Newtonsoft.Json"].Count);
        Assert.Single(matrix["Serilog"]);
    }

    [Fact]
    public void FindVersionConflicts_EmptySolution_ReturnsEmpty()
    {
        var solution = CreateSolution();
        var analyzer = new PackageAnalyzer();
        var conflicts = analyzer.FindVersionConflicts(solution);

        Assert.Empty(conflicts);
    }
}
