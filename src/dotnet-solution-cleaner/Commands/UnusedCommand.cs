using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Infrastructure;
using Spectre.Console;
using Spectre.Console.Cli;

namespace DotnetSolutionCleaner.Commands;

public class UnusedCommand : Command<SolutionSettings>
{
    protected override int Execute(CommandContext context, SolutionSettings settings, CancellationToken cancellationToken)
    {
        var fs = new PhysicalFileSystem();
        var solutionPath = settings.GetSolutionPath();

        AnsiConsole.MarkupLine($"[bold]Scanning for unused packages[/] in {Markup.Escape(Path.GetFileName(solutionPath))}...\n");

        var parser = new SolutionParser(fs);
        var solution = parser.Parse(solutionPath);

        var usageAnalyzer = new UsageAnalyzer(fs);
        var unused = usageAnalyzer.FindUnusedPackages(solution);

        if (unused.Count == 0)
        {
            AnsiConsole.MarkupLine("[green]No potentially unused packages found.[/]");
            return 0;
        }

        var table = new Table().Title("[bold]Potentially Unused Packages[/]");
        table.AddColumn("Project");
        table.AddColumn("Package");
        table.AddColumn("Version");

        foreach (var (project, packages) in unused)
        {
            foreach (var pkg in packages)
                table.AddRow(project, Markup.Escape(pkg.Id), pkg.Version ?? "(central)");
        }

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[dim]Note: Detection is heuristic (based on using directives). Verify before removing.[/]");

        return 0;
    }
}
