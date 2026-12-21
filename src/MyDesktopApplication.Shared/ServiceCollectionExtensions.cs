using Microsoft.Extensions.DependencyInjection;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCountryQuizApp(this IServiceCollection services)
    {
        services.AddSingleton<FeedbackSettings>();
        services.AddTransient<CountryQuizViewModel>();
        services.AddTransient<SwipeViewModel>();
        services.AddTransient<MatchViewModel>();
        services.AddTransient<RanksViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ShellViewModel>();
        return services;
    }
}
