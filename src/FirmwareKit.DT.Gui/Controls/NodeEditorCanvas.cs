using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using FirmwareKit.DT.Gui.Models;
using FirmwareKit.DT.Gui.ViewModels;
using NodeEditor.Model;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace FirmwareKit.DT.Gui.Controls;

public class NodeEditorCanvas : Control
{
    public static readonly StyledProperty<EditorViewModel?> EditorProperty =
        AvaloniaProperty.Register<NodeEditorCanvas, EditorViewModel?>(nameof(Editor));

    public EditorViewModel? Editor
    {
        get => GetValue(EditorProperty);
        set => SetValue(EditorProperty, value);
    }

    private double _panX;
    private double _panY;
    private bool _isPanning;
    private bool _isDraggingNode;
    private bool _isDrawingConnector;
    private Point _lastMousePosition;
    private Point _dragStart;
    private double _dragNodeStartX;
    private double _dragNodeStartY;
    private DeviceTreeDrawingNode? _draggedNode;
    private DeviceTreePin? _connectorStartPin;
    private Point _connectorEndPoint;
    private DeviceTreeDrawingNode? _hoveredNode;
    private DeviceTreePin? _hoveredPin;
    private bool _isSelecting;
    private Point _selectionStart;
    private Point _selectionEnd;
    private EditorViewModel? _subscribedEditor;

    private static readonly Color BackgroundColor = Color.FromRgb(0x1E, 0x1E, 0x2E);
    private static readonly Color GridColor = Color.FromRgb(0x31, 0x32, 0x44);
    private static readonly Color GridColorMajor = Color.FromRgb(0x3A, 0x3B, 0x50);
    private static readonly Color NodeBgColor = Color.FromRgb(0x31, 0x32, 0x44);
    private static readonly Color NodeBorderColor = Color.FromRgb(0x45, 0x47, 0x5A);
    private static readonly Color NodeHeaderColor = Color.FromRgb(0x89, 0xB4, 0xFA);
    private static readonly Color NodeTextColor = Color.FromRgb(0xCD, 0xD6, 0xF4);
    private static readonly Color PinInputColor = Color.FromRgb(0x89, 0xB4, 0xFA);
    private static readonly Color PinOutputColor = Color.FromRgb(0xA6, 0xE3, 0xA1);
    private static readonly Color PinOtherColor = Color.FromRgb(0xF9, 0xE2, 0xAF);
    private static readonly Color ConnectorColor = Color.FromRgb(0x58, 0x5B, 0x70);
    private static readonly Color ConnectorSelectedColor = Color.FromRgb(0x89, 0xB4, 0xFA);
    private static readonly Color SelectionRectColor = Color.FromRgb(0x89, 0xB4, 0xFA);
    private static readonly Color SelectionRectFill = Color.FromArgb(30, 0x89, 0xB4, 0xFA);
    private static readonly Color DepthIndicatorColor = Color.FromArgb(60, 0x89, 0xB4, 0xFA);

    private static readonly Typeface InterTypeface = new("Inter");
    private static readonly Typeface InterBoldTypeface = new("Inter", FontStyle.Normal, FontWeight.Bold);
    private const double NodeMinWidth = 200;
    private const double PinRadius = 5;
    private const double HeaderHeight = 28;
    private const double PinSpacing = 20;
    private const double GridSize = 20;

