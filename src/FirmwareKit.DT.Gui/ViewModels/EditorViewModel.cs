using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FirmwareKit.DT.Gui.Models;
using FirmwareKit.DT.Gui.Services;
using NodeEditor.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
namespace FirmwareKit.DT.Gui.ViewModels;

public partial class EditorViewModel : ObservableObject
{
    private DeviceTree? _deviceTree;
    private readonly Dictionary<DeviceTreeNode, DeviceTreeDrawingNode> _nodeMap = new();

    [ObservableProperty]
    private DeviceTreeDrawingNode _drawingCanvas = new(new DeviceTreeNode("canvas"));

    [ObservableProperty]
    private DeviceTreeDrawingNode? _selectedNode;

    [ObservableProperty]
    private DeviceTreeConnector? _selectedConnector;

    [ObservableProperty]
    private ObservableCollection<DeviceTreeDrawingNode> _selectedNodes = new();

    [ObservableProperty]
    private bool _isDrawingConnector;

    [ObservableProperty]
    private DeviceTreePin? _connectorStartPin;

    [ObservableProperty]
    private double _connectorEndX;

    [ObservableProperty]
    private double _connectorEndY;

    [ObservableProperty]
    private double _panX;

    [ObservableProperty]
    private double _panY;

    [ObservableProperty]
    private string _searchFilter = string.Empty;

    public DeviceTree? DeviceTree => _deviceTree;
    public UndoRedoService UndoRedo { get; } = new();

    public Action<DeviceTreeDrawingNode?>? NodeSelected;
    public event Action? GraphChanged;

    public void LoadDeviceTree(DeviceTree deviceTree)
    {
        Debug.WriteLine($"[EditorViewModel] LoadDeviceTree: root={deviceTree.Root.Name}, nodes={deviceTree.AllNodes.Count()}");
        _deviceTree = deviceTree;
        _nodeMap.Clear();
        UndoRedo.Clear();

        DrawingCanvas = new DeviceTreeDrawingNode(new DeviceTreeNode("canvas"))
        {
            Nodes = new ObservableCollection<INode>(),
            Connectors = new ObservableCollection<IConnector>()
        };

        LayoutTree(deviceTree);
        BuildConnectors();
        Debug.WriteLine($"[EditorViewModel] LoadDeviceTree: layout complete, nodes={DrawingCanvas.Nodes?.Count ?? 0}, connectors={DrawingCanvas.Connectors?.Count ?? 0}");
        OnGraphChanged();
    }

    private void LayoutTree(DeviceTree deviceTree)
    {
        var columnNodes = new Dictionary<int, List<DeviceTreeDrawingNode>>();
        var visited = new HashSet<DeviceTreeNode>();
        var queue = new Queue<(DeviceTreeNode node, int depth)>();
        queue.Enqueue((deviceTree.Root, 0));

        while (queue.Count > 0)
        {
            var (treeNode, depth) = queue.Dequeue();
            if (!visited.Add(treeNode)) continue;

            var drawingNode = new DeviceTreeDrawingNode(treeNode)
            {
                X = 40 + depth * 280,
                Width = 240,
                Depth = depth
            };

            if (!columnNodes.TryGetValue(depth, out var list))
            {
                list = new List<DeviceTreeDrawingNode>();
                columnNodes[depth] = list;
            }
            list.Add(drawingNode);

            _nodeMap[treeNode] = drawingNode;
            DrawingCanvas.Nodes!.Add(drawingNode);

            foreach (var child in treeNode.Children)
                queue.Enqueue((child, depth + 1));
        }

        foreach (var kvp in columnNodes)
        {
            var y = 20.0;
            foreach (var node in kvp.Value)
            {
                node.Y = y;
                y += 80 + node.Height;
            }
        }
    }

