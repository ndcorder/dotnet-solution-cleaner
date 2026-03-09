using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Tests.Helpers;

namespace DotnetSolutionCleaner.Tests.Analysis;

public class ProjectParserTests
{
    [Fact]
    public void Parse_ExtractsProperties()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/project/Test.csproj", TestData.ProjectACsproj);

        var parser = new ProjectParser(fs);
        var project = parser.Parse("/project/Test.csproj");

        Assert.Equal("net8.0", project.Properties["TargetFramework"]);
        Assert.Equal("enable", project.Properties["Nullable"]);
        Assert.Equal("enable", project.Properties["ImplicitUsings"]);
    }

    [Fact]
    public void Parse_ExtractsPackageReferences()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/project/Test.csproj", TestData.ProjectACsproj);

        var parser = new ProjectParser(fs);
        var project = parser.Parse("/project/Test.csproj");

        Assert.Equal(2, project.PackageReferences.Count);
        Assert.Contains(project.PackageReferences, p => p.Id == "Newtonsoft.Json" && p.Version == "13.0.3");
        Assert.Contains(project.PackageReferences, p => p.Id == "Serilog" && p.Version == "3.1.1");
    }

    [Fact]
    public void Parse_ExtractsProjectReferences()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/project/Test.csproj", TestData.ProjectACsproj);

        var parser = new ProjectParser(fs);
        var project = parser.Parse("/project/Test.csproj");

        Assert.Single(project.ProjectReferences);
        Assert.Contains(project.ProjectReferences, r => r.Contains("Shared.csproj"));
    }

    [Fact]
    public void Parse_VersionAsElement_ExtractsCorrectly()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/project/Test.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="SomePackage">
                  <Version>2.0.0</Version>
                </PackageReference>
              </ItemGroup>
            </Project>
            """);

        var parser = new ProjectParser(fs);
        var project = parser.Parse("/project/Test.csproj");

        Assert.Single(project.PackageReferences);
        Assert.Equal("SomePackage", project.PackageReferences[0].Id);
        Assert.Equal("2.0.0", project.PackageReferences[0].Version);
    }

    [Fact]
    public void Parse_EmptyProject_ReturnsEmptyLists()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/project/Test.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var parser = new ProjectParser(fs);
        var project = parser.Parse("/project/Test.csproj");

        Assert.Empty(project.PackageReferences);
        Assert.Empty(project.ProjectReferences);
        Assert.Single(project.Properties);
    }

    [Fact]
    public void Parse_PackageWithCondition_IncludesCondition()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/project/Test.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="ConditionalPkg" Version="1.0.0" Condition="'$(TargetFramework)' == 'net8.0'" />
              </ItemGroup>
            </Project>
            """);

        var parser = new ProjectParser(fs);
        var project = parser.Parse("/project/Test.csproj");

        Assert.Single(project.PackageReferences);
        Assert.NotNull(project.PackageReferences[0].Condition);
    }
}
