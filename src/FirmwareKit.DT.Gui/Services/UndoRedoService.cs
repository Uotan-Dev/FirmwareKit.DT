using System;
using System.Collections.Generic;

namespace FirmwareKit.DT.Gui.Services;

public interface IUndoableAction
{
    string Description { get; }
    void Execute();
    void Undo();
}

public class UndoRedoService
{
    private readonly Stack<IUndoableAction> _undoStack = new();
    private readonly Stack<IUndoableAction> _redoStack = new();
    private bool _isExecuting;

    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;
    public int UndoCount => _undoStack.Count;
    public int RedoCount => _redoStack.Count;

    public string? UndoDescription => _undoStack.Count > 0 ? _undoStack.Peek().Description : null;
    public string? RedoDescription => _redoStack.Count > 0 ? _redoStack.Peek().Description : null;

    public event Action? StateChanged;

    public void Execute(IUndoableAction action)
    {
        if (_isExecuting) return;
        _isExecuting = true;
        try
        {
            action.Execute();
            _undoStack.Push(action);
            _redoStack.Clear();
            StateChanged?.Invoke();
        }
        finally
        {
            _isExecuting = false;
        }
    }

    public void Undo()
    {
        if (_undoStack.Count == 0 || _isExecuting) return;
        _isExecuting = true;
        try
        {
            var action = _undoStack.Pop();
            action.Undo();
            _redoStack.Push(action);
            StateChanged?.Invoke();
        }
        finally
        {
            _isExecuting = false;
        }
    }

    public void Redo()
    {
        if (_redoStack.Count == 0 || _isExecuting) return;
        _isExecuting = true;
        try
        {
            var action = _redoStack.Pop();
            action.Execute();
            _undoStack.Push(action);
            StateChanged?.Invoke();
        }
        finally
        {
            _isExecuting = false;
        }
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        StateChanged?.Invoke();
    }
}

public class PropertyChangeAction : IUndoableAction
{
    private readonly Action<string> _setter;
    private readonly string _oldValue;
    private readonly string _newValue;
    private readonly string _propertyName;
    private readonly string _nodeName;

    public string Description => $"Change {_nodeName}.{_propertyName}";

    public PropertyChangeAction(Action<string> setter, string oldValue, string newValue, string propertyName, string nodeName)
    {
        _setter = setter;
        _oldValue = oldValue;
        _newValue = newValue;
        _propertyName = propertyName;
        _nodeName = nodeName;
    }

    public void Execute() => _setter(_newValue);
    public void Undo() => _setter(_oldValue);
}

public class NodeMoveAction : IUndoableAction
{
    private readonly Action<double, double> _setPosition;
    private readonly double _oldX;
    private readonly double _oldY;
    private readonly double _newX;
    private readonly double _newY;
    private readonly string _nodeName;

    public string Description => $"Move {_nodeName}";

    public NodeMoveAction(Action<double, double> setPosition, double oldX, double oldY, double newX, double newY, string nodeName)
    {
        _setPosition = setPosition;
        _oldX = oldX;
        _oldY = oldY;
        _newX = newX;
        _newY = newY;
        _nodeName = nodeName;
    }

    public void Execute() => _setPosition(_newX, _newY);
    public void Undo() => _setPosition(_oldX, _oldY);
}

public class NodeRenameAction : IUndoableAction
{
    private readonly Action<string> _rename;
    private readonly string _oldName;
    private readonly string _newName;

    public string Description => $"Rename {_oldName} to {_newName}";

    public NodeRenameAction(Action<string> rename, string oldName, string newName)
    {
        _rename = rename;
        _oldName = oldName;
        _newName = newName;
    }

    public void Execute() => _rename(_newName);
    public void Undo() => _rename(_oldName);
}
