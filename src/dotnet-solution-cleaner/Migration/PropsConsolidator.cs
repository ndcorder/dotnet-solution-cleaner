using System.Xml.Linq;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Models;

namespace DotnetSolutionCleaner.Migration;

public class PropsConsolidator
{
    private static readonly HashSet<string> ConsolidatableProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "TargetFramework", "LangVersion", "Nullable", "ImplicitUsings",
        "TreatWarningsAsErrors", "WarningLevel", "AnalysisLevel"
    };

    private readonly IFileSystem _fs;

    public PropsConsolidator(IFileSystem fs)
    {
        _fs = fs;
    }

    public ConsolidationResult Consolidate(SolutionInfo solution, bool dryRun)
    {
        var solutionDir = _fs.GetDirectoryName(_fs.GetFullPath(solution.Path))
            ?? throw new InvalidOperationException("Cannot determine solution directory");

        var commonProps = FindCommonProperties(solution);
        var changes = new List<ProposedChange>();

        if (commonProps.Count == 0)
            return new ConsolidationResult(changes, commonProps);

        var propsPath = Path.Combine(solutionDir, "Directory.Build.props").Replace('\\', '/');
        string propsContent;

        if (_fs.FileExists(propsPath))
        {
            var existing = _fs.ReadAllText(propsPath);
            propsContent = MergeWithExisting(existing, commonProps);
            changes.Add(new ProposedChange(propsPath, ChangeType.Modify,
                "Update Directory.Build.props with common properties", existing, propsContent));
        }
        else
        {
            propsContent = GenerateDirectoryBuildProps(commonProps);
            changes.Add(new ProposedChange(propsPath, ChangeType.Create,
                "Create Directory.Build.props", null, propsContent));
        }

        foreach (var project in solution.Projects)
        {
            var originalContent = _fs.ReadAllText(project.Path);
            var updatedContent = RemoveCommonProperties(originalContent, commonProps);
            if (originalContent != updatedContent)
            {
                changes.Add(new ProposedChange(project.Path, ChangeType.Modify,
                    $"Remove consolidated properties from {project.Name}",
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

        return new ConsolidationResult(changes, commonProps);
    }

    public Dictionary<string, string> FindCommonProperties(SolutionInfo solution)
    {
        if (solution.Projects.Count == 0) return new Dictionary<string, string>();

        var common = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var first = solution.Projects[0];

        foreach (var (key, value) in first.Properties)
        {
            if (ConsolidatableProperties.Contains(key))
                common[key] = value;
        }

        foreach (var project in solution.Projects.Skip(1))
        {
            var toRemove = common
                .Where(kvp => !project.Properties.TryGetValue(kvp.Key, out var val) ||
                              !val.Equals(kvp.Value, StringComparison.OrdinalIgnoreCase))
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in toRemove)
                common.Remove(key);
        }

        return common;
    }

    internal static string GenerateDirectoryBuildProps(Dictionary<string, string> properties)
    {
        var doc = new XDocument(
            new XElement("Project",
                new XElement("PropertyGroup",
                    properties.OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(kvp => new XElement(kvp.Key, kvp.Value)))));

        return doc.ToString();
    }

    internal static string MergeWithExisting(string existingContent, Dictionary<string, string> properties)
    {
        var doc = XDocument.Parse(existingContent);
        var propGroup = doc.Root?.Element("PropertyGroup");

        if (propGroup == null)
        {
            propGroup = new XElement("PropertyGroup");
            doc.Root?.AddFirst(propGroup);
        }

        foreach (var (key, value) in properties.OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase))
        {
            var existing = propGroup.Element(key);
            if (existing != null)
                existing.Value = value;
            else
                propGroup.Add(new XElement(key, value));
        }

        return doc.ToString();
    }

    internal static string RemoveCommonProperties(string csprojContent, Dictionary<string, string> commonProps)
    {
        var doc = XDocument.Parse(csprojContent);
        var modified = false;

        foreach (var propGroup in doc.Descendants("PropertyGroup").ToList())
        {
            foreach (var key in commonProps.Keys)
            {
                var element = propGroup.Element(key);
                if (element != null)
                {
                    element.Remove();
                    modified = true;
                }
            }

            if (!propGroup.HasElements && !propGroup.HasAttributes)
            {
                propGroup.Remove();
                modified = true;
            }
        }

        return modified ? doc.ToString() : csprojContent;
    }
}
