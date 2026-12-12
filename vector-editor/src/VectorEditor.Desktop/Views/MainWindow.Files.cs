using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Files;
using VectorEditor.Core.Geometry;
using VectorEditor.Desktop.Files;

namespace VectorEditor.Desktop.Views;

public partial class MainWindow
{
    private static readonly FilePickerFileType DrawingType = new("Проекты и изображения (.vector, .svg)")
    {
        Patterns = ["*.vector", "*.svg"],
    };

    private static readonly FilePickerFileType ProjectType = new("Проект редактора (.vector)")
    {
        Patterns = ["*.vector"],
    };

    private static readonly FilePickerFileType SvgType = new("Векторное изображение (.svg)")
    {
        Patterns = ["*.svg"],
        MimeTypes = ["image/svg+xml"],
        AppleUniformTypeIdentifiers = ["public.svg-image"],
    };

    private bool _fileOperation;
    private bool _allowClose;

    private async void New_Click(object? sender, RoutedEventArgs e) => await RunFileActionAsync(NewAsync);
    private async void Open_Click(object? sender, RoutedEventArgs e) => await RunFileActionAsync(OpenAsync);
    private async void Save_Click(object? sender, RoutedEventArgs e) => await RunFileActionAsync(() => SaveAsync());
    private async void Export_Click(object? sender, RoutedEventArgs e) => await RunFileActionAsync(ExportAsync);

    private async Task RunFileActionAsync(Func<Task> action)
    {
        if (_fileOperation)
            return;

        _fileOperation = true;
        Board.CancelGesture();
        FileActions.IsEnabled = Workspace.IsEnabled = false;
        try
        {
            await action();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException)
        {
            StatusText.Text = $"Ошибка файла. {error.Message}";
        }
        finally
        {
            _fileOperation = false;
            FileActions.IsEnabled = Workspace.IsEnabled = true;
        }
    }

    private async Task NewAsync()
    {
        if (await ConfirmDocumentChangeAsync())
            Load(VectorDocument.Empty, null);
    }

    private async Task OpenAsync()
    {
        if (!await ConfirmDocumentChangeAsync())
            return;

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Открыть рисунок",
            FileTypeFilter = [DrawingType, ProjectType, SvgType],
        });
        if (files.FirstOrDefault() is not { } file)
            return;

        using (file)
        {
            string path = LocalPath(file);
            await using Stream stream = await file.OpenReadAsync();
            bool isSvg = Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase);
            VectorDocument document = isSvg ? await SvgImporter.ReadAsync(stream) : await ProjectFile.ReadAsync(stream);
            if (!isSvg)
                SvgImporter.ValidatePaths(document);
            Load(document, path, isSvg);
        }
    }

    private async Task<bool> SaveAsync(bool saveAs = false)
    {
        string? path = saveAs ? null : _projectPath;
        path ??= await ChooseSavePathAsync(ProjectType, "vector", "Сохранить проект");
        if (path is null)
            return false;

        await WriteFileAsync(path, stream => ProjectFile.WriteAsync(stream, _session.Document));
        _projectPath = path;
        Apply(_session.MarkSaved, $"Проект сохранён · {Path.GetFileName(path)}");
        return true;
    }

    private async Task ExportAsync()
    {
        string? path = await ChooseSavePathAsync(SvgType, "svg", "Экспорт SVG");
        if (path is null)
            return;

        await WriteFileAsync(path, stream => SvgExporter.WriteAsync(stream, _session.Document));
        StatusText.Text = $"SVG сохранён · {Path.GetFileName(path)}";
    }

    private async Task<string?> ChooseSavePathAsync(FilePickerFileType type, string extension, string title)
    {
        using IStorageFile? file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            DefaultExtension = extension,
            SuggestedFileName = _projectPath is null ? _importedName ?? "Рисунок" : Path.GetFileNameWithoutExtension(_projectPath),
            FileTypeChoices = [type],
            ShowOverwritePrompt = true,
        });

        return file is null ? null : LocalPath(file);
    }

    private static string LocalPath(IStorageFile file) =>
        file.TryGetLocalPath() ?? throw new IOException("Выбери файл на локальном диске.");

    private static async Task WriteFileAsync(string path, Func<Stream, Task> write)
    {
        string temporary = Path.Combine(Path.GetDirectoryName(path)!, $".vector-editor-{Guid.NewGuid():N}.tmp");
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 8192, useAsync: true);
        try
        {
            await using (stream)
                await write(stream);

            File.Move(temporary, path, overwrite: true);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }

    private void Load(VectorDocument document, string? path, bool isSvg = false)
    {
        _projectPath = isSvg ? null : path;
        _importedName = isSvg ? Path.GetFileNameWithoutExtension(path) : null;
        _tool = document.Shapes.Count == 0 ? ShapeKind.Rectangle : null;
        Board.ResetView();
        string status = isSvg ? $"SVG открыт · {Path.GetFileName(path)}"
            : path is null ? "Новый документ" : $"Проект открыт · {Path.GetFileName(path)}";
        Apply(() => _session.Load(document), status);
    }

    private async Task<bool> ConfirmDocumentChangeAsync()
    {
        if (!_session.IsModified)
            return true;

        bool? answer = await new DiscardWindow().ShowDialog<bool?>(this);
        return answer switch
        {
            true => await SaveAsync(),
            false => true,
            null => false,
        };
    }

    private async void Window_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose || (!_fileOperation && !_session.IsModified))
            return;

        e.Cancel = true;
        await RunFileActionAsync(async () =>
        {
            if (!await ConfirmDocumentChangeAsync())
                return;

            _allowClose = true;
            Close();
        });
    }
}
