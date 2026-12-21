using CommunityToolkit.Mvvm.ComponentModel;

namespace MyDesktopApplication.Shared.ViewModels;

public abstract class PageViewModel : ObservableObject
{
    public virtual Task InitializeAsync() => Task.CompletedTask;

    public virtual Task ActivateAsync() => Task.CompletedTask;
}
