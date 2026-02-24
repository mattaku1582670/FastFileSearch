using FastFileSearch.Models;
using System.IO;
using System.Text.RegularExpressions;

namespace FastFileSearch.Services;

public class FileSearchService
{
    public Task<SearchExecutionResult> SearchAsync(SearchOptions options, CancellationToken cancellationToken)
    {
        return Task.Run(() => SearchInternal(options, cancellationToken), cancellationToken);
    }

    private static SearchExecutionResult SearchInternal(SearchOptions options, CancellationToken cancellationToken)
    {
        var results = new List<FileSearchResult>();
        var skipped = 0;
        var tokens = ParseTokens(options.Query);

        foreach (var filePath in EnumerateFilesSafe(options.RootDirectory, () => skipped++, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            FileInfo fileInfo;
            try
            {
                fileInfo = new FileInfo(filePath);
            }
            catch
            {
                skipped++;
                continue;
            }

            var fileName = fileInfo.Name;
            if (!IsTokenMatch(fileName, tokens))
            {
                continue;
            }

            if (!IsExtensionMatch(fileInfo.Extension, options))
            {
                continue;
            }

            results.Add(new FileSearchResult
            {
                FileName = fileInfo.Name,
                FullPath = fileInfo.FullName,
                DirectoryPath = fileInfo.DirectoryName ?? string.Empty,
                LastWriteTime = fileInfo.LastWriteTime,
                SizeBytes = fileInfo.Length
            });
        }

        var sorted = results
            .OrderByDescending(r => r.LastWriteTime)
            .ToList();

        return new SearchExecutionResult
        {
            Results = sorted,
            SkippedCount = skipped
        };
    }

    private static IEnumerable<string> EnumerateFilesSafe(
        string rootDirectory,
        Action onSkip,
        CancellationToken cancellationToken)
    {
        var pending = new Stack<string>();
        pending.Push(rootDirectory);

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = pending.Pop();

            IEnumerable<string> subDirectories;
            try
            {
                subDirectories = Directory.EnumerateDirectories(current);
            }
            catch
            {
                onSkip();
                continue;
            }

            foreach (var dir in EnumerateSequenceSafe(subDirectories, onSkip))
            {
                pending.Push(dir);
            }

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(current);
            }
            catch
            {
                onSkip();
                continue;
            }

            foreach (var file in EnumerateSequenceSafe(files, onSkip))
            {
                yield return file;
            }
        }
    }

    private static IEnumerable<string> EnumerateSequenceSafe(IEnumerable<string> source, Action onSkip)
    {
        using var enumerator = source.GetEnumerator();
        while (true)
        {
            bool moved;
            try
            {
                moved = enumerator.MoveNext();
            }
            catch
            {
                onSkip();
                yield break;
            }

            if (!moved)
            {
                yield break;
            }

            yield return enumerator.Current;
        }
    }

    private static List<string> ParseTokens(string query)
    {
        return Regex
            .Split(query ?? string.Empty, @"[\s\u3000]+")
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList();
    }

    private static bool IsTokenMatch(string fileName, IReadOnlyCollection<string> tokens)
    {
        if (tokens.Count == 0)
        {
            return true;
        }

        return tokens.All(token => fileName.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsExtensionMatch(string extension, SearchOptions options)
    {
        var normalized = (extension ?? string.Empty).ToLowerInvariant();
        var anySelected = options.SelectedExtensions.Count > 0 || options.IncludeOtherExtensions;

        if (!anySelected)
        {
            return true;
        }

        if (options.SelectedExtensions.Contains(normalized))
        {
            return true;
        }

        if (options.IncludeOtherExtensions)
        {
            return !SearchOptions.KnownExtensions.Contains(normalized);
        }

        return false;
    }
}
