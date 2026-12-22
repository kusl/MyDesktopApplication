using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using MyDesktopApplication.Shared.Controls;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared.Views;

public partial class SwipeView : UserControl
{
    private const double SecondCardScale = 0.95;
    private const double ThirdCardScale = 0.90;
    private const double SecondCardDrop = 12;
    private const double ThirdCardDrop = 22;

    private readonly ScaleTransform _secondScale = new();
    private readonly TranslateTransform _secondDrop = new();
    private readonly ScaleTransform _thirdScale = new();
    private readonly TranslateTransform _thirdDrop = new();

    public SwipeView()
    {
        InitializeComponent();

        SecondCard.RenderTransform = new TransformGroup { Children = { _secondScale, _secondDrop } };
        ThirdCard.RenderTransform = new TransformGroup { Children = { _thirdScale, _thirdDrop } };
        ArrangeDeck(0);

        Card.PropertyChanged += OnCardPropertyChanged;
        Card.Committed += OnCommitted;
        NopeButton.Click += (_, _) => Card.Commit(SwipeDirection.Nope);
        LikeButton.Click += (_, _) => Card.Commit(SwipeDirection.Like);
        KeyboardShortcuts.Attach(this, OnShortcut);
    }

    private void OnCardPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == SwipeCard.ProgressProperty)
            ArrangeDeck(Card.Progress);
    }

    private void ArrangeDeck(double progress)
    {
        _secondScale.ScaleX = _secondScale.ScaleY = Between(SecondCardScale, 1, progress);
        _secondDrop.Y = Between(SecondCardDrop, 0, progress);
        _thirdScale.ScaleX = _thirdScale.ScaleY = Between(ThirdCardScale, SecondCardScale, progress);
        _thirdDrop.Y = Between(ThirdCardDrop, SecondCardDrop, progress);
    }

    private static double Between(double from, double to, double share) => from + ((to - from) * share);

    private void OnCommitted(object? sender, SwipeDirection direction)
    {
        if (DataContext is not SwipeViewModel viewModel)
            return;

        if (direction == SwipeDirection.Like)
            viewModel.LikeCommand.Execute(null);
        else
            viewModel.DislikeCommand.Execute(null);
    }

    private bool OnShortcut(Key key)
    {
        switch (key)
        {
            case Key.Left:
                Card.Commit(SwipeDirection.Nope);
                return true;
            case Key.Right:
                Card.Commit(SwipeDirection.Like);
                return true;
            default:
                return false;
        }
    }
}
