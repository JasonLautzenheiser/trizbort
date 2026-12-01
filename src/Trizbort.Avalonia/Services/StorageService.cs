using Trizbort.Avalonia.Localisation;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.Views.Dialogs;
using Trizbort.Domain.Application;
using Trizbort.Domain.AppSettings;
using Trizbort.Export;

namespace Trizbort.Avalonia.Services;

public class StorageService(IDialogService dialogService, ICommandService? commandService = null) : IStorageService
{
    private readonly IDialogService _dialogService = dialogService;
    private readonly ICommandService? _commandService = commandService;

    private static readonly FilePickerFileType TrizbortFileType = new(Strings.Get("storage.trizbortMapFilesTrizbort", "Trizbort Map Files (*.trizbort)"))
    {
        Patterns = ["*.trizbort"]
    };

    private static readonly FilePickerFileType ThemeFileType = new(Strings.Get("storage.trizbortThemeFilesTrizbortTheme", "Trizbort Theme Files (*.trizbort-theme; *.json)"))
    {
        Patterns = ["*.trizbort-theme", "*.json"]
    };

    // .scr is what Frotz (and other Infocom-era interpreters) call a transcript ("script") file. Upper-case
    // patterns too: Linux file pickers match case-sensitively and DOS-era interpreters write .SCR.
    private static readonly FilePickerFileType TranscriptFileType = new(Strings.Get("storage.transcriptsTxtScrLog", "Transcripts (*.txt; *.scr; *.log)"))
    {
        Patterns = ["*.txt", "*.scr", "*.log", "*.TXT", "*.SCR", "*.LOG"]
    };

