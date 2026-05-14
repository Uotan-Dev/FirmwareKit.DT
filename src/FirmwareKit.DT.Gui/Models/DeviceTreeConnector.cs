using CommunityToolkit.Mvvm.ComponentModel;
using NodeEditor.Model;
using System;
using System.Collections.Generic;

namespace FirmwareKit.DT.Gui.Models;

public partial class DeviceTreeConnector : ObservableObject, IConnector
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private IDrawingNode? _parent;

    [ObservableProperty]
    private ConnectorOrientation _orientation = ConnectorOrientation.Auto;

    [ObservableProperty]
    private ConnectorStyle _style = default;

    [ObservableProperty]
    private ConnectorRoutingMode _routingMode = ConnectorRoutingMode.Auto;

    [ObservableProperty]
    private ConnectorArrowStyle _startArrow = ConnectorArrowStyle.None;

    [ObservableProperty]
    private ConnectorArrowStyle _endArrow = ConnectorArrowStyle.None;

    [ObservableProperty]
    private IPin? _start;

    [ObservableProperty]
    private IPin? _end;

    [ObservableProperty]
    private double _offset;

    [ObservableProperty]
    private IList<ConnectorPoint>? _waypoints;

    [ObservableProperty]
    private bool _isVisible = true;

    [ObservableProperty]
    private bool _isLocked;

    [ObservableProperty]
    private bool _canSelectInternal = true;

    [ObservableProperty]
    private bool _canRemoveInternal = true;

    [ObservableProperty]
    private bool _isSelected;

    bool IConnector.CanSelect() => CanSelectInternal;
    bool IConnector.CanRemove() => CanRemoveInternal;

    public DeviceTreeConnector() { }

    public DeviceTreeConnector(IPin start, IPin end)
    {
        _start = start;
        _end = end;
    }

    public event EventHandler<ConnectorCreatedEventArgs>? Created;
    public event EventHandler<ConnectorRemovedEventArgs>? Removed;
    public event EventHandler<ConnectorSelectedEventArgs>? Selected;
    public event EventHandler<ConnectorDeselectedEventArgs>? Deselected;
    public event EventHandler<ConnectorStartChangedEventArgs>? StartChanged;
    public event EventHandler<ConnectorEndChangedEventArgs>? EndChanged;

    void IConnector.OnCreated() { }
    void IConnector.OnRemoved() { }
    void IConnector.OnSelected() { }
    void IConnector.OnDeselected() { }
    void IConnector.OnStartChanged() { }
    void IConnector.OnEndChanged() { }
}
