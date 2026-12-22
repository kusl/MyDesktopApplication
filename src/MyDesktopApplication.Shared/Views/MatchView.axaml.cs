using Avalonia.Controls;
using Avalonia.Input;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared.Views;

public partial class MatchView : UserControl
{
    public MatchView()
    {
        InitializeComponent();
        CelebrationBridge.Attach(this, Sparks);
        KeyboardShortcuts.Attach(this, OnShortcut);
    }

    private bool OnShortcut(Key key)
    {
        if (DataContext is not MatchViewModel viewModel)
            return false;

        switch (key)
        {
            case Key.Left or Key.Up:
                viewModel.PickLeftCommand.Execute(null);
                return true;
            case Key.Right or Key.Down:
                viewModel.PickRightCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }
}
