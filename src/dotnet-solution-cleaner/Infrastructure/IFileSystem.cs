namespace DotnetSolutionCleaner.Infrastructure;

public interface IFileSystem
{
    string ReadAllText(string path);
    void WriteAllText(string path, string content);
    bool FileExists(string path);
    bool DirectoryExists(string path);
    IEnumerable<string> GetFiles(string directory, string searchPattern, SearchOption searchOption);
    void CreateDirectory(string path);
    void CopyFile(string source, string destination);
    string GetFullPath(string path);
    string? GetDirectoryName(string path);
}

public class PhysicalFileSystem : IFileSystem
{
    public string ReadAllText(string path) => File.ReadAllText(path);
    public void WriteAllText(string path, string content) => File.WriteAllText(path, content);
    public bool FileExists(string path) => File.Exists(path);
    public bool DirectoryExists(string path) => Directory.Exists(path);

    public IEnumerable<string> GetFiles(string directory, string searchPattern, SearchOption searchOption)
        => Directory.GetFiles(directory, searchPattern, searchOption);

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);
    public void CopyFile(string source, string destination) => File.Copy(source, destination, true);
    public string GetFullPath(string path) => Path.GetFullPath(path);
    public string? GetDirectoryName(string path) => Path.GetDirectoryName(path);
}
