using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using MyDesktopApplication.Shared.Controls;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared.Views;

public partial class QuizView : UserControl
{
    private const double ShakeSeconds = 0.42;
    private const double ShakeDistance = 9;
    private const double ShakeCycles = 3;

    private readonly TranslateTransform _shake = new();
    private readonly FrameLoop _shakeLoop;
    private CountryQuizViewModel? _viewModel;
    private double _shakeAge;

    public QuizView()
    {
        InitializeComponent();
        Answers.RenderTransform = _shake;
        _shakeLoop = new FrameLoop(this, StepShake);
        CelebrationBridge.Attach(this, Sparks);
        KeyboardShortcuts.Attach(this, OnShortcut);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Follow(DataContext as CountryQuizViewModel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Follow(null);
        _shakeLoop.Stop();
        _shake.X = 0;
        base.OnDetachedFromVisualTree(e);
    }

    private void Follow(CountryQuizViewModel? viewModel)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel = viewModel;
        if (_viewModel is not null)
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CountryQuizViewModel.HasAnswered) || _viewModel is not { } viewModel)
            return;

        if (!viewModel.HasAnswered)
        {
            Scroller.ScrollToHome();
            return;
        }

        Dispatcher.UIThread.Post(ShowNextButton, DispatcherPriority.Loaded);
        if (viewModel.IsWrongAnswer && !viewModel.Preferences.ReduceMotion)
        {
            _shakeAge = 0;
            _shakeLoop.Start();
        }
    }

    private void ShowNextButton()
    {
        NextButton.BringIntoView();
        NextButton.Focus();
    }

    private bool StepShake(double seconds)
    {
        _shakeAge += seconds;
        var share = Math.Min(1, _shakeAge / ShakeSeconds);
        _shake.X = ShakeDistance * (1 - share) * Math.Sin(2 * Math.PI * ShakeCycles * share);
        return share < 1;
    }

    private bool OnShortcut(Key key)
    {
        if (_viewModel is not { IsResetConfirmationVisible: false } viewModel)
            return false;

        switch (key)
        {
            case Key.D1 or Key.NumPad1 when !viewModel.HasAnswered:
                viewModel.SelectCountryCommand.Execute("1");
                return true;
            case Key.D2 or Key.NumPad2 when !viewModel.HasAnswered:
                viewModel.SelectCountryCommand.Execute("2");
                return true;
            case Key.N when viewModel.HasAnswered:
                viewModel.NextRoundCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }
}
