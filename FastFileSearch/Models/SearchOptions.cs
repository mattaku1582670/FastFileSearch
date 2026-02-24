namespace FastFileSearch.Models;

public class SearchOptions
{
    public string RootDirectory { get; init; } = string.Empty;

    public string Query { get; init; } = string.Empty;

    public HashSet<string> SelectedExtensions { get; init; } = [];

    public bool IncludeOtherExtensions { get; init; }

    public static readonly HashSet<string> KnownExtensions =
    [
        ".pdf",
        ".docx",
        ".xlsx",
        ".pptx",
        ".txt",
        ".csv"
    ];
}
