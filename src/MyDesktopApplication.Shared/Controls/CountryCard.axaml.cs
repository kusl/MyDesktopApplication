using Avalonia;
using Avalonia.Controls;
using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Shared.Controls;

public partial class CountryCard : UserControl
{
    public CountryCard()
    {
        InitializeComponent();
    }

    [GeneratedStyledProperty]
    public partial Country? Country { get; set; }
}
