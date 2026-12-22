using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared.Views;

public partial class SettingsView : UserControl
{
    private static readonly FilePickerFileType JsonType = new("JSON file")
    {
        Patterns = ["*.json"],
        MimeTypes = ["application/json"],
        AppleUniformTypeIdentifiers = ["public.json"]
    };

    private static readonly FilePickerFileType DatabaseType = new("SQLite database")
    {
        Patterns = ["*.db"],
        MimeTypes = ["application/octet-stream"],
        AppleUniformTypeIdentifiers = ["public.data"]
    };

    private static readonly FilePickerFileType BackupType = new("Country Quiz backup")
    {
        Patterns = ["*.json", "*.db"],
        MimeTypes = ["*/*"],
        AppleUniformTypeIdentifiers = ["public.json", "public.data"]
    };

    public SettingsView()
    {
        InitializeComponent();
        CelebrationBridge.Attach(this, Sparks);
    }

    public static FilePickerSaveOptions CreateSaveOptions(BackupFormat format, string fileName) => new()
    {
        Title = "Save your Country Quiz backup",
        SuggestedFileName = fileName,
        FileTypeChoices = [format == BackupFormat.Json ? JsonType : DatabaseType],
        ShowOverwritePrompt = true
    };

    private async void OnExportJsonClick(object? sender, RoutedEventArgs e) => await ExportAsync(BackupFormat.Json);

    private async void OnExportDatabaseClick(object? sender, RoutedEventArgs e) => await ExportAsync(BackupFormat.Sqlite);

    private async Task ExportAsync(BackupFormat format)
    {
        if (DataContext is not SettingsViewModel viewModel || TopLevel.GetTopLevel(this) is not { } topLevel)
            return;

        try
        {
            var options = CreateSaveOptions(format, viewModel.CreateExportName(format));
            using var file = await topLevel.StorageProvider.SaveFilePickerAsync(options);
            if (file is null)
                return;

            var content = await viewModel.BuildExportAsync(format);
            await using (var stream = await file.OpenWriteAsync())
            {
                if (stream.CanSeek)
                    stream.SetLength(0);
                await stream.WriteAsync(content);
            }

            viewModel.ReportExported(file.Name);
        }
        catch (Exception ex)
        {
            viewModel.ReportProblem("Export failed: " + ex.Message);
        }
    }

    private async void OnImportClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel viewModel || TopLevel.GetTopLevel(this) is not { } topLevel)
            return;

        try
        {
            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose a Country Quiz backup",
                AllowMultiple = false,
                FileTypeFilter = [BackupType, FilePickerFileTypes.All]
            });
            if (files.Count == 0)
                return;

            using var file = files[0];
            await using var stream = await file.OpenReadAsync();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            viewModel.BeginImport(buffer.ToArray());
        }
        catch (Exception ex)
        {
            viewModel.ReportProblem("Could not read that file: " + ex.Message);
        }
    }
}
