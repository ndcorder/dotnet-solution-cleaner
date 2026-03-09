# dotnet-solution-cleaner

## Project Structure

- `src/dotnet-solution-cleaner/` - Main tool (dotnet global tool)
- `tests/dotnet-solution-cleaner.Tests/` - Unit and integration tests

## Coding Conventions

- **Namespace**: `DotnetSolutionCleaner` root, with sub-namespaces for each folder
- **Naming**: PascalCase for types/methods/properties, camelCase for locals/parameters
- **Nullable**: Enabled globally — no nullable warnings allowed
- **File-scoped namespaces**: Use `namespace Foo;` style
- **Immutable models**: Use records for data transfer objects
- **Async**: Use async/await for I/O operations
- **XML manipulation**: Use `System.Xml.Linq` (XDocument/XElement)

## Commit Format

```
type: short description

Longer explanation if needed.
```

Types: feat, fix, refactor, test, docs, chore

## Test Patterns

- xUnit with `[Fact]` and `[Theory]`
- Use `InMemoryFileSystem` for file I/O tests (no real disk access in unit tests)
- Test class per production class: `FooTests.cs` tests `Foo.cs`
- Arrange-Act-Assert pattern

## Build & Test Commands

```bash
dotnet build
dotnet test
dotnet build --no-incremental -warnaserror
dotnet format --verify-no-changes
```
