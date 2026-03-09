using System.Xml.Linq;
using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Models;

namespace DotnetSolutionCleaner.Migration;

public class CpmMigrator
{
    private readonly IFileSystem _fs;
    private readonly PackageAnalyzer _analyzer;

    public CpmMigrator(IFileSystem fs)
    {
        _fs = fs;
        _analyzer = new PackageAnalyzer();
    }

    public CpmMigrationResult Migrate(SolutionInfo solution, bool dryRun)
    {
        var solutionDir = _fs.GetDirectoryName(_fs.GetFullPath(solution.Path))
            ?? throw new InvalidOperationException("Cannot determine solution directory");

        var resolvedVersions = _analyzer.ResolveVersions(solution);
        var conflicts = _analyzer.FindVersionConflicts(solution);
        var changes = new List<ProposedChange>();

        var propsPath = Path.Combine(solutionDir, "Directory.Packages.props").Replace('\\', '/');
        var propsContent = GenerateDirectoryPackagesProps(resolvedVersions);
        changes.Add(new ProposedChange(propsPath, ChangeType.Create,
            "Create Directory.Packages.props", null, propsContent));

        foreach (var project in solution.Projects)
        {
            var originalContent = _fs.ReadAllText(project.Path);
            var updatedContent = RemoveVersionAttributes(originalContent);
            if (originalContent != updatedContent)
            {
                changes.Add(new ProposedChange(project.Path, ChangeType.Modify,
                    $"Remove Version attributes from {project.Name}",
                    originalContent, updatedContent));
            }
        }

        if (!dryRun)
        {
            var backup = new BackupManager(_fs, solutionDir);
            var filesToBackup = solution.Projects.Select(p => p.Path).ToList();
            if (_fs.FileExists(propsPath))
                filesToBackup.Add(propsPath);
            backup.CreateBackup(filesToBackup);

            foreach (var change in changes)
            {
                if (change.NewContent != null)
                    _fs.WriteAllText(change.FilePath, change.NewContent);
            }
        }

        return new CpmMigrationResult(changes, conflicts, resolvedVersions);
    }

    internal static string GenerateDirectoryPackagesProps(Dictionary<string, string> resolvedVersions)
    {
        var doc = new XDocument(
            new XElement("Project",
                new XElement("PropertyGroup",
                    new XElement("ManagePackageVersionsCentrally", "true")),
                new XElement("ItemGroup",
                    resolvedVersions
                        .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(kvp => new XElement("PackageVersion",
                            new XAttribute("Include", kvp.Key),
                            new XAttribute("Version", kvp.Value))))));

        return doc.ToString();
    }

    internal static string RemoveVersionAttributes(string csprojContent)
    {
        var doc = XDocument.Parse(csprojContent);
        var modified = false;

        foreach (var pkgRef in doc.Descendants("PackageReference"))
        {
            var versionAttr = pkgRef.Attribute("Version");
            if (versionAttr != null)
            {
                versionAttr.Remove();
                modified = true;
            }

            var versionElement = pkgRef.Element("Version");
            if (versionElement != null)
            {
                versionElement.Remove();
                modified = true;
            }
        }

        return modified ? doc.ToString() : csprojContent;
    }
}
