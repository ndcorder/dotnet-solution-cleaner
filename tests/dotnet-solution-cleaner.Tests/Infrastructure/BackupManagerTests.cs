using DotnetSolutionCleaner.Infrastructure;
using DotnetSolutionCleaner.Tests.Helpers;

namespace DotnetSolutionCleaner.Tests.Infrastructure;

public class BackupManagerTests
{
    [Fact]
    public void CreateBackup_CopiesFiles()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/src/A/A.csproj", "<Project />");
        fs.AddFile("/solution/src/B/B.csproj", "<Project />");

        var backup = new BackupManager(fs, "/solution");
        var backupDir = backup.CreateBackup(["/solution/src/A/A.csproj", "/solution/src/B/B.csproj"]);

        Assert.True(fs.FileExists($"{backupDir}/src/A/A.csproj"));
        Assert.True(fs.FileExists($"{backupDir}/src/B/B.csproj"));
        Assert.True(fs.FileExists($"{backupDir}/manifest.txt"));
    }

    [Fact]
    public void CreateBackup_WritesLatestTxt()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/file.txt", "content");

        var backup = new BackupManager(fs, "/solution");
        var backupDir = backup.CreateBackup(["/solution/file.txt"]);

        Assert.True(fs.FileExists("/solution/.solution-cleaner-backup/latest.txt"));
        var latest = fs.ReadAllText("/solution/.solution-cleaner-backup/latest.txt");
        Assert.Equal(backupDir, latest);
    }

    [Fact]
    public void GetLatestBackup_ReturnsLatest()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/file.txt", "content");

        var backup = new BackupManager(fs, "/solution");
        var backupDir = backup.CreateBackup(["/solution/file.txt"]);

        var latest = backup.GetLatestBackup();

        Assert.Equal(backupDir, latest);
    }

    [Fact]
    public void GetLatestBackup_NoBackup_ReturnsNull()
    {
        var fs = new InMemoryFileSystem();
        var backup = new BackupManager(fs, "/solution");

        Assert.Null(backup.GetLatestBackup());
    }

    [Fact]
    public void Restore_RestoresFiles()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/file.txt", "original");

        var backup = new BackupManager(fs, "/solution");
        var backupDir = backup.CreateBackup(["/solution/file.txt"]);

        // Modify the file
        fs.WriteAllText("/solution/file.txt", "modified");
        Assert.Equal("modified", fs.ReadAllText("/solution/file.txt"));

        // Restore
        backup.Restore(backupDir);

        Assert.Equal("original", fs.ReadAllText("/solution/file.txt"));
    }

    [Fact]
    public void Restore_InvalidBackup_ThrowsException()
    {
        var fs = new InMemoryFileSystem();
        var backup = new BackupManager(fs, "/solution");

        Assert.Throws<InvalidOperationException>(() => backup.Restore("/nonexistent/backup"));
    }

    [Fact]
    public void CreateBackup_PathTraversal_ThrowsException()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/outside/evil.txt", "malicious");

        var backup = new BackupManager(fs, "/solution");

        Assert.Throws<InvalidOperationException>(() =>
            backup.CreateBackup(["/outside/evil.txt"]));
    }

    [Fact]
    public void Restore_PathTraversalInManifest_ThrowsException()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/.solution-cleaner-backup/test/manifest.txt", "../../etc/passwd");

        var backup = new BackupManager(fs, "/solution");

        Assert.Throws<InvalidOperationException>(() =>
            backup.Restore("/solution/.solution-cleaner-backup/test"));
    }

    [Fact]
    public void CreateBackup_SkipsNonExistentFiles()
    {
        var fs = new InMemoryFileSystem();
        fs.AddFile("/solution/exists.txt", "content");

        var backup = new BackupManager(fs, "/solution");
        var backupDir = backup.CreateBackup(["/solution/exists.txt", "/solution/missing.txt"]);

        Assert.True(fs.FileExists($"{backupDir}/exists.txt"));
        var manifest = fs.ReadAllText($"{backupDir}/manifest.txt");
        Assert.Contains("exists.txt", manifest);
        Assert.DoesNotContain("missing.txt", manifest);
    }
}
