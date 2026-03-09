using System.Text.RegularExpressions;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Models;

namespace DotnetSolutionCleaner.Analysis;

public partial class SolutionParser
{
    [GeneratedRegex(@"Project\(""\{[^}]+\}""\)\s*=\s*""([^""]+)""\s*,\s*""([^""]+)""\s*,", RegexOptions.Compiled)]
    private static partial Regex ProjectLineRegex();

    private readonly IFileSystem _fs;

    public SolutionParser(IFileSystem fs)
    {
        _fs = fs;
    }

    public SolutionInfo Parse(string solutionPath)
    {
        var content = _fs.ReadAllText(solutionPath);
        var solutionDir = _fs.GetDirectoryName(_fs.GetFullPath(solutionPath))
            ?? throw new InvalidOperationException("Cannot determine solution directory");

        var projects = new List<ProjectInfo>();
        var projectParser = new ProjectParser(_fs);

        foreach (Match match in ProjectLineRegex().Matches(content))
        {
            var projectRelativePath = match.Groups[2].Value.Replace('\\', '/');
            if (!projectRelativePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                continue;

            var projectFullPath = Path.Combine(solutionDir, projectRelativePath).Replace('\\', '/');
            if (!_fs.FileExists(projectFullPath))
                continue;

            var projectInfo = projectParser.Parse(projectFullPath);
            projects.Add(projectInfo);
        }

        return new SolutionInfo(_fs.GetFullPath(solutionPath), projects);
    }
}
