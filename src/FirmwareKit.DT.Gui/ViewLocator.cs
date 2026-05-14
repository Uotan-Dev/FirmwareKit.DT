using Avalonia.Controls;
using Avalonia.Controls.Templates;
using FirmwareKit.DT.Gui.ViewModels;
using FirmwareKit.DT.Gui.Views;
using System;
using System.Collections.Generic;

namespace FirmwareKit.DT.Gui;

public class ViewLocator : IDataTemplate
{
    private readonly Dictionary<Type, Control> _viewCache = new();

    public Control? Build(object? param)
    {
        if (param is null) return null;

        var type = param.GetType();

        if (_viewCache.TryGetValue(type, out var cached))
            return cached;

        var view = param switch
        {
            EditorViewModel => (Control)new NodeEditorView(),
            PropertyPanelViewModel => new PropertyPanelView(),
            _ => new TextBlock { Text = param.GetType().FullName }
        };

        _viewCache[type] = view;
        return view;
    }

    public bool Match(object? data)
    {
        return data is EditorViewModel
            || data is PropertyPanelViewModel;
    }
}
