using Avalonia.Controls;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Loaded += async (_, _) =>
        {
            if (DataContext is ShellViewModel vm)
            {
                await vm.InitializeAsync();
            }
        };
    }
}
