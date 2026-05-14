using CommunityToolkit.Mvvm.ComponentModel;
using NodeEditor.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
namespace FirmwareKit.DT.Gui.Models;

public partial class DeviceTreeDrawingNode : ObservableObject, IDrawingNode
{
    private readonly DeviceTreeNode _treeNode;

    public DeviceTreeNode TreeNode => _treeNode;

    [ObservableProperty]
    private INode? _parent;

    public IList<IPin> Pins { get; } = new ObservableCollection<IPin>();

    IList<IPin> INode.Pins
    {
        get => Pins;
        set { }
    }

    public DeviceTreeDrawingNode(DeviceTreeNode treeNode)
    {
        _treeNode = treeNode;
        _name = treeNode.FullName;
        SyncPins();
    }

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    [ObservableProperty]
    private double _width = 220;

    [ObservableProperty]
    private double _height = 100;

    [ObservableProperty]
    private double _rotation;

    [ObservableProperty]
    private object? _content;

    [ObservableProperty]
    private bool _canSelectInternal = true;

    [ObservableProperty]
    private bool _canMoveInternal = true;

    [ObservableProperty]
    private bool _canRemoveInternal = true;

    [ObservableProperty]
    private bool _canResizeInternal = true;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isVisible = true;

    [ObservableProperty]
    private bool _isLocked;

    [ObservableProperty]
    private int _depth;

    [ObservableProperty]
    private bool _isExpanded = true;

    bool INode.CanSelect() => CanSelectInternal;
    bool INode.CanRemove() => CanRemoveInternal;
    bool INode.CanMove() => CanMoveInternal;
    bool INode.CanResize() => CanResizeInternal;

    void INode.Move(double dx, double dy)
    {
        X += dx;
        Y += dy;
    }

    void INode.Resize(double dx, double dy, NodeResizeDirection direction)
    {
        Width = Math.Max(40, Width + dx);
        Height = Math.Max(20, Height + dy);
    }

    public void SyncPins()
    {
        Pins.Clear();

        foreach (var prop in _treeNode.Properties)
        {
            Pins.Add(new DeviceTreePin(this, prop.Name,
                prop.IsEmpty ? "bool" : GetValueTypeHint(prop),
                PinAlignment.Left, PinDirection.Input));
        }

        if (_treeNode.Parent is not null)
        {
            Pins.Add(new DeviceTreePin(this, "parent",
                _treeNode.Parent.FullName, PinAlignment.Left, PinDirection.Input));
        }

        foreach (var child in _treeNode.Children)
        {
            Pins.Add(new DeviceTreePin(this, child.FullName,
                "node", PinAlignment.Right, PinDirection.Output));
        }
    }

    private static string GetValueTypeHint(DeviceTreeProperty prop)
    {
        if (prop.Value.Length == 0) return "bool";
        if (prop.Value.Length % 4 == 0) return $"u32[{prop.Value.Length / 4}]";
        return $"bytes[{prop.Value.Length}]";
    }

    public event EventHandler<NodeCreatedEventArgs>? Created;
    public event EventHandler<NodeRemovedEventArgs>? Removed;
    public event EventHandler<NodeMovedEventArgs>? Moved;
    public event EventHandler<NodeSelectedEventArgs>? Selected;
    public event EventHandler<NodeDeselectedEventArgs>? Deselected;
    public event EventHandler<NodeResizedEventArgs>? Resized;
    public event SelectionChangedEventHandler? SelectionChanged;
    public event EventHandler<ConnectionRejectedEventArgs>? ConnectionRejected;

    void INode.OnCreated() { }
    void INode.OnRemoved() { }
    void INode.OnMoved() { }
    void INode.OnSelected() { }
    void INode.OnDeselected() { }
    void INode.OnResized() { }

    public IList<INode>? Nodes { get; set; }
    public IList<IConnector>? Connectors { get; set; }
    public IList<InkStroke>? InkStrokes { get; set; }
    public IDrawingNodeSettings? Settings { get; set; }

    public void NotifySelectionChanged() => SelectionChanged?.Invoke(this, EventArgs.Empty);
    public void NotifyConnectionRejected(IPin start, IPin end) =>
        ConnectionRejected?.Invoke(this, new ConnectionRejectedEventArgs(start, end));
    public void NotifyDeselectedNodes() { }
    public void NotifyDeselectedConnectors() { }

    public ISet<INode>? GetSelectedNodes() => null;
    public void SetSelectedNodes(ISet<INode>? nodes) { }
    public ISet<IConnector>? GetSelectedConnectors() => null;
    public void SetSelectedConnectors(ISet<IConnector>? connectors) { }
    public INodeSerializer? GetSerializer() => null;
    public void SetSerializer(INodeSerializer? serializer) { }
    public T? Clone<T>(T source) => default;
    public bool IsPinConnected(IPin pin) => false;
    public bool IsConnectorMoving() => false;
    public void CancelConnector() { }
    public bool CanSelectNodes() => true;
    public bool CanSelectConnectors() => true;
    public bool CanConnectPin(IPin pin) => true;
    public void DrawingLeftPressed(double x, double y) { }
    public void DrawingRightPressed(double x, double y) { }
    public void ConnectorLeftPressed(IPin pin, bool showWhenMoving) { }
    public void ConnectorMove(double x, double y) { }

    public System.Windows.Input.ICommand? CutNodesCommand => null;
    public System.Windows.Input.ICommand? CopyNodesCommand => null;
    public System.Windows.Input.ICommand? PasteNodesCommand => null;
    public System.Windows.Input.ICommand? DuplicateNodesCommand => null;
    public System.Windows.Input.ICommand? DrawInkCommand => null;
    public System.Windows.Input.ICommand? ConvertInkCommand => null;
    public System.Windows.Input.ICommand? AddPenCommand => null;
    public System.Windows.Input.ICommand? ClearInkCommand => null;
    public System.Windows.Input.ICommand? UndoCommand => null;
    public System.Windows.Input.ICommand? RedoCommand => null;
    public System.Windows.Input.ICommand? SelectAllNodesCommand => null;
    public System.Windows.Input.ICommand? DeselectAllNodesCommand => null;
    public System.Windows.Input.ICommand? DeleteNodesCommand => null;
    public System.Windows.Input.ICommand? AlignNodesCommand => null;
    public System.Windows.Input.ICommand? DistributeNodesCommand => null;
    public System.Windows.Input.ICommand? OrderNodesCommand => null;
    public System.Windows.Input.ICommand? LockSelectionCommand => null;
    public System.Windows.Input.ICommand? UnlockSelectionCommand => null;
    public System.Windows.Input.ICommand? HideSelectionCommand => null;
    public System.Windows.Input.ICommand? ShowSelectionCommand => null;
    public System.Windows.Input.ICommand? ShowAllCommand => null;

    public void CutNodes() { }
    public void CopyNodes() { }
    public void PasteNodes() { }
    public void DuplicateNodes() { }
    public void DeleteNodes() { }
    public void SelectAllNodes() { }
    public void DeselectAllNodes() { }
    public void AlignSelectedNodes(NodeAlignment alignment) { }
    public void DistributeSelectedNodes(NodeDistribution distribution) { }
    public void OrderSelectedNodes(NodeOrder order) { }
    public void LockSelection() { }
    public void UnlockSelection() { }
    public void HideSelection() { }
    public void ShowSelection() { }
    public void ShowAll() { }
}
