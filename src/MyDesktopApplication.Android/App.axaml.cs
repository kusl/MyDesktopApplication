using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using MyDesktopApplication.Android.Views;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure;
using MyDesktopApplication.Infrastructure.Observability;
using MyDesktopApplication.Shared;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Android;

public partial class App : Avalonia.Application
{
    public static IServiceProvider? Services { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = BuildServices();
        services.StartObservability();
        services.InitializeDatabase();
        Services = services;

        if (ApplicationLifetime is IActivityApplicationLifetime activityLifetime)
        {
            activityLifetime.MainViewFactory = CreateMainView;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static ServiceProvider BuildServices()
    {
        var databasePath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "countryquiz.db");

        var services = new ServiceCollection();
        services.AddInfrastructure(databasePath);
        services.AddObservability();
        services.AddSingleton<IFeedbackService, AndroidFeedbackService>();
        services.AddSingleton<IContextCapturer, AndroidContextCapturer>();
        services.AddSingleton<IPermissionService, AndroidPermissionService>();
        services.AddCountryQuizApp();
        return services.BuildServiceProvider();
    }

    private static Control CreateMainView()
    {
        var shell = Services!.GetRequiredService<ShellViewModel>();
        var view = new MainView { DataContext = shell };
        _ = shell.InitializeAsync();
        return view;
    }
}
