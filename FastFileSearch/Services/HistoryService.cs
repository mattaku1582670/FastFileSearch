using FastFileSearch.Models;
using System.IO;
using System.Text.Json;

namespace FastFileSearch.Services;

public class HistoryService
{
    private const int MaxItems = 20;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _historyFilePath;

    public HistoryService()
    {
        var appDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FastFileSearch");
        Directory.CreateDirectory(appDir);
        _historyFilePath = Path.Combine(appDir, "history.json");
    }

    public List<SearchHistoryItem> Load()
    {
        try
        {
            if (!File.Exists(_historyFilePath))
            {
                return [];
            }

            var json = File.ReadAllText(_historyFilePath);
            var items = JsonSerializer.Deserialize<List<SearchHistoryItem>>(json);
            return items ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void Save(SearchHistoryItem item)
    {
        try
        {
            var history = Load();
            var duplicateIndex = history.FindIndex(h => string.Equals(h.Query, item.Query, StringComparison.OrdinalIgnoreCase));
            if (duplicateIndex >= 0)
            {
                history.RemoveAt(duplicateIndex);
            }

            history.Insert(0, item);
            if (history.Count > MaxItems)
            {
                history = history.Take(MaxItems).ToList();
            }

            var json = JsonSerializer.Serialize(history, JsonOptions);
            File.WriteAllText(_historyFilePath, json);
        }
        catch
        {
            // 履歴保存失敗はアプリ動作に影響させない
        }
    }
}
