using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Migration;
using DotnetSolutionCleaner.Models;
using DotnetSolutionCleaner.Tests.Helpers;

namespace DotnetSolutionCleaner.Tests.Migration;

public class PropsConsolidatorTests
{
    [Fact]
    public void FindCommonProperties_FindsSharedProperties()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var consolidator = new PropsConsolidator(fs);
        var common = consolidator.FindCommonProperties(solution);

        Assert.True(common.ContainsKey("TargetFramework"));
        Assert.Equal("net8.0", common["TargetFramework"]);
        Assert.True(common.ContainsKey("Nullable"));
        Assert.True(common.ContainsKey("ImplicitUsings"));
    }

    [Fact]
    public void FindCommonProperties_ExcludesNonCommon()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/Test.sln", """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "A", "A\A.csproj", "{GUID}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "B", "B\B.csproj", "{GUID2}"
            EndProject
            """);
        fs.AddFile("/solution/A/A.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);
        fs.AddFile("/solution/B/B.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net6.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var consolidator = new PropsConsolidator(fs);
        var common = consolidator.FindCommonProperties(solution);

        Assert.False(common.ContainsKey("TargetFramework"));
    }

    [Fact]
    public void FindCommonProperties_EmptySolution_ReturnsEmpty()
    {
        var solution = new SolutionInfo("/solution/Test.sln", []);
        var fs = new InMemoryFileSystem();
        var consolidator = new PropsConsolidator(fs);

        var common = consolidator.FindCommonProperties(solution);

        Assert.Empty(common);
    }

    [Fact]
    public void GenerateDirectoryBuildProps_CorrectFormat()
    {
        var props = new Dictionary<string, string>
        {
            ["TargetFramework"] = "net8.0",
            ["Nullable"] = "enable"
        };

        var result = PropsConsolidator.GenerateDirectoryBuildProps(props);

        Assert.Contains("<TargetFramework>net8.0</TargetFramework>", result);
        Assert.Contains("<Nullable>enable</Nullable>", result);
        Assert.Contains("<Project>", result);
    }

    [Fact]
    public void RemoveCommonProperties_RemovesSpecifiedProperties()
    {
        var csproj = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
                <Nullable>enable</Nullable>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
            </Project>
            """;

        var common = new Dictionary<string, string>
        {
            ["TargetFramework"] = "net8.0",
            ["Nullable"] = "enable"
        };

        var result = PropsConsolidator.RemoveCommonProperties(csproj, common);

        Assert.DoesNotContain("TargetFramework", result);
        Assert.DoesNotContain("Nullable", result);
        Assert.Contains("OutputType", result);
    }

    [Fact]
    public void RemoveCommonProperties_RemovesEmptyPropertyGroup()
    {
        var csproj = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Foo" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """;

        var common = new Dictionary<string, string> { ["TargetFramework"] = "net8.0" };

        var result = PropsConsolidator.RemoveCommonProperties(csproj, common);

        Assert.DoesNotContain("<PropertyGroup>", result);
        Assert.DoesNotContain("TargetFramework", result);
        Assert.Contains("PackageReference", result);
    }

    [Fact]
    public void MergeWithExisting_AddsNewProperties()
    {
        var existing = """
            <Project>
              <PropertyGroup>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
            </Project>
            """;

        var props = new Dictionary<string, string>
        {
            ["TargetFramework"] = "net8.0"
        };

        var result = PropsConsolidator.MergeWithExisting(existing, props);

        Assert.Contains("OutputType", result);
        Assert.Contains("TargetFramework", result);
    }

    [Fact]
    public void Consolidate_DryRun_DoesNotModifyFiles()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var consolidator = new PropsConsolidator(fs);
        var result = consolidator.Consolidate(solution, dryRun: true);

        Assert.NotEmpty(result.Changes);
        Assert.NotEmpty(result.CommonProperties);
        Assert.False(fs.FileExists("/solution/Directory.Build.props"));
    }

    [Fact]
    public void Consolidate_Apply_CreatesDirectoryBuildProps()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var consolidator = new PropsConsolidator(fs);
        consolidator.Consolidate(solution, dryRun: false);

        Assert.True(fs.FileExists("/solution/Directory.Build.props"));
        var content = fs.ReadAllText("/solution/Directory.Build.props");
        Assert.Contains("net8.0", content);
    }

    [Fact]
    public void Consolidate_Apply_RemovesPropertiesFromProjects()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var consolidator = new PropsConsolidator(fs);
        consolidator.Consolidate(solution, dryRun: false);

        var projectA = fs.ReadAllText("/solution/src/ProjectA/ProjectA.csproj");
        Assert.DoesNotContain("TargetFramework", projectA);
    }
}
