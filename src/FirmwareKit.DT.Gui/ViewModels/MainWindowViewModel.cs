using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FirmwareKit.DT.Gui.Models;
using FirmwareKit.DT.Gui.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;

namespace FirmwareKit.DT.Gui.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly DeviceTreeLoaderService _loaderService;
    private readonly DeviceTreeValidatorService _validatorService;
    private FileSystemWatcher? _fileWatcher;
    private DispatcherTimer? _reloadDebounceTimer;

    [ObservableProperty]
    private EditorViewModel _editor;

    [ObservableProperty]
    private PropertyPanelViewModel _propertyPanel;

    [ObservableProperty]
    private string _currentFilePath = string.Empty;

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private ObservableCollection<ValidationEntry> _errors = new();

    [ObservableProperty]
    private ObservableCollection<ValidationEntry> _warnings = new();

    public MainWindowViewModel()
    {
        _editor = new EditorViewModel();
        _propertyPanel = new PropertyPanelViewModel(_editor.UndoRedo);
        _loaderService = new DeviceTreeLoaderService();
        _validatorService = new DeviceTreeValidatorService();

        _reloadDebounceTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _reloadDebounceTimer.Tick += OnReloadDebounceTick;

        _editor.GraphChanged += OnGraphChanged;
        _editor.NodeSelected += OnNodeSelected;
        _editor.UndoRedo.StateChanged += () =>
        {
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanRedo));
        };
        _propertyPanel.PropertiesChanged += ValidateSource;
    }

    public bool CanUndo => Editor.UndoRedo.CanUndo;
    public bool CanRedo => Editor.UndoRedo.CanRedo;

    private void OnGraphChanged()
    {
        ValidateSource();
    }

    public void ValidateSource()
    {
        Errors.Clear();
        Warnings.Clear();

        if (Editor.DeviceTree != null)
        {
            var results = _validatorService.Validate(Editor.DeviceTree);
            foreach (var err in results.Errors) Errors.Add(err);
            foreach (var warn in results.Warnings) Warnings.Add(warn);
        }

        StatusText = Errors.Count > 0
            ? $"鉁?{Errors.Count} error(s), {Warnings.Count} warning(s)"
            : Warnings.Count > 0
                ? $"鈿?{Warnings.Count} warning(s)"
                : "鉁?No issues found";
    }

    [RelayCommand]
    private async Task OpenFile()
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(
                Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                    ? desktop.MainWindow
                    : null);

            if (topLevel == null) return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open Device Tree File",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Device Tree Files")
                    {
                        Patterns = new[] { "*.dts", "*.dtsi", "*.dtb", "*.dtbo" },
                        MimeTypes = new[] { "application/octet-stream" }
                    },
                    new FilePickerFileType("All Files") { Patterns = new[] { "*.*" } }
                }
            });

            if (files.Count == 0) return;

            var file = files[0];
            var filePath = file.TryGetLocalPath() ?? file.Name;

            StatusText = $"Loading {filePath}...";
            await _loaderService.LoadFromFileAsync(filePath, Editor);
            CurrentFilePath = filePath;
            StatusText = $"Loaded: {filePath}";

            ValidateSource();
            PropertyPanel.Refresh();
            SetupFileWatcher(filePath);
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
            Errors.Add(new ValidationEntry(ValidationEntryType.Error, "", ex.Message));
        }
    }

    [RelayCommand]
    private async Task SaveFile()
    {
        if (string.IsNullOrEmpty(CurrentFilePath))
        {
            await SaveFileAs();
            return;
        }

        try
        {
            DisposeFileWatcher();
            await _loaderService.SaveToFileAsync(CurrentFilePath, Editor);
            StatusText = $"Saved: {CurrentFilePath}";
            SetupFileWatcher(CurrentFilePath);
        }
        catch (Exception ex)
        {
            StatusText = $"Save error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SaveFileAs()
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(
                Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                    ? desktop.MainWindow
                    : null);

            if (topLevel == null) return;

            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save Device Tree File",
                DefaultExtension = ".dts",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("DTS Source") { Patterns = new[] { "*.dts" } },
                    new FilePickerFileType("DTB Binary") { Patterns = new[] { "*.dtb" } }
                }
            });

            if (file == null) return;

            var filePath = file.TryGetLocalPath() ?? file.Name;
            DisposeFileWatcher();
            await _loaderService.SaveToFileAsync(filePath, Editor);
            CurrentFilePath = filePath;
            StatusText = $"Saved: {filePath}";
            SetupFileWatcher(filePath);
        }
        catch (Exception ex)
        {
            StatusText = $"Save error: {ex.Message}";
        }
    }

    private void SetupFileWatcher(string filePath)
    {
        DisposeFileWatcher();
        try
        {
            var directory = Path.GetDirectoryName(filePath);
            var fileName = Path.GetFileName(filePath);
            if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(fileName)) return;

            _fileWatcher = new FileSystemWatcher(directory, fileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _fileWatcher.Changed += OnFileChanged;
        }
        catch
        {
        }
    }

    private void OnFileChanged(object? sender, FileSystemEventArgs e)
    {
        _reloadDebounceTimer?.Stop();
        _reloadDebounceTimer?.Start();
    }

    private async void OnReloadDebounceTick(object? sender, EventArgs e)
    {
        _reloadDebounceTimer?.Stop();
        try
        {
            if (string.IsNullOrEmpty(CurrentFilePath)) return;

            StatusText = $"Auto-reloading {CurrentFilePath}...";
            await _loaderService.LoadFromFileAsync(CurrentFilePath, Editor);
            ValidateSource();
            PropertyPanel.Refresh();
            StatusText = $"Auto-reloaded: {CurrentFilePath}";
        }
        catch
        {
        }
    }

    private void DisposeFileWatcher()
    {
        if (_fileWatcher != null)
        {
            _fileWatcher.EnableRaisingEvents = false;
            _fileWatcher.Changed -= OnFileChanged;
            _fileWatcher.Dispose();
            _fileWatcher = null;
        }
    }

    [RelayCommand] private void Undo() => Editor.UndoRedo.Undo();
    [RelayCommand] private void Redo() => Editor.UndoRedo.Redo();

    public void OnNodeSelected(DeviceTreeDrawingNode? node)
    {
        PropertyPanel.SetSelectedNode(node);
        StatusText = node != null
            ? $"Selected: {node.TreeNode.FullName} ({node.TreeNode.Properties.Count} properties)"
            : "Ready";
    }
}
