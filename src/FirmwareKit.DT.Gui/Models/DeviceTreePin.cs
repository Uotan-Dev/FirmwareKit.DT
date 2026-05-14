using CommunityToolkit.Mvvm.ComponentModel;
using NodeEditor.Model;
using System;

namespace FirmwareKit.DT.Gui.Models;

public partial class DeviceTreePin : ObservableObject, IPin
{
    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private INode? _parent;

    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    [ObservableProperty]
    private double _width = 12;

    [ObservableProperty]
    private double _height = 12;

    [ObservableProperty]
    private PinAlignment _alignment;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _canSelectInternal = true;

    [ObservableProperty]
    private bool _canConnectInternal = true;

    [ObservableProperty]
    private bool _canDisconnectInternal = true;

    public PinDirection PinDirectionValue { get; }

    public string ValueHint { get; }

    public DeviceTreePin(INode parent, string name, string valueHint, PinAlignment alignment, PinDirection direction)
    {
        _parent = parent;
        _name = name;
        ValueHint = valueHint;
        _alignment = alignment;
        PinDirectionValue = direction;
    }

    bool IPin.CanConnect() => CanConnectInternal;
    bool IPin.CanDisconnect() => CanDisconnectInternal;

    public event EventHandler<PinCreatedEventArgs>? Created;
    public event EventHandler<PinRemovedEventArgs>? Removed;
    public event EventHandler<PinMovedEventArgs>? Moved;
    public event EventHandler<PinSelectedEventArgs>? Selected;
    public event EventHandler<PinDeselectedEventArgs>? Deselected;
    public event EventHandler<PinResizedEventArgs>? Resized;
    public event EventHandler<PinConnectedEventArgs>? Connected;
    public event EventHandler<PinDisconnectedEventArgs>? Disconnected;

    void IPin.OnCreated() { }
    void IPin.OnRemoved() { }
    void IPin.OnMoved() { }
    void IPin.OnSelected() { }
    void IPin.OnDeselected() { }
    void IPin.OnResized() { }
    void IPin.OnConnected() { }
    void IPin.OnDisconnected() { }
}
