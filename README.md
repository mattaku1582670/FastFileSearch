# FastFileSearch

FastFileSearch is a Windows desktop app (C# WPF) for searching files by **file name** under a local or UNC shared folder path.

## Features

- Recursive file search from a root directory
- File name AND search
  - Split by half-width or full-width spaces
  - Case-insensitive matching
- Extension filters
  - `.pdf`, `.docx`, `.xlsx`, `.pptx`, `.txt`, `.csv`, `Other`
  - If nothing is selected, all extensions are included
- Result list with sorting
  - Initial order: `LastWriteTime` descending
  - User sortable by DataGrid headers
- Selected file actions
  - Show full path
  - Open containing folder with selection (`explorer.exe /select,"<fullpath>"`)
  - Open file with default app (`UseShellExecute=true`)
- Async search with cancellation support
- Status information
  - Searching/completed/canceled
  - Hit count, skip count, elapsed time
- Search history
  - Saved to `%LOCALAPPDATA%\FastFileSearch\history.json`
  - Up to 20 items
  - Duplicate query moves to the top

## Tech Stack

- .NET 10 (`net10.0-windows`)
- WPF
- Standard libraries only (no extra NuGet packages)

## Project Structure

- `FastFileSearch/App.xaml`
- `FastFileSearch/App.xaml.cs`
- `FastFileSearch/MainWindow.xaml`
- `FastFileSearch/MainWindow.xaml.cs`
- `FastFileSearch/Models/`
- `FastFileSearch/Services/`
- `ファイル検索くん.sln`

## Requirements

- Windows 10 or Windows 11
- .NET 10 SDK (for development/build)
- Access rights to target folders (including UNC shares if used)

## Build

```powershell
dotnet build .\ファイル検索くん.sln
```

## Run (Development)

```powershell
dotnet run --project .\FastFileSearch\FastFileSearch.csproj
```

## Publish (Single EXE)

### Self-contained single-file (recommended)

```powershell
dotnet publish .\FastFileSearch\FastFileSearch.csproj `
  -c Release `
  -r win-x64 `
  -p:PublishSingleFile=true `
  -p:SelfContained=true
```

Output example:

- `FastFileSearch\bin\Release\net10.0-windows\win-x64\publish\FastFileSearch.exe`

### Framework-dependent single-file

```powershell
dotnet publish .\FastFileSearch\FastFileSearch.csproj `
  -c Release `
  -r win-x64 `
  -p:PublishSingleFile=true `
  -p:SelfContained=false
```

## Error Handling Policy

- The app continues searching when directory/file access errors occur.
- Failures are counted as skipped entries and reflected in status text.
