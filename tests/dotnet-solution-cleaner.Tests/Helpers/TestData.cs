namespace DotnetSolutionCleaner.Tests.Helpers;

public static class TestData
{
    public const string SolutionContent = """
        Microsoft Visual Studio Solution File, Format Version 12.00
        # Visual Studio Version 17
        Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "ProjectA", "src\ProjectA\ProjectA.csproj", "{11111111-1111-1111-1111-111111111111}"
        EndProject
        Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "ProjectB", "src\ProjectB\ProjectB.csproj", "{22222222-2222-2222-2222-222222222222}"
        EndProject
        """;

    public const string ProjectACsproj = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net8.0</TargetFramework>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
            <PackageReference Include="Serilog" Version="3.1.1" />
          </ItemGroup>
          <ItemGroup>
            <ProjectReference Include="..\Shared\Shared.csproj" />
          </ItemGroup>
        </Project>
        """;

    public const string ProjectBCsproj = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net8.0</TargetFramework>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Newtonsoft.Json" Version="13.0.1" />
            <PackageReference Include="Microsoft.Extensions.Logging" Version="8.0.0" />
          </ItemGroup>
        </Project>
        """;

    public const string CsFileWithUsings = """
        using Newtonsoft.Json;
        using Newtonsoft.Json.Linq;
        using System;
        using System.Collections.Generic;

        namespace ProjectA;

        public class MyClass
        {
            public void DoSomething()
            {
                var json = JsonConvert.SerializeObject(new { });
            }
        }
        """;

    public const string CsFileWithLogging = """
        using Microsoft.Extensions.Logging;
        using System;

        namespace ProjectB;

        public class MyService
        {
            private readonly ILogger _logger;
        }
        """;

    public static InMemoryFileSystem CreateTestFileSystem()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/Test.sln", SolutionContent);
        fs.AddFile("/solution/src/ProjectA/ProjectA.csproj", ProjectACsproj);
        fs.AddFile("/solution/src/ProjectB/ProjectB.csproj", ProjectBCsproj);
        fs.AddFile("/solution/src/ProjectA/MyClass.cs", CsFileWithUsings);
        fs.AddFile("/solution/src/ProjectB/MyService.cs", CsFileWithLogging);
        return fs;
    }
}
