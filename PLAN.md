# dotnet-solution-cleaner Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Build a dotnet global tool that cleans up NuGet sprawl, migrates to CPM, and consolidates .NET solutions.

**Architecture:** Direct XML parsing with System.Xml.Linq for .csproj manipulation, regex-based .sln parsing, and heuristic using-directive scanning for unused package detection. Thin CLI commands (Spectre.Console.Cli) wrapping testable core logic with IFileSystem abstraction.

**Tech Stack:** .NET 9, Spectre.Console + Spectre.Console.Cli, System.Xml.Linq, xUnit

---

## Implementation Order

### Task 1: Models
- PackageReference, ProjectInfo, SolutionInfo, VersionConflict, ProposedChange

### Task 2: Infrastructure
- IFileSystem interface + PhysicalFileSystem (real I/O)
- BackupManager (backup/restore with manifest)

### Task 3: Analysis — SolutionParser
- Parse .sln files via regex to extract project paths
- Delegate to ProjectParser for each .csproj

### Task 4: Analysis — ProjectParser
- Parse .csproj XML to extract properties, PackageReferences, ProjectReferences

### Task 5: Analysis — PackageAnalyzer
- Version conflict detection, package matrix, version resolution (highest wins)

### Task 6: Analysis — UsageAnalyzer
- Scan .cs files for using directives
- Heuristic: package ID maps to namespace prefix
- Report potentially unused packages

### Task 7: Migration — CpmMigrator
- Generate Directory.Packages.props with resolved versions
- Strip Version attributes from .csproj PackageReferences
- Backup before applying, dry-run support

### Task 8: Migration — PropsConsolidator
- Find common properties across all projects
- Generate/merge Directory.Build.props
- Remove consolidated properties from .csproj files

### Task 9: CLI Commands
- AnalyzeCommand, UnusedCommand, MigrateCpmCommand, ConsolidateCommand, RestoreCommand
- Wire up in Program.cs with Spectre.Console.Cli

### Task 10: Tests
- Unit tests for all core logic with InMemoryFileSystem
- SolutionParser, ProjectParser, PackageAnalyzer, UsageAnalyzer
- CpmMigrator, PropsConsolidator, BackupManager

### Task 11: Polish
- Lint, format, fix warnings
- README, CI workflow, LICENSE