    private static Window? GetWindow(TopLevel? topLevel)
    {
        if (topLevel is Window window) return window;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow;
        }
        return null;
    }

    /// <summary>
    ///   Remembers a map as the last/recent project and persists settings (best effort).
    /// </summary>
    public static void RecordProjectOpened(string fileName)
    {
        try
        {
            ApplicationSettingsController.OpenProject(fileName);
        }
        catch (Exception)
        {
            // settings are best effort; never fail an open/save because of them
        }
    }

    private static async Task<IStorageFolder?> GetProjectStartFolderAsync(TopLevel topLevel)
    {
        try
        {
            var fileName = Project.Current?.FileName;
            if (string.IsNullOrEmpty(fileName)) fileName = ApplicationSettingsController.AppSettings.LastProjectFileName;
            if (string.IsNullOrEmpty(fileName)) return null;

            var dir = Path.GetDirectoryName(fileName);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
            return await topLevel.StorageProvider.TryGetFolderFromPathAsync(dir);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<bool> OpenMapAsync(TopLevel? topLevel)
    {
        if (topLevel == null) return false;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.Get("storage.openTrizbortMap", "Open Trizbort Map"),
            AllowMultiple = false,
            SuggestedStartLocation = await GetProjectStartFolderAsync(topLevel),
            FileTypeFilter = [TrizbortFileType, FilePickerFileTypes.All]
        });

        if (files.Count == 0) return false;

        var filePath = files[0].Path.LocalPath;
        try
        {
            var project = new Project();
            var loader = new MapLoader(project);
            if (loader.LoadMap(filePath))
            {
                project.FileName = filePath;
                Project.Current = project;
                _commandService?.Session.OnMapLoaded();
                RecordProjectOpened(filePath);
                return true;
            }

            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.openMapFailed", "Open Map Failed"),
                Strings.Text("storage.unableToLoadMapFile", "Unable to load map file '{0}'. The file format may be invalid or corrupt.", Path.GetFileName(filePath)));
            return false;
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.openMapError", "Open Map Error"),
                Strings.Text("storage.errorOpeningMapFile", "Error opening map file '{0}':\n{1}", Path.GetFileName(filePath), ex.Message));
            return false;
        }
    }

    public async Task<bool> OpenMapFromPathAsync(string path, TopLevel? topLevel)
    {
        try
        {
            var project = new Project();
            var loader = new MapLoader(project);
            if (loader.LoadMap(path))
            {
                project.FileName = path;
                Project.Current = project;
                _commandService?.Session.OnMapLoaded();
                RecordProjectOpened(path);
                return true;
            }

            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.openMapFailed", "Open Map Failed"),
                Strings.Text("storage.unableToLoadMapFile", "Unable to load map file '{0}'. The file format may be invalid or corrupt.", Path.GetFileName(path)));
            return false;
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.openMapError", "Open Map Error"),
                Strings.Text("storage.errorOpeningMapFile", "Error opening map file '{0}':\n{1}", Path.GetFileName(path), ex.Message));
            return false;
        }
    }

    public async Task<bool> SaveMapAsync(TopLevel? topLevel, bool saveAs = false)
    {
        if (topLevel == null) return false;

        var currentProject = Project.Current;
        var originalFileName = currentProject.FileName;
        var filePath = originalFileName;
        var pickedPath = filePath;
        var viaPicker = false;

        // A map opened from the web has a URL as its name: Save redirects to Save As.
        if (saveAs || string.IsNullOrEmpty(filePath) || RecentFiles.IsUrl(filePath))
        {
            var suggestedName = string.IsNullOrEmpty(currentProject.FileName)
                ? (string.IsNullOrEmpty(currentProject.Title) ? Strings.Get("storage.untitled", "Untitled") : currentProject.Title)
                : Path.GetFileNameWithoutExtension(currentProject.FileName);

            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Strings.Get("storage.saveTrizbortMap", "Save Trizbort Map"),
                DefaultExtension = "trizbort",
                SuggestedFileName = suggestedName,
                SuggestedStartLocation = await GetProjectStartFolderAsync(topLevel),
                ShowOverwritePrompt = true,
                FileTypeChoices = [TrizbortFileType, FilePickerFileTypes.All]
            });

            if (file == null) return false;
            filePath = file.Path.LocalPath;
            pickedPath = filePath;
            viaPicker = true;
        }

        if (!string.Equals(Path.GetExtension(filePath), ".trizbort", StringComparison.Ordinal))
        {
            filePath = Path.ChangeExtension(filePath, ".trizbort");
        }

        if ((!string.Equals(filePath, pickedPath, StringComparison.Ordinal) || (viaPicker && OverwriteGuard.PickerMayNotConfirm)) && File.Exists(filePath))
        {
            var replace = await _dialogService.ShowConfirmationAsync(
                GetWindow(topLevel),
                Strings.Get("storage.confirmOverwrite", "Confirm Overwrite"),
                Strings.Text("storage.alreadyExistsReplaceIt", "'{0}' already exists. Replace it?", Path.GetFileName(filePath)));
            if (!replace) return false;
        }

        try
        {
            currentProject.FileName = filePath;
            if (currentProject.Save())
            {
                _commandService?.Session.MarkSaved();
                RecordProjectOpened(filePath);
                return true;
            }

            currentProject.FileName = originalFileName;
            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.saveMapFailed", "Save Map Failed"),
                Strings.Text("storage.failedToSaveMapTo", "Failed to save map to '{0}'.", Path.GetFileName(filePath)));
            return false;
        }
        catch (Exception ex)
        {
            currentProject.FileName = originalFileName;
            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.saveMapError", "Save Map Error"),
                Strings.Text("storage.errorSavingMapTo", "Error saving map to '{0}':\n{1}", Path.GetFileName(filePath), ex.Message));
            return false;
        }
    }

    public async Task<bool> ExportCodeAsync(TopLevel? topLevel, CodeExporter exporter)
    {
        if (topLevel == null || exporter == null) return false;

        using var scopedExporter = exporter;

        ExportLanguage? language = ExportPathMemory.TryGetLanguage(scopedExporter, out var found) ? found : null;
        var remembered = language.HasValue
            ? ExportPathMemory.Get(language.Value)
            : (Folder: string.Empty, FileName: string.Empty, Extension: string.Empty);

        var filters = new List<FilePickerFileType>();
        FilePickerFileType? preselected = null;
        foreach (var filter in scopedExporter.FileDialogFilters)
        {
            var ext = filter.Value.StartsWith('.') ? $"*{filter.Value}" : $"*.{filter.Value}";
            var fileType = new FilePickerFileType(Strings.Format(filter.Key))
            {
                Patterns = [ext]
            };
            filters.Add(fileType);
            if (preselected == null && remembered.Extension.Length > 0 &&
                string.Equals(NormaliseExtension(filter.Value), remembered.Extension, StringComparison.OrdinalIgnoreCase))
            {
                preselected = fileType;
            }
        }
        filters.Add(FilePickerFileTypes.All);

        string defaultExtension;
        string suggestedName;
        if (language.HasValue)
        {
            suggestedName = ExportNaming.SuggestedFileName(Project.Current, language.Value);
            defaultExtension = CodeExportService.DefaultExtension(language.Value);
        }
        else
        {
            suggestedName = string.IsNullOrEmpty(Project.Current.Title)
                ? (string.IsNullOrEmpty(Project.Current.FileName) ? "map" : Path.GetFileNameWithoutExtension(Project.Current.FileName))
                : Project.Current.Title;
            defaultExtension = filters.Count > 1 ? NormaliseExtension(scopedExporter.FileDialogFilters[0].Value) : string.Empty;
        }

        IStorageFolder? startFolder = null;
        if (remembered.Folder.Length > 0 && Directory.Exists(remembered.Folder))
        {
            try
            {
                startFolder = await topLevel.StorageProvider.TryGetFolderFromPathAsync(remembered.Folder);
            }
            catch
            {
                // ignore an unusable remembered folder
            }
        }

        var options = new FilePickerSaveOptions
        {
            Title = scopedExporter.FileDialogTitle,
            SuggestedFileName = suggestedName,
            DefaultExtension = defaultExtension.TrimStart('.'),
            SuggestedStartLocation = startFolder,
            ShowOverwritePrompt = true,
            FileTypeChoices = filters
        };
        if (preselected != null) options.SuggestedFileType = preselected;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(options);
        if (file == null) return false;

        return await CompleteCodeExportAsync(
            GetWindow(topLevel), scopedExporter, language, file.Path.LocalPath,
            remembered.Extension.Length > 0 ? remembered.Extension : defaultExtension);
    }

    private static string NormaliseExtension(string extension)
    {
        if (string.IsNullOrEmpty(extension)) return string.Empty;
        return extension.StartsWith('.') ? extension : "." + extension;
    }

    /// <summary>
    ///   Second half of a code export once a path has been picked: appends a missing extension, asks before
    ///   overwriting, writes the file and remembers the path. Returns false when declined or failed.
    /// </summary>
    public async Task<bool> CompleteCodeExportAsync(
        Window? owner, CodeExporter exporter, ExportLanguage? language, string pickedPath, string defaultExtension)
    {
        var exportPath = pickedPath;
        if (string.IsNullOrEmpty(Path.GetExtension(exportPath)) && !string.IsNullOrEmpty(defaultExtension))
        {
            exportPath += NormaliseExtension(defaultExtension);
        }

        try
        {
            // The picker may pre-create an empty placeholder file for an Inform 7 ".inform" bundle; the
            // exporter needs a directory there, so remove a 0-byte placeholder.
            if (File.Exists(exportPath) &&
                string.Equals(Path.GetExtension(exportPath), ".inform", StringComparison.OrdinalIgnoreCase) &&
                new FileInfo(exportPath).Length == 0)
            {
                File.Delete(exportPath);
            }
            else if (File.Exists(exportPath) || Directory.Exists(exportPath))
            {
                var replace = await _dialogService.ShowConfirmationAsync(
                    owner,
                    Strings.Get("storage.confirmOverwrite", "Confirm Overwrite"),
                    Strings.Text("storage.alreadyExistsReplaceIt", "'{0}' already exists. Replace it?", Path.GetFileName(exportPath)));
                if (!replace) return false;
            }

            exporter.Export(exportPath);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync(
                owner,
                Strings.Get("storage.exportError", "Export Error"),
                Strings.Text("storage.errorExportingCodeTo", "Error exporting code to '{0}':\n{1}", Path.GetFileName(exportPath), ex.Message));
            return false;
        }

        if (language.HasValue)
        {
            ExportPathMemory.Remember(language.Value, exportPath);
            try
            {
                ApplicationSettingsController.SaveSettings();
            }
            catch
            {
                // remembering the path is best effort
            }
        }

        return true;
    }

    /// <summary>
    ///   Turns the choices of the image export options prompt into export options. Scale mode 0 is 100%, 1 the
    ///   current zoom, 2 a custom percentage.
    /// </summary>
    public static ImageExportOptions BuildImageExportOptions(int mode, int customPercent, bool selectionOnly, double zoom)
    {
        double scale;
        switch (mode)
        {
            case 1:
                scale = zoom > 0 ? zoom : 1.0;
                break;
            case 2:
                scale = Math.Clamp(customPercent, 1, 800) / 100.0;
                break;
            default:
                scale = 1.0;
                break;
        }

        return new ImageExportOptions { Scale = scale, SelectionOnly = selectionOnly };
    }

    /// <summary>
    ///   Asks for the image export scale and selection-only option, remembering the answer in the settings.
    ///   Returns null when cancelled. Without a window the settings-driven behaviour applies (no prompt).
    /// </summary>
    protected virtual async Task<ImageExportOptions?> PromptImageExportOptionsAsync(
        Window? owner,
        ApplicationSettings settings,
        bool hasSelection,
        double zoom)
    {
        if (owner == null) return new ImageExportOptions();

        var mode = settings.ExportImageScaleMode;
        if (mode < 0 || mode > 2) mode = settings.SaveAt100 ? 0 : 1;

        var dialog = new ImageExportOptionsDialog
        {
            Mode = mode,
            CustomScalePercent = settings.ExportImageCustomScalePercent,
            SelectionOnly = settings.ExportImageSelectionOnly && hasSelection
        };
        dialog.Configure(zoom, hasSelection);
        if (!await dialog.ShowDialog<bool>(owner)) return null;

        settings.ExportImageScaleMode = dialog.Mode;
        settings.ExportImageCustomScalePercent = dialog.CustomScalePercent;
        if (hasSelection) settings.ExportImageSelectionOnly = dialog.SelectionOnly;
        return BuildImageExportOptions(dialog.Mode, dialog.CustomScalePercent, dialog.SelectionOnly, zoom);
    }

    public async Task<bool> ExportImageAsync(TopLevel? topLevel)
    {
        if (topLevel == null) return false;

        var currentProject = Project.Current;
        if (currentProject == null || currentProject.Elements.Count == 0)
        {
            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.exportImage", "Export Image"),
                Strings.Get("storage.cannotExportAnEmptyMap", "Cannot export an empty map."));
            return false;
        }

        var suggestedName = string.IsNullOrEmpty(currentProject.Title)
            ? (string.IsNullOrEmpty(currentProject.FileName) ? "map" : Path.GetFileNameWithoutExtension(currentProject.FileName))
            : currentProject.Title;

        // E018/E022: scale and selection-only options, asked before the file picker.
        var session = _commandService?.Session;
        var exportOptions = await PromptImageExportOptionsAsync(
            GetWindow(topLevel),
            ApplicationSettingsController.AppSettings,
            session != null && session.Selection.Count > 0,
            session?.Viewport.ZoomFactor ?? 1.0);
        if (exportOptions == null) return false;

        var defaultFormat = ImageFormats.FromSetting(ApplicationSettingsController.AppSettings.DefaultImageType);
        var filters = new Dictionary<ImageFormat, FilePickerFileType>();
        foreach (var format in ImageFormatOrder(defaultFormat))
        {
            filters[format] = ImageFileType(format);
        }

        // E024: the folder of the last image export is remembered, not the file.
        var rememberedFolder = ExportPathMemory.Split(ApplicationSettingsController.AppSettings.LastExportImageFileName).Folder;
        IStorageFolder? startFolder = null;
        if (rememberedFolder.Length > 0 && Directory.Exists(rememberedFolder))
        {
            try
            {
                startFolder = await topLevel.StorageProvider.TryGetFolderFromPathAsync(rememberedFolder);
            }
            catch
            {
                // ignore an unusable remembered folder
            }
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Strings.Get("storage.exportImage", "Export Image"),
            DefaultExtension = ImageFormats.Extension(defaultFormat).TrimStart('.'),
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = startFolder,
            SuggestedFileType = filters[defaultFormat],
            ShowOverwritePrompt = true,
            FileTypeChoices = [.. ImageFormatOrder(defaultFormat).Select(f => filters[f]), FilePickerFileTypes.All]
        });

        if (file == null) return false;

        var pickedPath = file.Path.LocalPath;
        var exportPath = ResolveImageExportPath(pickedPath, defaultFormat, out var chosenFormat);
        try
        {
            if ((!string.Equals(exportPath, pickedPath, StringComparison.Ordinal) || OverwriteGuard.PickerMayNotConfirm) && File.Exists(exportPath))
            {
                var replace = await _dialogService.ShowConfirmationAsync(
                    GetWindow(topLevel),
                    Strings.Get("storage.confirmOverwrite", "Confirm Overwrite"),
                    Strings.Text("storage.alreadyExistsReplaceIt", "'{0}' already exists. Replace it?", Path.GetFileName(exportPath)));
                if (!replace) return false;
            }

            exportOptions.Format = chosenFormat;
            var plan = ImageExportPlanner.Plan(
                currentProject,
                session?.Selection,
                session?.Viewport,
                exportOptions,
                ApplicationSettingsController.AppSettings);
            using var bitmap = MapCanvasControl.RenderToBitmap(currentProject, plan);
            if (bitmap == null)
            {
                await _dialogService.ShowMessageAsync(
                    GetWindow(topLevel),
                    Strings.Get("storage.exportImage", "Export Image"),
                    Strings.Get("storage.cannotExportAnEmptyMap", "Cannot export an empty map."));
                return false;
            }

            await using (var stream = new FileStream(exportPath, FileMode.Create, FileAccess.Write))
            {
                ImageEncoder.Encode(bitmap, chosenFormat, stream);
            }

            ApplicationSettingsController.AppSettings.LastExportImageFileName = exportPath;
            try
            {
                ApplicationSettingsController.SaveSettings();
            }
            catch
            {
                // remembering the folder is best effort
            }

            if (plan.Message != null)
            {
                await _dialogService.ShowMessageAsync(GetWindow(topLevel), Strings.Get("storage.exportImage", "Export Image"), plan.Message);
            }
            return true;
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.exportError", "Export Error"),
                Strings.Text("storage.errorExportingImageTo", "Error exporting image to '{0}':\n{1}", Path.GetFileName(exportPath), ex.Message));
            return false;
        }
    }

    /// <summary>File &gt; Export &gt; PDF (ticket 123): single-page vector PDF of the whole map.</summary>
    public async Task<bool> ExportPdfAsync(TopLevel? topLevel)
    {
        if (topLevel == null) return false;

        var currentProject = Project.Current;
        if (currentProject == null || currentProject.Elements.Count == 0)
        {
            await _dialogService.ShowMessageAsync(GetWindow(topLevel), Strings.Get("storage.exportPdf", "Export PDF"), Strings.Get("storage.cannotExportAnEmptyMap", "Cannot export an empty map."));
            return false;
        }

        var settings = ApplicationSettingsController.AppSettings;
        var remembered = ExportPathMemory.Split(settings.LastExportPdfFileName);
        var suggestedName = remembered.FileName.Length > 0
            ? remembered.FileName
            : string.IsNullOrEmpty(currentProject.Title)
                ? (string.IsNullOrEmpty(currentProject.FileName) ? "map" : Path.GetFileNameWithoutExtension(currentProject.FileName))
                : currentProject.Title;

        IStorageFolder? startFolder = null;
        if (remembered.Folder.Length > 0 && Directory.Exists(remembered.Folder))
        {
            try
            {
                startFolder = await topLevel.StorageProvider.TryGetFolderFromPathAsync(remembered.Folder);
            }
            catch
            {
                // ignore an unusable remembered folder
            }
        }

        var pdfType = new FilePickerFileType(Strings.Get("storage.pdfFilesPdf", "PDF Files (*.pdf)")) { Patterns = ["*.pdf"] };
        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Strings.Get("storage.exportPdf", "Export PDF"),
            DefaultExtension = "pdf",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = startFolder,
            SuggestedFileType = pdfType,
            ShowOverwritePrompt = true,
            FileTypeChoices = [pdfType]
        });
        if (file == null) return false;

        var pickedPath = file.Path.LocalPath;
        var exportPath = string.Equals(Path.GetExtension(pickedPath), ".pdf", StringComparison.OrdinalIgnoreCase)
            ? pickedPath
            : pickedPath + ".pdf";
        try
        {
            if ((!string.Equals(exportPath, pickedPath, StringComparison.Ordinal) || OverwriteGuard.PickerMayNotConfirm) && File.Exists(exportPath))
            {
                var replace = await _dialogService.ShowConfirmationAsync(
                    GetWindow(topLevel),
                    Strings.Get("storage.confirmOverwrite", "Confirm Overwrite"),
                    Strings.Text("storage.alreadyExistsReplaceIt", "'{0}' already exists. Replace it?", Path.GetFileName(exportPath)));
                if (!replace) return false;
            }

            await new SkiaMapPdfWriter().WriteAsync(currentProject, exportPath, PdfMetadata.FromProject(currentProject));

            settings.LastExportPdfFileName = exportPath;
            try
            {
                ApplicationSettingsController.SaveSettings();
            }
            catch
            {
                // remembering the folder is best effort
            }

            return true;
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync(
                GetWindow(topLevel),
                Strings.Get("storage.exportError", "Export Error"),
                Strings.Text("storage.errorExportingPdfTo", "Error exporting PDF to '{0}':\n{1}", Path.GetFileName(exportPath), ex.Message));
            return false;
        }
    }

    /// <summary>
    ///   The path an image is written to and the format it is encoded in. The extension decides the format, so the
    ///   bytes always match the name; a missing or unknown extension gets the default format's extension appended.
    /// </summary>
    public static string ResolveImageExportPath(string pickedPath, ImageFormat defaultFormat, out ImageFormat format)
    {
        if (ImageFormats.TryFromExtension(Path.GetExtension(pickedPath), out format)) return pickedPath;

        format = defaultFormat;
        return pickedPath + ImageFormats.Extension(defaultFormat);
    }

    private static IEnumerable<ImageFormat> ImageFormatOrder(ImageFormat first)
    {
        yield return first;
        foreach (var format in new[] { ImageFormat.Png, ImageFormat.Jpeg, ImageFormat.Bmp })
        {
            if (format != first) yield return format;
        }
    }

    private static FilePickerFileType ImageFileType(ImageFormat format)
    {
        return format switch
        {
            ImageFormat.Jpeg => new FilePickerFileType(Strings.Get("storage.jpegImageJpgJpeg", "JPEG Image (*.jpg; *.jpeg)")) { Patterns = ["*.jpg", "*.jpeg"] },
            ImageFormat.Bmp => new FilePickerFileType(Strings.Get("storage.bmpImageBmp", "BMP Image (*.bmp)")) { Patterns = ["*.bmp"] },
            _ => new FilePickerFileType(Strings.Get("storage.pngImagePng", "PNG Image (*.png)")) { Patterns = ["*.png"] }
        };
    }

    public async Task<string?> OpenThemeFileAsync(TopLevel? topLevel)
    {
        if (topLevel == null) return null;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.Get("storage.importTrizbortTheme", "Import Trizbort Theme"),
            AllowMultiple = false,
            FileTypeFilter = [ThemeFileType, FilePickerFileTypes.All]
        });

        return files.Count > 0 ? files[0].Path.LocalPath : null;
    }

    public async Task<string?> SaveThemeFileAsync(TopLevel? topLevel, string suggestedName)
    {
        if (topLevel == null) return null;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Strings.Get("storage.exportTrizbortTheme", "Export Trizbort Theme"),
            DefaultExtension = "trizbort-theme",
            SuggestedFileName = suggestedName,
            ShowOverwritePrompt = true,
            FileTypeChoices = [ThemeFileType, FilePickerFileTypes.All]
        });

        if (file == null) return null;
        var themePath = file.Path.LocalPath;
        return await OverwriteGuard.ConfirmAsync(_dialogService, GetWindow(topLevel), themePath) ? themePath : null;
    }

    public async Task<string?> OpenTranscriptFileAsync(TopLevel? topLevel, string? initialPath = null)
    {
        if (topLevel == null) return null;

        IStorageFolder? suggestedFolder = null;
        if (!string.IsNullOrEmpty(initialPath))
        {
            try
            {
                var dir = Path.GetDirectoryName(initialPath);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    suggestedFolder = await topLevel.StorageProvider.TryGetFolderFromPathAsync(dir);
                }
            }
            catch
            {
                // ignore invalid path
            }
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.Get("storage.openTranscript", "Open Transcript"),
            AllowMultiple = false,
            SuggestedStartLocation = suggestedFolder,
            FileTypeFilter = [TranscriptFileType, FilePickerFileTypes.All]
        });

        return files.Count > 0 ? files[0].Path.LocalPath : null;
    }
}
