# dotnet-solution-cleaner — Project Specification

**20. dotnet-solution-cleaner**

*Clean up NuGet sprawl, migrate to Central Package Management, and
consolidate your .NET solution.*

  --------------------- -------------------------------------------------
  **Language**          C# / .NET 8+ (global tool)

  **Distribution**      NuGet (dotnet tool install -g
                        dotnet-solution-cleaner)

  **Build Time**        5--7 days

  **License**           MIT

  **Category**          Developer Tooling / .NET
  --------------------- -------------------------------------------------

**Problem**

Large .NET solutions accumulate technical debt: duplicate NuGet package
versions across projects, unused package references, inconsistent
TargetFrameworks, and no Central Package Management. Migrating to CPM,
consolidating Directory.Build.props, and cleaning up NuGet references is
tedious manual work across dozens of .csproj files.

**Solution**

A dotnet global tool that analyzes a .NET solution and performs
automated cleanup: identifies unused NuGet references, migrates to
Central Package Management (Directory.Packages.props), consolidates
common properties into Directory.Build.props, and reports version
inconsistencies.

**Core Features**

- **Unused package detection:** Analyzes using directives and assembly
  references to identify NuGet packages that are referenced but never
  used in code.

- **CPM migration:** Generates a Directory.Packages.props file from all
  .csproj PackageReference entries, removes Version attributes from
  .csproj files, and handles version conflicts with clear reporting.

- **Version consolidation report:** Shows a matrix of all packages
  across projects, highlighting version mismatches.

- **Directory.Build.props extraction:** Identifies common properties
  across .csproj files (TargetFramework, LangVersion, Nullable,
  ImplicitUsings) and extracts them to Directory.Build.props.

- **Dry-run mode:** Shows all proposed changes without modifying any
  files. Outputs a diff-style report.

- **Undo support:** Creates a backup of all modified files and provides
  a restore command.

**Technical Architecture**

A dotnet global tool using Microsoft.Build.Locator and
Microsoft.CodeAnalysis.MSBuild for solution/project analysis. Unused
package detection builds a graph of assembly references vs. actual using
directives across the solution. CPM migration reads all .csproj files,
extracts PackageReference elements, deduplicates versions (latest wins,
with conflict reporting), and rewrites files. XML manipulation uses
System.Xml.Linq for clean, whitespace-preserving edits.

**CLI / API Surface**

> dotnet solution-cleaner analyze # full analysis report
>
> dotnet solution-cleaner unused # find unused packages
>
> dotnet solution-cleaner migrate-cpm # migrate to Central Package
> Management
>
> dotnet solution-cleaner migrate-cpm --dry-run # preview changes only
>
> dotnet solution-cleaner consolidate # extract common props
>
> dotnet solution-cleaner restore # undo last operation

**Key Dependencies**

- Microsoft.Build.Locator

- Microsoft.CodeAnalysis.MSBuild

- System.Xml.Linq (stdlib)

- Spectre.Console (for rich output)

**Scope Boundaries**

**In scope:** Unused package detection, CPM migration, version
consolidation, Directory.Build.props extraction. Dry-run and undo.

**Out of scope:** NuGet vulnerability scanning (use dotnet list package
--vulnerable). Framework upgrade (use upgrade-assistant). Code
refactoring.

**Success Criteria**

- Successfully migrates a 20-project solution to CPM

- Unused package detection matches manual audit on 3 real solutions

- Dry-run output is clear enough to review in a PR