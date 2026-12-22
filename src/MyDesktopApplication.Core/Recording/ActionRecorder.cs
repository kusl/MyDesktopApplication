using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Core.Recording;

public sealed class ActionRecorder : IActionRecorder
{
    private readonly Lock _gate = new();
    private readonly IContextSnapshotProvider _contexts;
    private readonly ISwipeVoteRepository _swipes;
    private readonly IMatchVoteRepository _matches;
    private readonly IQuizAnswerRepository _answers;
    private readonly IGameStateRepository _states;
    private readonly IGameTelemetry? _telemetry;

    private CancellationTokenSource _hurry = new();
    private Task _tail = Task.CompletedTask;

    public ActionRecorder(
        IContextSnapshotProvider contexts,
        ISwipeVoteRepository swipes,
        IMatchVoteRepository matches,
        IQuizAnswerRepository answers,
        IGameStateRepository states,
        IGameTelemetry? telemetry = null)
    {
        _contexts = contexts;
        _swipes = swipes;
        _matches = matches;
        _answers = answers;
        _states = states;
        _telemetry = telemetry;
    }

    public event EventHandler? SaveFailed;

    public void Record(SwipeVote vote) => Enqueue(vote, () => _swipes.AddAsync(vote));

    public void Record(MatchVote vote) => Enqueue(vote, () => _matches.AddAsync(vote));

    public void Record(QuizAnswer answer, GameState progress)
    {
        var copy = progress.Clone();
        Enqueue(answer, () => _answers.AddAsync(answer, copy));
    }

    public void Save(GameState progress)
    {
        var copy = progress.Clone();
        lock (_gate)
            Append(() => _states.SaveAsync(copy), nameof(GameState));
    }

    public async Task FlushAsync()
    {
        Task tail;
        CancellationTokenSource hurry;
        lock (_gate)
        {
            if (_tail.IsCompleted)
                return;
            tail = _tail;
            hurry = _hurry;
            _hurry = new CancellationTokenSource();
        }

        await hurry.CancelAsync().ConfigureAwait(false);
        await tail.ConfigureAwait(false);
        hurry.Dispose();
    }

    private void Enqueue(UserEvent entry, Func<Task> persist)
    {
        lock (_gate)
        {
            var capture = _contexts.CaptureAsync(_hurry.Token);
            Append(
                async () =>
                {
                    entry.Context = await ResolveAsync(capture, entry).ConfigureAwait(false);
                    await persist().ConfigureAwait(false);
                },
                entry.GetType().Name);
        }
    }

    private void Append(Func<Task> work, string recordType)
    {
        var previous = _tail;
        _tail = Task.Run(() => RunAsync(previous, work, recordType));
    }

    private async Task RunAsync(Task previous, Func<Task> work, string recordType)
    {
        await previous.ConfigureAwait(false);
        try
        {
            await work().ConfigureAwait(false);
        }
        catch (Exception)
        {
            _telemetry?.RecordSaveFailed(recordType);
            SaveFailed?.Invoke(this, EventArgs.Empty);
        }
    }

    private static async Task<ContextSnapshot> ResolveAsync(Task<ContextSnapshot> capture, UserEvent entry)
    {
        try
        {
            return await capture.ConfigureAwait(false);
        }
        catch (Exception)
        {
            return ContextSnapshot.Missing(entry.Id, entry.OccurredAt, CaptureStatus.Error);
        }
    }
}
