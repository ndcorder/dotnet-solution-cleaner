namespace DotnetSolutionCleaner.Models;

public record PackageReference(
    string Id,
    string? Version,
    string? Condition = null);

public record ProjectInfo(
    string Path,
    string Name,
    Dictionary<string, string> Properties,
    List<PackageReference> PackageReferences,
    List<string> ProjectReferences);

public record SolutionInfo(
    string Path,
    List<ProjectInfo> Projects);

public record VersionConflict(
    string PackageId,
    Dictionary<string, string> ProjectVersions);

public enum ChangeType
{
    Create,
    Modify,
    Delete
}

public record ProposedChange(
    string FilePath,
    ChangeType Type,
    string Description,
    string? OldContent = null,
    string? NewContent = null);

public record CpmMigrationResult(
    List<ProposedChange> Changes,
    List<VersionConflict> Conflicts,
    Dictionary<string, string> ResolvedVersions);

public record ConsolidationResult(
    List<ProposedChange> Changes,
    Dictionary<string, string> CommonProperties);
