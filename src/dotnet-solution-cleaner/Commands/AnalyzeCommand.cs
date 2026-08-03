using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Migration;
using Spectre.Console;
using Spectre.Console.Cli;

namespace DotnetSolutionCleaner.Commands;

public class AnalyzeCommand : Command<SolutionSettings>
{
    protected override int Execute(CommandContext context, SolutionSettings settings, CancellationToken cancellationToken)
    {
        var fs = new PhysicalFileSystem();
        var solutionPath = settings.GetSolutionPath();

        AnsiConsole.MarkupLine($"[bold]Analyzing[/] {Markup.Escape(Path.GetFileName(solutionPath))}...\n");

        var parser = new SolutionParser(fs);
        var solution = parser.Parse(solutionPath);

        if (solution.Projects.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No projects found in solution.[/]");
            return 0;
        }

        var totalPackages = solution.Projects.Sum(p => p.PackageReferences.Count);
        var uniquePackages = solution.Projects
            .SelectMany(p => p.PackageReferences)
            .Select(p => p.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var overview = new Panel(
            $"Projects: [bold]{solution.Projects.Count}[/]\n" +
            $"Total package references: [bold]{totalPackages}[/]\n" +
            $"Unique packages: [bold]{uniquePackages}[/]")
            .Header($"[bold blue]{Markup.Escape(Path.GetFileName(solutionPath))}[/]");
        AnsiConsole.Write(overview);
        AnsiConsole.WriteLine();

        // Version matrix
        var analyzer = new PackageAnalyzer();
        var matrix = analyzer.GetPackageMatrix(solution);

        if (matrix.Count > 0)
        {
            var table = new Table().Title("[bold]Package Version Matrix[/]");
            table.AddColumn("Package");
            foreach (var project in solution.Projects)
                table.AddColumn(project.Name);

            foreach (var (packageId, entries) in matrix)
            {
                var row = new List<string> { $"[bold]{Markup.Escape(packageId)}[/]" };
                foreach (var project in solution.Projects)
                {
                    var entry = entries.FirstOrDefault(e => e.ProjectName == project.Name);
                    row.Add(entry.ProjectName != null ? entry.Version : "-");
                }
                table.AddRow(row.ToArray());
            }

            AnsiConsole.Write(table);
            AnsiConsole.WriteLine();
        }

        // Version conflicts
        var conflicts = analyzer.FindVersionConflicts(solution);
        if (conflicts.Count > 0)
        {
            AnsiConsole.MarkupLine("[bold yellow]Version Conflicts[/]");
            foreach (var conflict in conflicts)
            {
                var versions = conflict.ProjectVersions
                    .GroupBy(kv => kv.Value)
                    .Select(g => $"{g.Key} ({string.Join(", ", g.Select(kv => kv.Key))})");
                AnsiConsole.MarkupLine($"  [yellow]•[/] {Markup.Escape(conflict.PackageId)}: {string.Join(", ", versions)}");
            }
            AnsiConsole.WriteLine();
        }

        // Common properties
        var consolidator = new PropsConsolidator(fs);
        var commonProps = consolidator.FindCommonProperties(solution);
        if (commonProps.Count > 0)
        {
            AnsiConsole.MarkupLine("[bold green]Common Properties[/] (extractable to Directory.Build.props)");
            foreach (var (key, value) in commonProps)
                AnsiConsole.MarkupLine($"  [green]•[/] {key}: {Markup.Escape(value)}");
            AnsiConsole.WriteLine();
        }

        // Unused packages
        var usageAnalyzer = new UsageAnalyzer(fs);
        var unused = usageAnalyzer.FindUnusedPackages(solution);
        if (unused.Count > 0)
        {
            AnsiConsole.MarkupLine("[bold red]Potentially Unused Packages[/]");
            foreach (var (project, packages) in unused)
            {
                foreach (var pkg in packages)
                    AnsiConsole.MarkupLine($"  [red]•[/] {project}: {Markup.Escape(pkg.Id)}");
            }
            AnsiConsole.WriteLine();
        }

        if (conflicts.Count == 0 && commonProps.Count == 0 && unused.Count == 0)
            AnsiConsole.MarkupLine("[green]Solution looks clean![/]");

        return 0;
    }
}
