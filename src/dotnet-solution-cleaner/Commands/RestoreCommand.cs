using DotnetSolutionCleaner.Infrastructure;
using Spectre.Console;
using Spectre.Console.Cli;

namespace DotnetSolutionCleaner.Commands;

public class RestoreCommand : Command<SolutionSettings>
{
    protected override int Execute(CommandContext context, SolutionSettings settings, CancellationToken cancellationToken)
    {
        var fs = new PhysicalFileSystem();
        var solutionPath = settings.GetSolutionPath();
        var solutionDir = Path.GetDirectoryName(Path.GetFullPath(solutionPath))
            ?? throw new InvalidOperationException("Cannot determine solution directory");

        var backup = new BackupManager(fs, solutionDir);
        var latestBackup = backup.GetLatestBackup();

        if (latestBackup == null)
        {
            AnsiConsole.MarkupLine("[yellow]No backup found. Nothing to restore.[/]");
            return 1;
        }

        AnsiConsole.MarkupLine($"[bold]Restoring from backup:[/] {Markup.Escape(latestBackup)}\n");

        backup.Restore(latestBackup);

        AnsiConsole.MarkupLine("[green]Restore complete.[/]");
        return 0;
    }
}
