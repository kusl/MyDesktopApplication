namespace MyDesktopApplication.Core.Entities;

public class QuizAnswer : UserEvent
{
    public QuestionType QuestionType { get; set; }
    public string Country1Code { get; set; } = string.Empty;
    public string Country2Code { get; set; } = string.Empty;
    public string SelectedCode { get; set; } = string.Empty;
    public string CorrectCode { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public DateTimeOffset AnsweredAt { get; set; } = DateTimeOffset.UtcNow;

    public override DateTimeOffset OccurredAt => AnsweredAt;
}
