using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Migration;
using DotnetSolutionCleaner.Models;
using Spectre.Console;
using Spectre.Console.Cli;

namespace DotnetSolutionCleaner.Commands;

public class ConsolidateCommand : Command<DryRunSettings>
{
    protected override int Execute(CommandContext context, DryRunSettings settings, CancellationToken cancellationToken)
    {
        var fs = new PhysicalFileSystem();
        var solutionPath = settings.GetSolutionPath();

        var mode = settings.DryRun ? "[yellow](dry-run)[/] " : "";
        AnsiConsole.MarkupLine($"[bold]{mode}Consolidating common properties[/]...\n");

        var parser = new SolutionParser(fs);
        var solution = parser.Parse(solutionPath);

        var consolidator = new PropsConsolidator(fs);
        var result = consolidator.Consolidate(solution, settings.DryRun);

        if (result.CommonProperties.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No common properties found to consolidate.[/]");
            return 0;
        }

        AnsiConsole.MarkupLine("[bold]Common properties found:[/]");
        foreach (var (key, value) in result.CommonProperties)
            AnsiConsole.MarkupLine($"  • {key}: {Markup.Escape(value)}");
        AnsiConsole.WriteLine();

        foreach (var change in result.Changes)
        {
            var icon = change.Type switch
            {
                ChangeType.Create => "[green]+[/]",
                ChangeType.Modify => "[yellow]~[/]",
                ChangeType.Delete => "[red]-[/]",
                _ => " "
            };
            AnsiConsole.MarkupLine($"  {icon} {change.Description}");
        }

        if (settings.DryRun)
            AnsiConsole.MarkupLine("\n[yellow]No files were modified. Run without --dry-run to apply changes.[/]");
        else
            AnsiConsole.MarkupLine("\n[green]Consolidation complete. Use 'restore' command to undo.[/]");

        return 0;
    }
}
