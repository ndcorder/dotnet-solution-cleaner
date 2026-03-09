using DotnetSolutionCleaner.Models;

namespace DotnetSolutionCleaner.Analysis;

public class PackageAnalyzer
{
    public List<VersionConflict> FindVersionConflicts(SolutionInfo solution)
    {
        var packageMap = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var project in solution.Projects)
        {
            foreach (var pkg in project.PackageReferences)
            {
                if (pkg.Version == null) continue;
                if (!packageMap.TryGetValue(pkg.Id, out var projectVersions))
                {
                    projectVersions = new Dictionary<string, string>();
                    packageMap[pkg.Id] = projectVersions;
                }
                projectVersions[project.Name] = pkg.Version;
            }
        }

        return packageMap
            .Where(kvp => kvp.Value.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
            .Select(kvp => new VersionConflict(kvp.Key, kvp.Value))
            .OrderBy(c => c.PackageId)
            .ToList();
    }

    public Dictionary<string, List<(string ProjectName, string Version)>> GetPackageMatrix(SolutionInfo solution)
    {
        var matrix = new Dictionary<string, List<(string, string)>>(StringComparer.OrdinalIgnoreCase);

        foreach (var project in solution.Projects)
        {
            foreach (var pkg in project.PackageReferences)
            {
                if (!matrix.TryGetValue(pkg.Id, out var entries))
                {
                    entries = [];
                    matrix[pkg.Id] = entries;
                }
                entries.Add((project.Name, pkg.Version ?? "(central)"));
            }
        }

        return matrix
            .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    }

    public Dictionary<string, string> ResolveVersions(SolutionInfo solution)
    {
        var versions = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var project in solution.Projects)
        {
            foreach (var pkg in project.PackageReferences)
            {
                if (pkg.Version == null) continue;
                if (!versions.TryGetValue(pkg.Id, out var versionList))
                {
                    versionList = [];
                    versions[pkg.Id] = versionList;
                }
                versionList.Add(pkg.Version);
            }
        }

        return versions
            .Where(kvp => kvp.Value.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(v => ParseVersion(v))
                    .First(),
                StringComparer.OrdinalIgnoreCase);
    }

    private static Version ParseVersion(string version)
    {
        var dashIdx = version.IndexOf('-');
        var cleanVersion = dashIdx >= 0 ? version[..dashIdx] : version;
        return Version.TryParse(cleanVersion, out var v) ? v : new Version(0, 0, 0);
    }
}
