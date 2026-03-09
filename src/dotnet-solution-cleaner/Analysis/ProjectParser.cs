using System.Xml.Linq;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Models;

namespace DotnetSolutionCleaner.Analysis;

public class ProjectParser
{
    private readonly IFileSystem _fs;

    public ProjectParser(IFileSystem fs)
    {
        _fs = fs;
    }

    public ProjectInfo Parse(string projectPath)
    {
        var content = _fs.ReadAllText(projectPath);
        var doc = XDocument.Parse(content);

        var name = Path.GetFileNameWithoutExtension(projectPath);

        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pg in doc.Descendants("PropertyGroup"))
        {
            foreach (var element in pg.Elements())
            {
                if (element.Attribute("Condition") != null) continue;
                properties[element.Name.LocalName] = element.Value;
            }
        }

        var packageRefs = doc.Descendants("PackageReference")
            .Select(e => new PackageReference(
                e.Attribute("Include")?.Value ?? e.Attribute("Update")?.Value ?? "",
                e.Attribute("Version")?.Value ?? e.Element("Version")?.Value,
                e.Attribute("Condition")?.Value))
            .Where(p => !string.IsNullOrWhiteSpace(p.Id))
            .ToList();

        var projectRefs = doc.Descendants("ProjectReference")
            .Select(e => e.Attribute("Include")?.Value ?? "")
            .Where(p => !string.IsNullOrEmpty(p))
            .ToList();

        return new ProjectInfo(projectPath, name, properties, packageRefs, projectRefs);
    }
}
