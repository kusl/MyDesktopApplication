using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Themes.Fluent2;

namespace MyDesktopApplication.UI.Tests;

public sealed class TestApp : Application
{
    private static readonly Uri BaseUri = new("avares://MyDesktopApplication.UI.Tests");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new Fluent2Theme());
        Styles.Add(new StyleInclude(BaseUri)
        {
            Source = new Uri("avares://MyDesktopApplication.Shared/Styles/AppTheme.axaml")
        });
    }
}
