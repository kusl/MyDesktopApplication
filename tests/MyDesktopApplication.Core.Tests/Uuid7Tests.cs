using System.Collections.Concurrent;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Identity;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class Uuid7Tests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 4, 5, 6, 7, 89, TimeSpan.Zero);

    [Fact]
    public void Next_CreatesVersion7WithTheRfcVariant()
    {
        var id = new Uuid7Generator(new ManualClock(Now)).Next();

        id.Version.ShouldBe(7);
        Uuid7.IsValid(id).ShouldBeTrue();
        Uuid7.GetTimestamp(id).ShouldBe(Now);
    }

    [Fact]
    public void Next_IsStrictlyIncreasing_WithinOneMillisecond()
    {
        var generator = new Uuid7Generator(new ManualClock(Now), new Random(1));

        var ids = Enumerable.Range(0, 10_000).Select(_ => generator.Next()).ToList();

        for (var i = 1; i < ids.Count; i++)
        {
            ids[i].CompareTo(ids[i - 1]).ShouldBeGreaterThan(0);
            string.CompareOrdinal(ids[i].ToString(), ids[i - 1].ToString()).ShouldBeGreaterThan(0);
        }

        ids.ShouldAllBe(id => Uuid7.IsValid(id));
    }

    [Fact]
    public void Next_StaysIncreasing_WhenTheClockGoesBack()
    {
        var clock = new ManualClock(Now);
        var generator = new Uuid7Generator(clock);
        var first = generator.Next();

        clock.Now = Now.AddMinutes(-5);
        var second = generator.Next();

        second.CompareTo(first).ShouldBeGreaterThan(0);
        Uuid7.GetTimestamp(second).ShouldBe(Now);
    }

    [Fact]
    public void Next_CountsUpInRandA_WithinOneMillisecond()
    {
        var generator = new Uuid7Generator(new ManualClock(Now), new Random(1));

        var first = generator.Next();
        var second = generator.Next();

        Uuid7.GetRandA(second).ShouldBe(Uuid7.GetRandA(first) + 1);
    }

    [Fact]
    public void Next_IsUnique_AcrossThreads()
    {
        var generator = new Uuid7Generator(TimeProvider.System);
        ConcurrentBag<Guid> ids = [];

        Parallel.For(0, 8, _ =>
        {
            for (var i = 0; i < 2_000; i++)
                ids.Add(generator.Next());
        });

        ids.Distinct().Count().ShouldBe(16_000);
    }

    [Fact]
    public void FromContent_IsStableAndValid()
    {
        var first = Uuid7.FromContent(Now, "swipe|FRA|1");
        var again = Uuid7.FromContent(Now, "swipe|FRA|1");
        var other = Uuid7.FromContent(Now, "swipe|FRA|0");

        again.ShouldBe(first);
        other.ShouldNotBe(first);
        Uuid7.IsValid(first).ShouldBeTrue();
        Uuid7.GetTimestamp(first).ShouldBe(Now);
    }

    [Fact]
    public void IsValid_RejectsOtherVersions()
    {
        Uuid7.IsValid(Guid.NewGuid()).ShouldBeFalse();
        Uuid7.IsValid(Guid.Empty).ShouldBeFalse();
    }

    [Fact]
    public void EveryRecordType_GetsAVersion7Id()
    {
        EntityBase[] records = [new GameState(), new AppSettings(), new QuizAnswer(), new SwipeVote(), new MatchVote()];

        records.ShouldAllBe(record => Uuid7.IsValid(record.Id));
    }
}
