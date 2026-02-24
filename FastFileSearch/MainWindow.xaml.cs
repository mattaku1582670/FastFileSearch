using FastFileSearch.Models;
using FastFileSearch.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Forms = System.Windows.Forms;
using WpfCheckBox = System.Windows.Controls.CheckBox;
using WpfMessageBox = System.Windows.MessageBox;

namespace FastFileSearch;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<FileSearchResult> _results = [];
    private readonly ObservableCollection<SearchHistoryItem> _historyItems = [];
    private readonly FileSearchService _searchService = new();
    private readonly HistoryService _historyService = new();
    private CancellationTokenSource? _searchCts;

    public MainWindow()
    {
        InitializeComponent();
        InitializeDataBindings();
        LoadHistory();
    }

    private void InitializeDataBindings()
    {
        ResultsDataGrid.ItemsSource = _results;
        QueryComboBox.ItemsSource = _historyItems;

        var view = (ListCollectionView)CollectionViewSource.GetDefaultView(ResultsDataGrid.ItemsSource);
        view.SortDescriptions.Clear();
        view.SortDescriptions.Add(new SortDescription(nameof(FileSearchResult.LastWriteTime), ListSortDirection.Descending));
    }

    private void LoadHistory()
    {
        var loaded = _historyService.Load();
        _historyItems.Clear();
        foreach (var item in loaded)
        {
            _historyItems.Add(item);
        }
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        if (_searchCts is not null)
        {
            return;
        }

        var root = RootPathTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(root))
        {
            WpfMessageBox.Show("Please specify a root directory.");
            return;
        }

        if (!Directory.Exists(root))
        {
            WpfMessageBox.Show("The root directory does not exist. Please check the path.");
            return;
        }

        var query = QueryComboBox.Text.Trim();
        var selectedExtensions = GetSelectedExtensions();
        var includeOthers = OtherCheckBox.IsChecked == true;

        var options = new SearchOptions
        {
            RootDirectory = root,
            Query = query,
            SelectedExtensions = selectedExtensions,
            IncludeOtherExtensions = includeOthers
        };

        SetSearchingState(true);
        _results.Clear();
        SelectedPathTextBox.Text = string.Empty;
        StatusTextBlock.Text = "Searching...";

        _searchCts = new CancellationTokenSource();
        var sw = Stopwatch.StartNew();

        try
        {
            var execution = await _searchService.SearchAsync(options, _searchCts.Token);
            foreach (var item in execution.Results)
            {
                _results.Add(item);
            }

            SaveHistory(query, selectedExtensions, includeOthers);
            StatusTextBlock.Text =
                $"Done: hits={_results.Count}, skipped={execution.SkippedCount}, elapsed={sw.Elapsed.TotalSeconds:F1}s";
        }
        catch (OperationCanceledException)
        {
            StatusTextBlock.Text = $"Canceled: hits={_results.Count}, elapsed={sw.Elapsed.TotalSeconds:F1}s";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = "Search failed.";
            WpfMessageBox.Show($"Unexpected error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            sw.Stop();
            _searchCts?.Dispose();
            _searchCts = null;
            SetSearchingState(false);
        }
    }

    private void SaveHistory(string query, HashSet<string> selectedExtensions, bool includeOthers)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        var item = new SearchHistoryItem
        {
            Query = query,
            SelectedExtensions = selectedExtensions.ToList(),
            IncludeOtherExtensions = includeOthers
        };

        _historyService.Save(item);
        LoadHistory();
    }

    private HashSet<string> GetSelectedExtensions()
    {
        var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddExtensionIfChecked(PdfCheckBox, ".pdf", selected);
        AddExtensionIfChecked(DocxCheckBox, ".docx", selected);
        AddExtensionIfChecked(XlsxCheckBox, ".xlsx", selected);
        AddExtensionIfChecked(PptxCheckBox, ".pptx", selected);
        AddExtensionIfChecked(TxtCheckBox, ".txt", selected);
        AddExtensionIfChecked(CsvCheckBox, ".csv", selected);
        return selected;
    }

    private static void AddExtensionIfChecked(WpfCheckBox checkBox, string extension, ISet<string> target)
    {
        if (checkBox.IsChecked == true)
        {
            target.Add(extension);
        }
    }

    private void SetSearchingState(bool searching)
    {
        RootPathTextBox.IsEnabled = !searching;
        QueryComboBox.IsEnabled = !searching;
        SearchButton.IsEnabled = !searching;
        CancelButton.IsEnabled = searching;
        PdfCheckBox.IsEnabled = !searching;
        DocxCheckBox.IsEnabled = !searching;
        XlsxCheckBox.IsEnabled = !searching;
        PptxCheckBox.IsEnabled = !searching;
        TxtCheckBox.IsEnabled = !searching;
        CsvCheckBox.IsEnabled = !searching;
        OtherCheckBox.IsEnabled = !searching;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _searchCts?.Cancel();
    }

    private void BrowseRootPathButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Select root folder for search."
        };

        if (Directory.Exists(RootPathTextBox.Text))
        {
            dialog.SelectedPath = RootPathTextBox.Text;
        }

        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            RootPathTextBox.Text = dialog.SelectedPath;
        }
    }

    private void ResultsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultsDataGrid.SelectedItem is FileSearchResult selected)
        {
            SelectedPathTextBox.Text = selected.FullPath;
        }
        else
        {
            SelectedPathTextBox.Text = string.Empty;
        }
    }

    private void OpenDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedFile(out var selectedPath))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{selectedPath}\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show($"Unable to open directory: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenFileButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedFile(out var selectedPath))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = selectedPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show($"Unable to open file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool TryGetSelectedFile(out string selectedPath)
    {
        selectedPath = string.Empty;

        if (ResultsDataGrid.SelectedItem is not FileSearchResult selected)
        {
            WpfMessageBox.Show("Please select a file from the result list.");
            return false;
        }

        if (!File.Exists(selected.FullPath))
        {
            WpfMessageBox.Show("The selected file no longer exists.");
            return false;
        }

        selectedPath = selected.FullPath;
        return true;
    }

    private void QueryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (QueryComboBox.SelectedItem is not SearchHistoryItem item)
        {
            return;
        }

        QueryComboBox.Text = item.Query;
        var selected = item.SelectedExtensions ?? [];
        SetExtensionCheckState(PdfCheckBox, selected, ".pdf");
        SetExtensionCheckState(DocxCheckBox, selected, ".docx");
        SetExtensionCheckState(XlsxCheckBox, selected, ".xlsx");
        SetExtensionCheckState(PptxCheckBox, selected, ".pptx");
        SetExtensionCheckState(TxtCheckBox, selected, ".txt");
        SetExtensionCheckState(CsvCheckBox, selected, ".csv");
        OtherCheckBox.IsChecked = item.IncludeOtherExtensions;
    }

    private static void SetExtensionCheckState(WpfCheckBox checkBox, IReadOnlyCollection<string> selectedExtensions, string extension)
    {
        checkBox.IsChecked = selectedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }
}
