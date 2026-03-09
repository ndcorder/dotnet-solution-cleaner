# Changelog

## 1.0.0 — 2026-03-09

Initial release of **dotnet-solution-cleaner**, a .NET global tool for cleaning up NuGet sprawl and consolidating .NET solutions.

### New Features

- **Solution Analysis** — Run `analyze` to get a full report of your solution: package version matrix across all projects, version conflicts, common properties that can be extracted, and potentially unused packages.

- **Unused Package Detection** — Run `unused` to find NuGet packages that are referenced but never imported in code. Uses heuristic namespace matching against `using` directives. Review results before removing — some packages (test infrastructure, analyzers) don't appear in `using` statements.

- **Central Package Management Migration** — Run `migrate-cpm` to generate a `Directory.Packages.props` file from all your `.csproj` PackageReference entries, remove `Version` attributes from project files, and resolve version conflicts automatically (highest version wins). Use `--dry-run` to preview changes first.

- **Property Consolidation** — Run `consolidate` to extract common properties (`TargetFramework`, `LangVersion`, `Nullable`, `ImplicitUsings`, etc.) shared across all projects into a `Directory.Build.props` file. Use `--dry-run` to preview.

- **Undo Support** — All file-modifying operations create a timestamped backup before applying changes. Run `restore` to revert to the pre-operation state.

- **Dry-Run Mode** — Both `migrate-cpm` and `consolidate` support `--dry-run` to show exactly what would change without touching any files.

### Security

- Path traversal protection in backup/restore operations — rejects paths that escape the solution directory.

### Installation

```bash
dotnet tool install -g dotnet-solution-cleaner
```
