using Microsoft.Extensions.DependencyInjection;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCountryQuizApp(this IServiceCollection services)
    {
        services.AddSingleton<AppPreferences>();
        services.AddSingleton<ICaptureConsent>(provider => provider.GetRequiredService<AppPreferences>());
        services.AddSingleton<FeedbackPlayer>();

        services.AddSingleton<CountryQuizViewModel>();
        services.AddSingleton<SwipeViewModel>();
        services.AddSingleton<MatchViewModel>();
        services.AddSingleton<RanksViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<ShellViewModel>();
        return services;
    }
}
