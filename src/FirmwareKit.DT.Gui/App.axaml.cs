using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using FirmwareKit.DT.Gui.ViewModels;
using FirmwareKit.DT.Gui.Views;
using System.Diagnostics;
using Application = Avalonia.Application;

namespace FirmwareKit.DT.Gui;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Debug.WriteLine("[App] Creating MainWindowViewModel...");
            var vm = new MainWindowViewModel();

            Debug.WriteLine("[App] Loading sample device tree...");
            Services.DeviceTreeLoaderService.LoadSample(vm.Editor);

            Debug.WriteLine("[App] Creating MainWindow...");
            desktop.MainWindow = new MainWindow
            {
                DataContext = vm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
