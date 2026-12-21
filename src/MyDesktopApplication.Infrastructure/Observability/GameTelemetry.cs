using System.Diagnostics.Metrics;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Infrastructure.Observability;

public sealed class GameTelemetry : IGameTelemetry
{
    private readonly Counter<long> _questions;
    private readonly Counter<long> _answers;
    private readonly Counter<long> _resets;
    private readonly Counter<long> _swipes;
    private readonly Counter<long> _matches;

    public GameTelemetry()
    {
        _questions = AppTelemetry.Meter.CreateCounter<long>(
            "countryquiz.questions_generated",
            unit: "{question}",
            description: "Number of quiz questions generated.");

        _answers = AppTelemetry.Meter.CreateCounter<long>(
            "countryquiz.answers_submitted",
            unit: "{answer}",
            description: "Number of answers submitted.");

        _resets = AppTelemetry.Meter.CreateCounter<long>(
            "countryquiz.games_reset",
            unit: "{reset}",
            description: "Number of times data was reset.");

        _swipes = AppTelemetry.Meter.CreateCounter<long>(
            "countryquiz.swipes_recorded",
            unit: "{swipe}",
            description: "Number of swipe votes recorded.");

        _matches = AppTelemetry.Meter.CreateCounter<long>(
            "countryquiz.matches_recorded",
            unit: "{match}",
            description: "Number of head-to-head matchups recorded.");
    }

    public void RecordQuestionGenerated(QuestionType questionType)
    {
        _questions.Add(1, new KeyValuePair<string, object?>("question_type", questionType.ToString()));
    }

    public void RecordAnswer(bool isCorrect, QuestionType questionType)
    {
        _answers.Add(
            1,
            new KeyValuePair<string, object?>("correct", isCorrect),
            new KeyValuePair<string, object?>("question_type", questionType.ToString()));
    }

    public void RecordGameReset()
    {
        _resets.Add(1);
    }

    public void RecordSwipe(bool liked)
    {
        _swipes.Add(1, new KeyValuePair<string, object?>("liked", liked));
    }

    public void RecordMatch()
    {
        _matches.Add(1);
    }
}
