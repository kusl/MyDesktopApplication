using Android.Content.PM;
using Avalonia.Android;
using Microsoft.Extensions.DependencyInjection;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Android;

[Activity(
    Label = "Country Quiz",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
public class MainActivity : AvaloniaMainActivity
{
    public static MainActivity? Current { get; private set; }

    private static ShellViewModel? Shell => App.Services?.GetService<ShellViewModel>();

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;
        base.OnCreate(savedInstanceState);
    }

    protected override void OnResume()
    {
        base.OnResume();
        Shell?.OnResumed();
    }

    protected override void OnStop()
    {
        _ = Shell?.FlushAsync();
        base.OnStop();
    }

    protected override void OnDestroy()
    {
        if (Current == this)
            Current = null;
        base.OnDestroy();
    }
}