    private void BuildConnectors()
    {
        DrawingCanvas.Connectors?.Clear();
        foreach (var kvp in _nodeMap)
        {
            var treeNode = kvp.Key;
            var drawingNode = kvp.Value;

            foreach (var child in treeNode.Children)
            {
                if (_nodeMap.TryGetValue(child, out var childNode))
                {
                    var parentPin = drawingNode.Pins
                        .OfType<DeviceTreePin>()
                        .FirstOrDefault(p => p.Name == child.FullName);
                    var childPin = childNode.Pins
                        .OfType<DeviceTreePin>()
                        .FirstOrDefault(p => p.Name == "parent");

                    if (parentPin is not null && childPin is not null)
                    {
                        DrawingCanvas.Connectors!.Add(new DeviceTreeConnector(parentPin, childPin));
                    }
                }
            }
        }
    }

    [RelayCommand]
    private void AddNode()
    {
        if (_deviceTree is null) return;

        var parentTreeNode = SelectedNode?.TreeNode ?? _deviceTree.Root;
        var newNode = new DeviceTreeNode("new-node");
        parentTreeNode.AddChild(newNode);

        var drawingNode = new DeviceTreeDrawingNode(newNode)
        {
            X = 40 + (SelectedNode?.Depth ?? 0) * 280,
            Y = (_nodeMap.Values.Max(n => (double?)n.Y) ?? 20) + 120,
            Width = 240,
            Depth = (SelectedNode?.Depth ?? 0) + 1
        };

        _nodeMap[newNode] = drawingNode;
        DrawingCanvas.Nodes?.Add(drawingNode);
        BuildConnectors();
        OnGraphChanged();
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        var toRemove = SelectedNodes.ToList();
        if (toRemove.Count == 0 && SelectedNode is not null)
            toRemove.Add(SelectedNode);

        foreach (var node in toRemove)
        {
            _nodeMap.Remove(node.TreeNode);
            DrawingCanvas.Nodes?.Remove(node);
        }

        var relatedConnectors = DrawingCanvas.Connectors?
            .Where(c => toRemove.Any(n => n.Pins.Contains(c.Start!) || n.Pins.Contains(c.End!)))
            .ToList();
        if (relatedConnectors is not null)
        {
            foreach (var c in relatedConnectors)
                DrawingCanvas.Connectors?.Remove(c);
        }

        SelectedNodes.Clear();
        SelectedNode = null;
        OnGraphChanged();
    }

    [RelayCommand]
    private void RenameNode(string newName)
    {
        if (SelectedNode is null || string.IsNullOrWhiteSpace(newName)) return;
        var oldName = SelectedNode.Name;
        UndoRedo.Execute(new NodeRenameAction(
            name => { SelectedNode.Name = name; },
            oldName, newName));
        OnGraphChanged();
    }

    [RelayCommand]
    private void SelectAll()
    {
        SelectedNodes = new ObservableCollection<DeviceTreeDrawingNode>(
            DrawingCanvas.Nodes?.OfType<DeviceTreeDrawingNode>() ?? Enumerable.Empty<DeviceTreeDrawingNode>());
    }

    [RelayCommand]
    private void Undo() => UndoRedo.Undo();

    [RelayCommand]
    private void Redo() => UndoRedo.Redo();

    public void MoveNode(DeviceTreeDrawingNode node, double newX, double newY)
    {
        var oldX = node.X;
        var oldY = node.Y;
        UndoRedo.Execute(new NodeMoveAction(
            (x, y) => { node.X = x; node.Y = y; },
            oldX, oldY, newX, newY, node.Name));
    }

    public IEnumerable<DeviceTreeDrawingNode> GetFilteredNodes()
    {
        var nodes = DrawingCanvas.Nodes?.OfType<DeviceTreeDrawingNode>() ?? Enumerable.Empty<DeviceTreeDrawingNode>();
        if (string.IsNullOrWhiteSpace(SearchFilter)) return nodes;
        return nodes.Where(n => n.Name.Contains(SearchFilter, StringComparison.OrdinalIgnoreCase)
            || n.TreeNode.Properties.Any(p => p.Name.Contains(SearchFilter, StringComparison.OrdinalIgnoreCase)));
    }

    private void OnGraphChanged()
    {
        GraphChanged?.Invoke();
    }
}
