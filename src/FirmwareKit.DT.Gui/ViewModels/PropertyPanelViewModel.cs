using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FirmwareKit.DT.Gui.Models;
using FirmwareKit.DT.Gui.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
namespace FirmwareKit.DT.Gui.ViewModels;

public partial class PropertyPanelViewModel : ObservableObject
{
    [ObservableProperty]
    private DeviceTreeDrawingNode? _selectedNode;

    [ObservableProperty]
    private ObservableCollection<PropertyItemViewModel> _properties = new();

    [ObservableProperty]
    private ObservableCollection<PropertyItemViewModel> _filteredProperties = new();

    [ObservableProperty]
    private bool _isPanelVisible;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _renameText = string.Empty;

    [ObservableProperty]
    private bool _isRenaming;

    public UndoRedoService UndoRedo { get; }

    public event Action? PropertiesChanged;

    public PropertyPanelViewModel(UndoRedoService undoRedo)
    {
        UndoRedo = undoRedo;
    }

    public void SetSelectedNode(DeviceTreeDrawingNode? node)
    {
        SelectedNode = node;
        IsPanelVisible = node is not null;
        RenameText = node?.Name ?? string.Empty;
        RefreshProperties();
    }

    private void RefreshProperties()
    {
        Properties.Clear();
        FilteredProperties.Clear();
        if (SelectedNode is null) return;

        var treeNode = SelectedNode.TreeNode;

        Properties.Add(new PropertyItemViewModel("Name", "string", treeNode.Name, "Identity", this));
        Properties.Add(new PropertyItemViewModel("Full Name", "string", treeNode.FullName, "Identity", this));
        Properties.Add(new PropertyItemViewModel("Path", "string", treeNode.Path, "Identity", this));

        if (treeNode.UnitAddress is not null)
            Properties.Add(new PropertyItemViewModel("Unit Address", "string", treeNode.UnitAddress, "Identity", this));

        if (treeNode.Phandle.HasValue)
            Properties.Add(new PropertyItemViewModel("Phandle", "u32", $"0x{treeNode.Phandle.Value:X8}", "Identity", this));

        Properties.Add(new PropertyItemViewModel("Children", "int", treeNode.Children.Count.ToString(), "Structure", this));
        Properties.Add(new PropertyItemViewModel("Properties", "int", treeNode.Properties.Count.ToString(), "Structure", this));

        foreach (var prop in treeNode.Properties)
        {
            var typeDisplay = InferPropertyTypeDisplay(prop);

            Properties.Add(new PropertyItemViewModel(prop.Name, typeDisplay,
                prop.FormatValue(), "Properties", this));
        }

        ApplySearchFilter();
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        FilteredProperties.Clear();
        var items = string.IsNullOrWhiteSpace(SearchText)
            ? Properties
            : Properties.Where(p =>
                p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                p.Value.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

        foreach (var item in items)
            FilteredProperties.Add(item);
    }

    [RelayCommand]
    private void ApplyPropertyChanges()
    {
        if (SelectedNode is null) return;

        foreach (var item in Properties)
        {
            var treeNode = SelectedNode.TreeNode;
            var existing = treeNode.Property(item.Name);
            if (existing is not null)
            {
                var oldValue = existing.FormatValue();
                if (oldValue != item.Value)
                {
                    var propName = item.Name;
                    var nodeName = treeNode.FullName;
                    UndoRedo.Execute(new PropertyChangeAction(
                        v => { var p = treeNode.Property(propName); if (p is not null) p.SetString(v); },
                        oldValue, item.Value, propName, nodeName));
                }
            }
        }

        SelectedNode.SyncPins();
        PropertiesChanged?.Invoke();
    }

    [RelayCommand]
    private void StartRename()
    {
        IsRenaming = true;
    }

    [RelayCommand]
    private void ConfirmRename()
    {
        if (SelectedNode is null || string.IsNullOrWhiteSpace(RenameText)) return;
        var oldName = SelectedNode.TreeNode.Name;
        if (oldName != RenameText)
        {
            UndoRedo.Execute(new NodeRenameAction(
                name => { SelectedNode.Name = name; },
                oldName, RenameText));
            PropertiesChanged?.Invoke();
        }
        IsRenaming = false;
    }

    [RelayCommand]
    private void CancelRename()
    {
        IsRenaming = false;
        RenameText = SelectedNode?.Name ?? string.Empty;
    }

    public void Refresh()
    {
        RefreshProperties();
    }

    private static string InferPropertyTypeDisplay(DeviceTreeProperty prop)
    {
        var value = prop.Value;
        if (value.Length == 0)
            return "empty";

        if (IsPrintableString(value))
        {
            var hasNull = value.ToArray().SkipWhile(b => b != 0).Any(b => b != 0);
            return hasNull ? "string[]" : "string";
        }

        if (value.Length % 4 == 0 && value.Length <= 32)
            return value.Length == 4 ? "u32" : "u32[]";

        return "bytes";
    }

    private static bool IsPrintableString(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0 || data[data.Length - 1] != 0)
            return false;

        for (int i = 0; i < data.Length - 1; i++)
        {
            if (data[i] < 0x20 || data[i] > 0x7E)
                return false;
        }

        return true;
    }
}

public partial class PropertyItemViewModel : ObservableObject
{
    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private string _type;

    [ObservableProperty]
    private string _value;

    [ObservableProperty]
    private string _category;

    public PropertyPanelViewModel Owner { get; }

    public PropertyItemViewModel(string name, string type, string value, string category, PropertyPanelViewModel owner)
    {
        _name = name;
        _type = type;
        _value = value;
        _category = category;
        Owner = owner;
    }
}
