namespace FastFileSearch.Models;

public class SearchHistoryItem
{
    public string Query { get; set; } = string.Empty;

    public List<string> SelectedExtensions { get; set; } = [];

    public bool IncludeOtherExtensions { get; set; }

    public override string ToString()
    {
        return Query;
    }
}
