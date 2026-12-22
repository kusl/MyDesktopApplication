using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Desktop.Views;
using MyDesktopApplication.Infrastructure;
using MyDesktopApplication.Infrastructure.Context;
using MyDesktopApplication.Infrastructure.Observability;
using MyDesktopApplication.Shared;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Desktop;

public partial class App : Avalonia.Application
{
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(3);

    private ServiceProvider? _services;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _services = BuildServices();
            _services.StartObservability();
            _services.InitializeDatabase();

            desktop.MainWindow = new MainWindow { DataContext = _services.GetRequiredService<ShellViewModel>() };
            desktop.Exit += OnExit;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddInfrastructure();
        services.AddObservability();
        services.AddSingleton<IFeedbackService, DesktopFeedbackService>();
        services.AddSingleton<IContextCapturer, DesktopContextCapturer>();
        services.AddCountryQuizApp();
        return services.BuildServiceProvider();
    }

    private void OnExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        if (_services is not { } services)
            return;

        var shell = services.GetRequiredService<ShellViewModel>();
        Task.Run(shell.FlushAsync).Wait(ExitTimeout);
        services.Dispose();
        _services = null;
    }
}
