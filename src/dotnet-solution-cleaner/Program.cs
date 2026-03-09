using DotnetSolutionCleaner.Commands;
using Spectre.Console.Cli;

var app = new CommandApp();

app.Configure(config =>
{
    config.SetApplicationName("dotnet-solution-cleaner");

    config.AddCommand<AnalyzeCommand>("analyze")
        .WithDescription("Full analysis report of the solution");

    config.AddCommand<UnusedCommand>("unused")
        .WithDescription("Find potentially unused NuGet packages");

    config.AddCommand<MigrateCpmCommand>("migrate-cpm")
        .WithDescription("Migrate to Central Package Management");

    config.AddCommand<ConsolidateCommand>("consolidate")
        .WithDescription("Extract common properties to Directory.Build.props");

    config.AddCommand<RestoreCommand>("restore")
        .WithDescription("Undo the last operation from backup");
});

return app.Run(args);
