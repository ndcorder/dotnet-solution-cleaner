using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Tests.Helpers;

namespace DotnetSolutionCleaner.Tests.Analysis;

public class SolutionParserTests
{
    [Fact]
    public void Parse_ValidSolution_ReturnsProjectsWithCorrectNames()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);

        var solution = parser.Parse("/solution/Test.sln");

        Assert.Equal(2, solution.Projects.Count);
        Assert.Contains(solution.Projects, p => p.Name == "ProjectA");
        Assert.Contains(solution.Projects, p => p.Name == "ProjectB");
    }

    [Fact]
    public void Parse_SolutionWithNoProjects_ReturnsEmptyList()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/Empty.sln", """
            Microsoft Visual Studio Solution File, Format Version 12.00
            # Visual Studio Version 17
            """);

        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Empty.sln");

        Assert.Empty(solution.Projects);
    }

    [Fact]
    public void Parse_SolutionWithMissingProject_SkipsMissing()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/Test.sln", """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Exists", "src\Exists\Exists.csproj", "{GUID}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Missing", "src\Missing\Missing.csproj", "{GUID2}"
            EndProject
            """);
        fs.AddFile("/solution/src/Exists/Exists.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        Assert.Single(solution.Projects);
        Assert.Equal("Exists", solution.Projects[0].Name);
    }

    [Fact]
    public void Parse_SolutionWithNonCsprojProject_SkipsIt()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/Test.sln", """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{2150E333-8FDC-42A3-9474-1A3956D46DE8}") = "SolutionFolder", "SolutionFolder", "{GUID}"
            EndProject
            """);

        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        Assert.Empty(solution.Projects);
    }
}
