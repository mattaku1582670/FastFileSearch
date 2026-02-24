namespace FastFileSearch.Models;

public class FileSearchResult
{
    public string FileName { get; init; } = string.Empty;

    public string FullPath { get; init; } = string.Empty;

    public string DirectoryPath { get; init; } = string.Empty;

    public DateTime LastWriteTime { get; init; }

    public long SizeBytes { get; init; }
}
