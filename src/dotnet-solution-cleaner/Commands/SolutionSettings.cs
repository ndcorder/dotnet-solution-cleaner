using System.ComponentModel;
using Spectre.Console.Cli;

namespace DotnetSolutionCleaner.Commands;

public class SolutionSettings : CommandSettings
{
    [Description("Path to the .sln file")]
    [CommandArgument(0, "[path]")]
    public string? Path { get; init; }

    public string GetSolutionPath()
    {
        if (!string.IsNullOrEmpty(Path))
            return System.IO.Path.GetFullPath(Path);

        var slnFiles = Directory.GetFiles(Directory.GetCurrentDirectory(), "*.sln");
        return slnFiles.Length switch
        {
            0 => throw new InvalidOperationException("No .sln file found in current directory. Specify a path."),
            > 1 => throw new InvalidOperationException("Multiple .sln files found. Specify which one to use."),
            _ => slnFiles[0]
        };
    }
}

public class DryRunSettings : SolutionSettings
{
    [Description("Preview changes without modifying files")]
    [CommandOption("--dry-run")]
    public bool DryRun { get; init; }
}
