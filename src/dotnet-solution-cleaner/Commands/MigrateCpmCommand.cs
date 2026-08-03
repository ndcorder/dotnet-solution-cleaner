using DotnetSolutionCleaner.Analysis;
using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Migration;
using DotnetSolutionCleaner.Models;
using Spectre.Console;
using Spectre.Console.Cli;

namespace DotnetSolutionCleaner.Commands;

public class MigrateCpmCommand : Command<DryRunSettings>
{
    protected override int Execute(CommandContext context, DryRunSettings settings, CancellationToken cancellationToken)
    {
        var fs = new PhysicalFileSystem();
        var solutionPath = settings.GetSolutionPath();

        var mode = settings.DryRun ? "[yellow](dry-run)[/] " : "";
        AnsiConsole.MarkupLine($"[bold]{mode}Migrating to Central Package Management[/]...\n");

        var parser = new SolutionParser(fs);
        var solution = parser.Parse(solutionPath);

        var migrator = new CpmMigrator(fs);
        var result = migrator.Migrate(solution, settings.DryRun);

        if (result.Conflicts.Count > 0)
        {
            AnsiConsole.MarkupLine("[bold yellow]Version Conflicts (resolved to highest)[/]");
            foreach (var conflict in result.Conflicts)
            {
                var versions = conflict.ProjectVersions
                    .GroupBy(kv => kv.Value)
                    .Select(g => $"{g.Key} ({string.Join(", ", g.Select(kv => kv.Key))})");
                AnsiConsole.MarkupLine($"  [yellow]•[/] {Markup.Escape(conflict.PackageId)}: {string.Join(", ", versions)}");
            }
            AnsiConsole.WriteLine();
        }

        AnsiConsole.MarkupLine($"[bold]Resolved {result.ResolvedVersions.Count} packages[/]");
        foreach (var (id, version) in result.ResolvedVersions.OrderBy(kvp => kvp.Key))
            AnsiConsole.MarkupLine($"  • {Markup.Escape(id)} → {version}");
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
            AnsiConsole.MarkupLine("\n[green]Migration complete. Use 'restore' command to undo.[/]");

        return 0;
    }
}
