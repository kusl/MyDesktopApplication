using CommunityToolkit.Mvvm.ComponentModel;
using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Shared.ViewModels;

public sealed partial class QuestionTypeOption : ObservableObject
{
    private readonly Action<QuestionType> _onSelected;

    [ObservableProperty] private bool _isSelected;

    public QuestionTypeOption(QuestionType type, Action<QuestionType> onSelected)
    {
        Type = type;
        _onSelected = onSelected;
    }

    public QuestionType Type { get; }
    public string Label => Type.GetShortLabel();

    partial void OnIsSelectedChanged(bool value)
    {
        if (value)
            _onSelected(Type);
    }
}
