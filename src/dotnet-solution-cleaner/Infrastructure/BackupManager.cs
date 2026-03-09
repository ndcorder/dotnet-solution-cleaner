namespace DotnetSolutionCleaner.Infrastructure;

public class BackupManager
{
    private readonly IFileSystem _fs;
    private readonly string _solutionDir;

    public BackupManager(IFileSystem fs, string solutionDir)
    {
        _fs = fs;
        _solutionDir = NormalizePath(solutionDir);
    }

    public string BackupDir => NormalizePath(Path.Combine(_solutionDir, ".solution-cleaner-backup"));

    public string CreateBackup(IEnumerable<string> filePaths)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        var backupDir = $"{BackupDir}/{timestamp}";
        _fs.CreateDirectory(backupDir);

        var manifestEntries = new List<string>();

        foreach (var filePath in filePaths)
        {
            if (!_fs.FileExists(filePath)) continue;

            var relativePath = Path.GetRelativePath(_solutionDir, filePath);
            relativePath = NormalizePath(relativePath);

            if (relativePath.Contains(".."))
                throw new InvalidOperationException($"Path escapes solution directory: {filePath}");

            var backupPath = $"{backupDir}/{relativePath}";

            var dir = _fs.GetDirectoryName(backupPath);
            if (dir != null) _fs.CreateDirectory(dir);

            _fs.CopyFile(filePath, backupPath);
            manifestEntries.Add(relativePath);
        }

        _fs.WriteAllText($"{backupDir}/manifest.txt", string.Join("\n", manifestEntries));
        _fs.WriteAllText($"{BackupDir}/latest.txt", backupDir);

        return backupDir;
    }

    public string? GetLatestBackup()
    {
        var latestPath = $"{BackupDir}/latest.txt";
        if (!_fs.FileExists(latestPath)) return null;
        return _fs.ReadAllText(latestPath).Trim();
    }

    public void Restore(string backupDir)
    {
        var manifestPath = $"{backupDir}/manifest.txt";
        if (!_fs.FileExists(manifestPath))
            throw new InvalidOperationException($"No manifest found in backup: {backupDir}");

        var manifest = _fs.ReadAllText(manifestPath);
        var files = manifest.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var relativePath in files)
        {
            if (relativePath.Contains(".."))
                throw new InvalidOperationException($"Manifest contains path traversal: {relativePath}");

            var backupFilePath = $"{backupDir}/{relativePath}";
            var originalPath = NormalizePath(Path.Combine(_solutionDir, relativePath));

            if (!_fs.FileExists(backupFilePath)) continue;

            var dir = _fs.GetDirectoryName(originalPath);
            if (dir != null) _fs.CreateDirectory(dir);

            _fs.CopyFile(backupFilePath, originalPath);
        }
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');
}
