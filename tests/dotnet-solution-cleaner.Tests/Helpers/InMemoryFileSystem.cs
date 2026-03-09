using DotnetSolutionCleaner.Infrastructure;

namespace DotnetSolutionCleaner.Tests.Helpers;

public class InMemoryFileSystem : IFileSystem
{
    private readonly Dictionary<string, string> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _directories = new(StringComparer.OrdinalIgnoreCase);

    public void AddFile(string path, string content)
    {
        var normalized = NormalizePath(path);
        _files[normalized] = content;
        var dir = GetDirectoryName(normalized);
        while (!string.IsNullOrEmpty(dir))
        {
            _directories.Add(dir);
            dir = GetDirectoryName(dir);
        }
    }

    public string ReadAllText(string path)
    {
        var normalized = NormalizePath(path);
        return _files.TryGetValue(normalized, out var content)
            ? content
            : throw new FileNotFoundException($"File not found: {path}", path);
    }

    public void WriteAllText(string path, string content)
    {
        var normalized = NormalizePath(path);
        _files[normalized] = content;
        var dir = GetDirectoryName(normalized);
        while (!string.IsNullOrEmpty(dir))
        {
            _directories.Add(dir);
            dir = GetDirectoryName(dir);
        }
    }

    public bool FileExists(string path) => _files.ContainsKey(NormalizePath(path));

    public bool DirectoryExists(string path) => _directories.Contains(NormalizePath(path));

    public IEnumerable<string> GetFiles(string directory, string searchPattern, SearchOption searchOption)
    {
        var normalizedDir = NormalizePath(directory);

        return _files.Keys.Where(f =>
        {
            if (!f.StartsWith(normalizedDir + "/", StringComparison.OrdinalIgnoreCase) &&
                !f.Equals(normalizedDir, StringComparison.OrdinalIgnoreCase))
                return false;

            if (searchOption == SearchOption.TopDirectoryOnly)
            {
                var relative = f[(normalizedDir.Length + 1)..];
                if (relative.Contains('/'))
                    return false;
            }

            return MatchesPattern(f, searchPattern);
        });
    }

    public void CreateDirectory(string path) => _directories.Add(NormalizePath(path));

    public void CopyFile(string source, string destination)
    {
        var content = ReadAllText(source);
        WriteAllText(destination, content);
    }

    public string GetFullPath(string path) => NormalizePath(path);

    public string? GetDirectoryName(string path)
    {
        var normalized = NormalizePath(path);
        var idx = normalized.LastIndexOf('/');
        return idx > 0 ? normalized[..idx] : null;
    }

    public IReadOnlyDictionary<string, string> AllFiles => _files;

    private static string NormalizePath(string path) => path.Replace('\\', '/').TrimEnd('/');

    private static bool MatchesPattern(string filePath, string pattern)
    {
        if (pattern == "*.*" || pattern == "*") return true;

        var fileName = filePath.Contains('/')
            ? filePath[(filePath.LastIndexOf('/') + 1)..]
            : filePath;

        if (pattern.StartsWith("*."))
        {
            var ext = pattern[1..]; // e.g. ".cs"
            return fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase);
        }

        return fileName.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }
}
