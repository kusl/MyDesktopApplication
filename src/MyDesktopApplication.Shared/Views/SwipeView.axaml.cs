using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared.Views;

public partial class SwipeView : UserControl
{
    private const double Threshold = 110;

    private readonly TranslateTransform _translate = new();
    private Border? _card;
    private bool _dragging;
    private double _startX;

    public SwipeView()
    {
        InitializeComponent();
        _card = this.FindControl<Border>("SwipeCard");
        if (_card is not null)
        {
            _card.RenderTransform = _translate;
            _card.PointerPressed += OnPointerPressed;
            _card.PointerMoved += OnPointerMoved;
            _card.PointerReleased += OnPointerReleased;
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _dragging = true;
        _startX = e.GetPosition(this).X;
        e.Pointer.Capture(_card);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging)
            return;
        _translate.X = e.GetPosition(this).X - _startX;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_dragging)
            return;
        _dragging = false;
        var dx = _translate.X;
        _translate.X = 0;
        e.Pointer.Capture(null);

        if (DataContext is not SwipeViewModel vm)
            return;
        if (dx >= Threshold)
            vm.LikeCommand.Execute(null);
        else if (dx <= -Threshold)
            vm.DislikeCommand.Execute(null);
    }
}
