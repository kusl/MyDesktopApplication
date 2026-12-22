using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Recording;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class ActionRecorderTests
{
    private readonly IContextSnapshotProvider _contexts = Substitute.For<IContextSnapshotProvider>();
    private readonly ISwipeVoteRepository _swipes = Substitute.For<ISwipeVoteRepository>();
    private readonly IQuizAnswerRepository _answers = Substitute.For<IQuizAnswerRepository>();
    private readonly ActionRecorder _recorder;

    public ActionRecorderTests()
    {
        ReturnContext(_ => Task.FromResult(CreateSnapshot(CaptureStatus.Unavailable)));
        _recorder = new ActionRecorder(
            _contexts,
            _swipes,
            Substitute.For<IMatchVoteRepository>(),
            _answers,
            Substitute.For<IGameStateRepository>());
    }

    [Fact]
    public async Task Record_SavesInOrderWithContext()
    {
        List<SwipeVote> saved = [];
        await _swipes.AddAsync(Arg.Do<SwipeVote>(saved.Add), Arg.Any<CancellationToken>());

        foreach (var code in new[] { "FRA", "JPN", "KEN" })
            _recorder.Record(new SwipeVote { CountryCode = code });
        await _recorder.FlushAsync();

        saved.Select(vote => vote.CountryCode).ShouldBe(["FRA", "JPN", "KEN"]);
        saved.ShouldAllBe(vote => vote.Context != null);
    }

    [Fact]
    public async Task Record_ReturnsBeforeTheContextIsReady()
    {
        var gate = new TaskCompletionSource<ContextSnapshot>();
        ReturnContext(_ => gate.Task);

        _recorder.Record(new SwipeVote { CountryCode = "FRA" });
        await _swipes.DidNotReceive().AddAsync(Arg.Any<SwipeVote>(), Arg.Any<CancellationToken>());

        gate.SetResult(CreateSnapshot(CaptureStatus.Unavailable));
        await _recorder.FlushAsync();
        await _swipes.Received(1).AddAsync(Arg.Any<SwipeVote>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Flush_CutsAWaitingCaptureShort()
    {
        ReturnContext(WaitUntilHurriedAsync);
        var vote = new SwipeVote { CountryCode = "FRA" };

        _recorder.Record(vote);
        await _recorder.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        vote.Context!.Location.Status.ShouldBe(CaptureStatus.Timeout);
        await _swipes.Received(1).AddAsync(vote, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FailedSave_IsReported_AndLaterRecordsAreStillSaved()
    {
        _swipes.AddAsync(Arg.Is<SwipeVote>(vote => vote.CountryCode == "BAD"), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException()));
        var failures = 0;
        _recorder.SaveFailed += (_, _) => failures++;

        _recorder.Record(new SwipeVote { CountryCode = "BAD" });
        _recorder.Record(new SwipeVote { CountryCode = "FRA" });
        await _recorder.FlushAsync();

        failures.ShouldBe(1);
        await _swipes.Received(1).AddAsync(
            Arg.Is<SwipeVote>(vote => vote.CountryCode == "FRA"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordAnswer_SavesTheScoreAsItWas()
    {
        var progress = new GameState();
        progress.RecordAnswer(true);

        _recorder.Record(new QuizAnswer(), progress);
        progress.RecordAnswer(true);
        await _recorder.FlushAsync();

        await _answers.Received(1).AddAsync(
            Arg.Any<QuizAnswer>(),
            Arg.Is<GameState>(state => state.TotalAnswered == 1),
            Arg.Any<CancellationToken>());
    }

    private static async Task<ContextSnapshot> WaitUntilHurriedAsync(CancellationToken ct)
    {
        var hurried = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var registration = ct.Register(hurried.SetResult);
        await hurried.Task;
        return CreateSnapshot(CaptureStatus.Timeout);
    }

    private static ContextSnapshot CreateSnapshot(CaptureStatus status)
        => ContextSnapshot.Missing(Guid.CreateVersion7(), DateTimeOffset.UtcNow, status);

    private void ReturnContext(Func<CancellationToken, Task<ContextSnapshot>> capture)
        => _contexts.CaptureAsync(Arg.Any<CancellationToken>()).Returns(call => capture(call.Arg<CancellationToken>()));
}