    static NodeEditorCanvas()
    {
        AffectsRender<NodeEditorCanvas>(EditorProperty);
        FocusableProperty.OverrideDefaultValue<NodeEditorCanvas>(true);
        ClipToBoundsProperty.OverrideDefaultValue<NodeEditorCanvas>(true);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == EditorProperty)
        {
            if (_subscribedEditor is not null)
            {
                _subscribedEditor.PropertyChanged -= OnEditorPropertyChanged;
            }

            _subscribedEditor = change.NewValue as EditorViewModel;

            if (_subscribedEditor is not null)
            {
                _subscribedEditor.PropertyChanged += OnEditorPropertyChanged;
                _panX = _subscribedEditor.PanX;
                _panY = _subscribedEditor.PanY;
            }

            InvalidateVisual();
        }
    }

    private void OnEditorPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (Editor is null) return;

        switch (e.PropertyName)
        {
            case nameof(EditorViewModel.PanX):
                if (Math.Abs(_panX - Editor.PanX) > 0.001)
                {
                    _panX = Editor.PanX;
                    InvalidateVisual();
                }
                break;
            case nameof(EditorViewModel.PanY):
                if (Math.Abs(_panY - Editor.PanY) > 0.001)
                {
                    _panY = Editor.PanY;
                    InvalidateVisual();
                }
                break;
            case nameof(EditorViewModel.DrawingCanvas):
            case nameof(EditorViewModel.SelectedNode):
                InvalidateVisual();
                break;
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        var canvasPoint = ToCanvas(point);

        _lastMousePosition = point;
        _dragStart = canvasPoint;

        if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed
            || e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed)
        {
            _isPanning = true;
            Cursor = new Cursor(StandardCursorType.SizeAll);
            return;
        }

        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var hitPin = HitTestPin(canvasPoint);
            if (hitPin is not null)
            {
                _isDrawingConnector = true;
                _connectorStartPin = hitPin;
                _connectorEndPoint = canvasPoint;
                if (Editor is not null)
                {
                    Editor.IsDrawingConnector = true;
                    Editor.ConnectorStartPin = hitPin;
                }
                return;
            }

            var hitNode = HitTestNode(canvasPoint);
            if (hitNode is not null)
            {
                if (Editor is not null)
                {
                    Editor.SelectedNode = hitNode;
                    Editor.NodeSelected?.Invoke(hitNode);
                }
                _draggedNode = hitNode;
                _isDraggingNode = true;
                _dragNodeStartX = hitNode.X;
                _dragNodeStartY = hitNode.Y;
                hitNode.IsSelected = true;
                return;
            }

            _isSelecting = true;
            _selectionStart = canvasPoint;
            _selectionEnd = canvasPoint;

            if (Editor is not null)
            {
                Editor.SelectedNode = null;
                Editor.NodeSelected?.Invoke(null);
            }
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var point = e.GetPosition(this);
        var canvasPoint = ToCanvas(point);

        if (_isPanning)
        {
            var dx = point.X - _lastMousePosition.X;
            var dy = point.Y - _lastMousePosition.Y;
            _panX += dx;
            _panY += dy;
            _lastMousePosition = point;
            SyncToEditor();
            InvalidateVisual();
            return;
        }

        if (_isDraggingNode && _draggedNode is not null)
        {
            var dx = canvasPoint.X - _dragStart.X;
            var dy = canvasPoint.Y - _dragStart.Y;
            _draggedNode.X = _dragNodeStartX + dx;
            _draggedNode.Y = _dragNodeStartY + dy;
            InvalidateVisual();
            return;
        }

        if (_isDrawingConnector)
        {
            _connectorEndPoint = canvasPoint;
            if (Editor is not null)
            {
                Editor.ConnectorEndX = _connectorEndPoint.X;
                Editor.ConnectorEndY = _connectorEndPoint.Y;
            }
            InvalidateVisual();
            return;
        }

        if (_isSelecting)
        {
            _selectionEnd = canvasPoint;
            InvalidateVisual();
            return;
        }

        _hoveredNode = HitTestNode(canvasPoint);
        _hoveredPin = HitTestPin(canvasPoint);
        Cursor = _hoveredPin is not null
            ? new Cursor(StandardCursorType.Cross)
            : _hoveredNode is not null
                ? new Cursor(StandardCursorType.Hand)
                : new Cursor(StandardCursorType.Arrow);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (_isPanning)
        {
            _isPanning = false;
            Cursor = new Cursor(StandardCursorType.Arrow);
            return;
        }

        if (_isDraggingNode && _draggedNode is not null)
        {
            var newX = _draggedNode.X;
            var newY = _draggedNode.Y;
            if (Math.Abs(newX - _dragNodeStartX) > 1 || Math.Abs(newY - _dragNodeStartY) > 1)
            {
                Editor?.MoveNode(_draggedNode, newX, newY);
            }
            _isDraggingNode = false;
            _draggedNode = null;
            InvalidateVisual();
        }

        if (_isDrawingConnector)
        {
            var endPoint = ToCanvas(e.GetPosition(this));
            var targetPin = HitTestPin(endPoint);
            if (targetPin is not null && _connectorStartPin is not null
                && _connectorStartPin.Parent != targetPin.Parent
                && targetPin.CanConnectInternal)
            {
                var connector = new DeviceTreeConnector(_connectorStartPin, targetPin);
                Editor?.DrawingCanvas.Connectors?.Add(connector);
            }

            _isDrawingConnector = false;
            _connectorStartPin = null;
            if (Editor is not null) Editor.IsDrawingConnector = false;
            InvalidateVisual();
            return;
        }

        if (_isSelecting)
        {
            _isSelecting = false;
            if (Editor is not null)
            {
                var selX = Math.Min(_selectionStart.X, _selectionEnd.X);
                var selY = Math.Min(_selectionStart.Y, _selectionEnd.Y);
                var selW = Math.Abs(_selectionEnd.X - _selectionStart.X);
                var selH = Math.Abs(_selectionEnd.Y - _selectionStart.Y);

                var selected = new List<DeviceTreeDrawingNode>();
                foreach (var node in (Editor.DrawingCanvas.Nodes ?? Enumerable.Empty<INode>()).OfType<DeviceTreeDrawingNode>())
                {
                    if (node.X < selX + selW && node.X + node.Width > selX
                        && node.Y < selY + selH && node.Y + node.Height > selY)
                    {
                        selected.Add(node);
                        node.IsSelected = true;
                    }
                    else
                    {
                        node.IsSelected = false;
                    }
                }
                Editor.SelectedNodes = new System.Collections.ObjectModel.ObservableCollection<DeviceTreeDrawingNode>(selected);
            }
            InvalidateVisual();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Delete && Editor?.SelectedNode is not null)
            Editor.DeleteSelectedCommand.Execute(null);
        else if (e.Key == Key.Z && e.KeyModifiers.HasFlag(KeyModifiers.Control) && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            Editor?.UndoCommand.Execute(null);
        else if ((e.Key == Key.Z && e.KeyModifiers.HasFlag(KeyModifiers.Control | KeyModifiers.Shift))
                 || (e.Key == Key.Y && e.KeyModifiers.HasFlag(KeyModifiers.Control)))
            Editor?.RedoCommand.Execute(null);
        else if (e.Key == Key.A && e.KeyModifiers.HasFlag(KeyModifiers.Control))
            Editor?.SelectAllCommand.Execute(null);
    }

    private DeviceTreeDrawingNode? HitTestNode(Point canvasPoint)
    {
        if (Editor?.DrawingCanvas.Nodes is null) return null;
        foreach (var node in Editor.DrawingCanvas.Nodes.OfType<DeviceTreeDrawingNode>().Reverse())
        {
            if (canvasPoint.X >= node.X && canvasPoint.X <= node.X + node.Width
                && canvasPoint.Y >= node.Y && canvasPoint.Y <= node.Y + node.Height)
                return node;
        }
        return null;
    }

    private DeviceTreePin? HitTestPin(Point canvasPoint)
    {
        if (Editor?.DrawingCanvas.Nodes is null) return null;
        foreach (var node in Editor.DrawingCanvas.Nodes.OfType<DeviceTreeDrawingNode>())
        {
            for (var i = 0; i < node.Pins.Count; i++)
            {
                var pin = node.Pins[i] as DeviceTreePin;
                if (pin is null) continue;
                var pinPos = GetPinPosition(node, i);
                if (Point.Distance(canvasPoint, pinPos) <= PinRadius + 4)
                    return pin;
            }
        }
        return null;
    }

    private static Point GetPinPosition(DeviceTreeDrawingNode node, int pinIndex)
    {
        var y = node.Y + HeaderHeight + 4 + pinIndex * PinSpacing + PinSpacing / 2;
        var pin = node.Pins[pinIndex] as DeviceTreePin;
        var x = pin?.Alignment == PinAlignment.Right
            ? node.X + node.Width - PinRadius - 4
            : node.X + PinRadius + 4;
        return new Point(x, y);
    }

    private Point ToCanvas(Point screenPoint)
    {
        return new Point(
            screenPoint.X - _panX,
            screenPoint.Y - _panY
        );
    }

    private void SyncToEditor()
    {
        if (Editor is null) return;
        Editor.PanX = _panX;
        Editor.PanY = _panY;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        DrawBackground(context);
        DrawGrid(context);

        using (context.PushTransform(Matrix.CreateTranslation(_panX, _panY)))
        {
            DrawDepthIndicators(context);

            if (Editor?.DrawingCanvas.Connectors is not null)
                foreach (var connector in Editor.DrawingCanvas.Connectors.OfType<DeviceTreeConnector>())
                    DrawConnector(context, connector);

            if (Editor?.DrawingCanvas.Nodes is not null)
                foreach (var node in Editor.DrawingCanvas.Nodes.OfType<DeviceTreeDrawingNode>())
                    DrawNode(context, node);

            if (_isDrawingConnector && _connectorStartPin is not null)
                DrawPendingConnector(context);

            if (_isSelecting)
                DrawSelectionRect(context);
        }
    }

    private void DrawBackground(DrawingContext context)
    {
        context.DrawRectangle(new SolidColorBrush(BackgroundColor), null, new Rect(0, 0, Bounds.Width, Bounds.Height));
    }

    private void DrawGrid(DrawingContext context)
    {
        var majorSize = GridSize * 5;
        var pen = new Pen(new SolidColorBrush(GridColor), 0.5);
        var majorPen = new Pen(new SolidColorBrush(GridColorMajor), 0.8);

        var startX = _panX % GridSize;
        var startY = _panY % GridSize;

        for (var x = startX; x < Bounds.Width; x += GridSize)
        {
            var isMajor = Math.Abs((x - _panX) % majorSize) < 0.5;
            context.DrawLine(isMajor ? majorPen : pen, new Point(x, 0), new Point(x, Bounds.Height));
        }
        for (var y = startY; y < Bounds.Height; y += GridSize)
        {
            var isMajor = Math.Abs((y - _panY) % majorSize) < 0.5;
            context.DrawLine(isMajor ? majorPen : pen, new Point(0, y), new Point(Bounds.Width, y));
        }
    }

    private void DrawDepthIndicators(DrawingContext context)
    {
        if (Editor?.DrawingCanvas.Nodes is null) return;
        var depths = Editor.DrawingCanvas.Nodes.OfType<DeviceTreeDrawingNode>()
            .Select(n => n.Depth).Distinct().OrderBy(d => d).ToList();

        foreach (var depth in depths)
        {
            var x = 40 + depth * 280 - 10;
            var brush = new SolidColorBrush(DepthIndicatorColor);
            context.DrawLine(new Pen(brush, 1, new DashStyle(new[] { 4.0, 4.0 }, 0)),
                new Point(x, 0), new Point(x, 2000));
        }
    }

    private void DrawNode(DrawingContext context, DeviceTreeDrawingNode node)
    {
        var w = Math.Max(node.Width, NodeMinWidth);
        var pinCount = node.Pins.Count;
        var h = HeaderHeight + 4 + pinCount * PinSpacing + 4;
        node.Height = h;

        var isSelected = node.IsSelected || Editor?.SelectedNode == node;
        var isHovered = _hoveredNode == node;

        var borderPen = new Pen(new SolidColorBrush(
            isSelected ? NodeHeaderColor : isHovered ? Color.FromRgb(0x6C, 0x70, 0x86) : NodeBorderColor),
            isSelected ? 2 : 1.5);
        var bgBrush = new SolidColorBrush(isSelected
            ? Color.FromRgb(0x3A, 0x3B, 0x50)
            : isHovered
                ? Color.FromRgb(0x37, 0x38, 0x4C)
                : NodeBgColor);

        var roundRect = new RoundedRect(new Rect(node.X, node.Y, w, h), 6);
        context.DrawRectangle(bgBrush, borderPen, roundRect, BoxShadows.Parse("0 2 8 0 rgba(0,0,0,0.4)"));

        var headerColor = node.TreeNode.Name == "/"
            ? Color.FromRgb(0xF3, 0x8B, 0xA8)
            : node.TreeNode.Children.Count > 0
                ? Color.FromRgb(0x89, 0xB4, 0xFA)
                : Color.FromRgb(0xBA, 0xC2, 0xDE);
        context.DrawRectangle(new SolidColorBrush(headerColor), null,
            new RoundedRect(new Rect(node.X, node.Y, w, HeaderHeight), 6, 6, 0, 0));

        var depthIndent = node.Depth * 2;
        var formattedTitle = new FormattedText(
            node.TreeNode.FullName,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            InterBoldTypeface,
            11,
            new SolidColorBrush(Colors.White));
        context.DrawText(formattedTitle, new Point(node.X + 8 + depthIndent, node.Y + 6));

        if (node.Depth > 0)
        {
            var depthBadge = new FormattedText(
                $"L{node.Depth}",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                InterTypeface,
                8,
                new SolidColorBrush(Color.FromRgb(0xC9, 0xA0, 0xDC)));
            context.DrawText(depthBadge, new Point(node.X + w - 28, node.Y + 8));
        }

        var propertyY = node.Y + HeaderHeight + 4;
        for (var i = 0; i < node.Pins.Count; i++)
        {
            var pin = node.Pins[i] as DeviceTreePin;
            if (pin is null) continue;

            var pinPos = GetPinPosition(node, i);
            var isPinHovered = _hoveredPin == pin;

            var pinColor = pin.PinDirectionValue == PinDirection.Input ? PinInputColor
                : pin.PinDirectionValue == PinDirection.Output ? PinOutputColor
                : PinOtherColor;

            if (isPinHovered)
            {
                var hoverBrush = new SolidColorBrush(Color.FromArgb(60, pinColor.R, pinColor.G, pinColor.B));
                context.DrawEllipse(hoverBrush, null, pinPos, PinRadius + 3, PinRadius + 3);
            }

            var pinBrush = new SolidColorBrush(pinColor);
            context.DrawEllipse(pinBrush, new Pen(new SolidColorBrush(Colors.White), 0.5),
                pinPos, PinRadius, PinRadius);

            var labelX = pin.Alignment == PinAlignment.Right
                ? pinPos.X - PinRadius - 6
                : pinPos.X + PinRadius + 6;

            var formattedLabel = new FormattedText(
                pin.Name,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                InterTypeface,
                9,
                new SolidColorBrush(NodeTextColor));

            if (pin.Alignment == PinAlignment.Right)
            {
                var textWidth = EstimateTextWidth(pin.Name, 9);
                context.DrawText(formattedLabel, new Point(labelX - textWidth, propertyY));
            }
            else
            {
                context.DrawText(formattedLabel, new Point(labelX, propertyY));
            }

            var typeLabel = new FormattedText(
                pin.ValueHint,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                InterTypeface,
                7,
                new SolidColorBrush(Color.FromRgb(0x6C, 0x70, 0x86)));
            var labelWidth = EstimateTextWidth(pin.Name, 9);
            var typeWidth = EstimateTextWidth(pin.ValueHint, 7);
            var typeX = pin.Alignment == PinAlignment.Right
                ? pinPos.X - PinRadius - 8 - labelWidth - typeWidth
                : pinPos.X + PinRadius + 8 + labelWidth;
            context.DrawText(typeLabel, new Point(typeX, propertyY + 1));

            propertyY += PinSpacing;
        }
    }

    private void DrawConnector(DrawingContext context, DeviceTreeConnector connector)
    {
        if (connector.Start is null || connector.End is null) return;

        var startPoint = GetPinScreenPosition(connector.Start);
        var endPoint = GetPinScreenPosition(connector.End);

        var color = connector.IsSelected ? ConnectorSelectedColor : ConnectorColor;
        var pen = new Pen(new SolidColorBrush(color), connector.IsSelected ? 2.5 : 2,
            lineCap: PenLineCap.Round);

        var geometry = CreateBezierGeometry(startPoint, endPoint);
        context.DrawGeometry(null, pen, geometry);

        var midX = (startPoint.X + endPoint.X) / 2;
        var midY = (startPoint.Y + endPoint.Y) / 2;
        var arrowBrush = new SolidColorBrush(color);
        context.DrawEllipse(arrowBrush, null, new Point(midX, midY), 4, 4);
    }

    private void DrawPendingConnector(DrawingContext context)
    {
        if (_connectorStartPin is null) return;
        var startNode = _connectorStartPin.Parent as DeviceTreeDrawingNode;
        if (startNode is null) return;

        var startPoint = GetPinScreenPosition(_connectorStartPin);
        var endPoint = _connectorEndPoint;
        var pen = new Pen(new SolidColorBrush(ConnectorSelectedColor), 2, lineCap: PenLineCap.Round)
        {
            DashStyle = new DashStyle(new[] { 4.0, 4.0 }, 0)
        };

        var geometry = CreateBezierGeometry(startPoint, endPoint);
        context.DrawGeometry(null, pen, geometry);
    }

    private void DrawSelectionRect(DrawingContext context)
    {
        var x = Math.Min(_selectionStart.X, _selectionEnd.X);
        var y = Math.Min(_selectionStart.Y, _selectionEnd.Y);
        var w = Math.Abs(_selectionEnd.X - _selectionStart.X);
        var h = Math.Abs(_selectionEnd.Y - _selectionStart.Y);

        if (w > 2 && h > 2)
        {
            context.DrawRectangle(
                new SolidColorBrush(SelectionRectFill),
                new Pen(new SolidColorBrush(SelectionRectColor), 1),
                new Rect(x, y, w, h));
        }
    }

    private Point GetPinScreenPosition(IPin pin)
    {
        if (pin.Parent is DeviceTreeDrawingNode node)
        {
            for (var i = 0; i < node.Pins.Count; i++)
            {
                if (node.Pins[i] == pin)
                    return GetPinPosition(node, i);
            }
        }
        return new Point(0, 0);
    }

    private static StreamGeometry CreateBezierGeometry(Point start, Point end)
    {
        var geometry = new StreamGeometry();
        using var ctx = geometry.Open();
        ctx.BeginFigure(start, false);
        var dx = Math.Max(Math.Abs(end.X - start.X) * 0.4, 50);
        var cp1 = new Point(start.X + dx, start.Y);
        var cp2 = new Point(end.X - dx, end.Y);
        ctx.CubicBezierTo(cp1, cp2, end);
        ctx.EndFigure(false);
        return geometry;
    }

    private static double EstimateTextWidth(string text, double fontSize)
    {
        return text.Length * fontSize * 0.6;
    }
}
