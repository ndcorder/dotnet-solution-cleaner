using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Migration;
using DotnetSolutionCleaner.Models;
using DotnetSolutionCleaner.Tests.Helpers;

namespace DotnetSolutionCleaner.Tests.Migration;

public class CpmMigratorTests
{
    [Fact]
    public void GenerateDirectoryPackagesProps_CorrectFormat()
    {
        var versions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Newtonsoft.Json"] = "13.0.3",
            ["Serilog"] = "3.1.1"
        };

        var result = CpmMigrator.GenerateDirectoryPackagesProps(versions);

        Assert.Contains("ManagePackageVersionsCentrally", result);
        Assert.Contains("<PackageVersion Include=\"Newtonsoft.Json\" Version=\"13.0.3\"", result);
        Assert.Contains("<PackageVersion Include=\"Serilog\" Version=\"3.1.1\"", result);
    }

    [Fact]
    public void RemoveVersionAttributes_RemovesVersionFromPackageReference()
    {
        var csproj = """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
                <PackageReference Include="Serilog" Version="3.1.1" />
              </ItemGroup>
            </Project>
            """;

        var result = CpmMigrator.RemoveVersionAttributes(csproj);

        Assert.DoesNotContain("Version=", result);
        Assert.Contains("Newtonsoft.Json", result);
        Assert.Contains("Serilog", result);
    }

    [Fact]
    public void RemoveVersionAttributes_RemovesVersionElement()
    {
        var csproj = """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="SomePackage">
                  <Version>2.0.0</Version>
                </PackageReference>
              </ItemGroup>
            </Project>
            """;

        var result = CpmMigrator.RemoveVersionAttributes(csproj);

        Assert.DoesNotContain("<Version>", result);
        Assert.Contains("SomePackage", result);
    }

    [Fact]
    public void RemoveVersionAttributes_NoVersions_ReturnsOriginal()
    {
        var csproj = """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="SomePackage" />
              </ItemGroup>
            </Project>
            """;

        var result = CpmMigrator.RemoveVersionAttributes(csproj);

        Assert.Equal(csproj, result);
    }

    [Fact]
    public void Migrate_DryRun_DoesNotModifyFiles()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var migrator = new CpmMigrator(fs);
        var result = migrator.Migrate(solution, dryRun: true);

        // Should have changes proposed
        Assert.NotEmpty(result.Changes);
        Assert.NotEmpty(result.ResolvedVersions);

        // Files should not be modified
        Assert.False(fs.FileExists("/solution/Directory.Packages.props"));
        Assert.Contains("Version=", fs.ReadAllText("/solution/src/ProjectA/ProjectA.csproj"));
    }

    [Fact]
    public void Migrate_Apply_CreatesDirectoryPackagesProps()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var migrator = new CpmMigrator(fs);
        migrator.Migrate(solution, dryRun: false);

        Assert.True(fs.FileExists("/solution/Directory.Packages.props"));
        var content = fs.ReadAllText("/solution/Directory.Packages.props");
        Assert.Contains("ManagePackageVersionsCentrally", content);
        Assert.Contains("Newtonsoft.Json", content);
    }

    [Fact]
    public void Migrate_Apply_RemovesVersionsFromCsproj()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var migrator = new CpmMigrator(fs);
        migrator.Migrate(solution, dryRun: false);

        var projectA = fs.ReadAllText("/solution/src/ProjectA/ProjectA.csproj");
        Assert.DoesNotContain("Version=", projectA);
        Assert.Contains("Newtonsoft.Json", projectA);
    }

    [Fact]
    public void Migrate_Apply_CreatesBackup()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var migrator = new CpmMigrator(fs);
        migrator.Migrate(solution, dryRun: false);

        Assert.True(fs.FileExists("/solution/.solution-cleaner-backup/latest.txt"));
    }

    [Fact]
    public void Migrate_ReportsVersionConflicts()
    {
        var fs = TestData.CreateTestFileSystem();
        var parser = new SolutionParser(fs);
        var solution = parser.Parse("/solution/Test.sln");

        var migrator = new CpmMigrator(fs);
        var result = migrator.Migrate(solution, dryRun: true);

        // Newtonsoft.Json has different versions in ProjectA and ProjectB
        Assert.Contains(result.Conflicts, c => c.PackageId == "Newtonsoft.Json");
        // Resolved to highest
        Assert.Equal("13.0.3", result.ResolvedVersions["Newtonsoft.Json"]);
    }
}
