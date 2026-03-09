using System.Text.RegularExpressions;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Models;

namespace DotnetSolutionCleaner.Analysis;

public partial class UsageAnalyzer
{
    [GeneratedRegex(@"^\s*using\s+(?:static\s+)?([A-Za-z_][\w.]*)\s*;", RegexOptions.Compiled | RegexOptions.Multiline)]
    private static partial Regex UsingDirectiveRegex();

    private readonly IFileSystem _fs;

    public UsageAnalyzer(IFileSystem fs)
    {
        _fs = fs;
    }

    public Dictionary<string, List<PackageReference>> FindUnusedPackages(SolutionInfo solution)
    {
        var result = new Dictionary<string, List<PackageReference>>();

        foreach (var project in solution.Projects)
        {
            var unused = FindUnusedInProject(project);
            if (unused.Count > 0)
                result[project.Name] = unused;
        }

        return result;
    }

    private List<PackageReference> FindUnusedInProject(ProjectInfo project)
    {
        var projectDir = _fs.GetDirectoryName(project.Path);
        if (projectDir == null) return [];

        var usings = CollectUsingDirectives(projectDir);

        return project.PackageReferences
            .Where(pkg => !IsLikelyUsed(pkg.Id, usings))
            .ToList();
    }

    private HashSet<string> CollectUsingDirectives(string directory)
    {
        var usings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        IEnumerable<string> csFiles;
        try
        {
            csFiles = _fs.GetFiles(directory, "*.cs", SearchOption.AllDirectories);
        }
        catch (DirectoryNotFoundException)
        {
            return usings;
        }

        foreach (var file in csFiles)
        {
            var content = _fs.ReadAllText(file);
            foreach (Match match in UsingDirectiveRegex().Matches(content))
            {
                usings.Add(match.Groups[1].Value);
            }
        }

        return usings;
    }

    internal static bool IsLikelyUsed(string packageId, ISet<string> usings)
    {
        return usings.Any(u =>
            u.Equals(packageId, StringComparison.OrdinalIgnoreCase) ||
            u.StartsWith(packageId + ".", StringComparison.OrdinalIgnoreCase));
    }
}
