namespace FastFileSearch.Models;

public class SearchExecutionResult
{
    public List<FileSearchResult> Results { get; init; } = [];

    public int SkippedCount { get; init; }
}
