// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using NUnit.Framework;
using ScrambledNet.Core;

namespace ScrambledNet.Server.Tests;

public class RankingJobTests
{
    sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }

    // Stops the program in the middle, like a computer that is turned off.
    sealed class StoppingStore(IRankingStore store, int steps) : IRankingStore
    {
        int left = steps;

        T Step<T>(Func<T> action) => left-- > 0 ? action() : throw new OperationCanceledException();

        void Step(Action action) => Step(() => { action(); return 0; });

        public long? FindSeed(int day) => store.FindSeed(day);
        public void AddSeed(int day, long seed) => store.AddSeed(day, seed);
        public IReadOnlyList<Submission> ReadQueue(int maximum) => store.ReadQueue(maximum);
        public Leaderboard ReadLeaderboard(int day, SkillLevel level) => store.ReadLeaderboard(day, level);
        public bool AddResult(Result result) => Step(() => store.AddResult(result));
        public void WriteLeaderboard(Leaderboard leaderboard) => Step(() => store.WriteLeaderboard(leaderboard));
        public void Remove(Submission submission) => Step(() => store.Remove(submission));
        public void Refuse(Submission submission, Refusal reason) => Step(() => store.Refuse(submission, reason));
        public void CountFailure(Submission submission) => Step(() => store.CountFailure(submission));
    }

    // One game makes the checker itself fail, and not only refuse.
    sealed class BrokenSeedStore(IRankingStore store) : IRankingStore
    {
        public long? FindSeed(int day) => day == TestGames.Day ? store.FindSeed(day) : throw new InvalidOperationException();
        public void AddSeed(int day, long seed) => store.AddSeed(day, seed);
        public IReadOnlyList<Submission> ReadQueue(int maximum) => store.ReadQueue(maximum);
        public Leaderboard ReadLeaderboard(int day, SkillLevel level) => store.ReadLeaderboard(day, level);
        public bool AddResult(Result result) => store.AddResult(result);
        public void WriteLeaderboard(Leaderboard leaderboard) => store.WriteLeaderboard(leaderboard);
        public void Remove(Submission submission) => store.Remove(submission);
        public void Refuse(Submission submission, Refusal reason) => store.Refuse(submission, reason);
        public void CountFailure(Submission submission) => store.CountFailure(submission);
    }

    string folder = "";
    FileStore store = null!;
    readonly List<string> log = [];

    [SetUp]
    public void SetUp()
    {
        folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "ranking-" + Guid.NewGuid().ToString("N"));
        store = new FileStore(folder);
        store.AddSeed(TestGames.Day, TestGames.Seed);
        log.Clear();
    }

    [TearDown]
    public void TearDown() => Directory.Delete(folder, true);

    JobReport Run(IRankingStore? other = null, DateTime? now = null)
    {
        return new RankingJob(other ?? store, new FixedClock(now ?? TestGames.Noon), log.Add).Run();
    }

    Leaderboard Read(SkillLevel level = SkillLevel.Novice) => store.ReadLeaderboard(TestGames.Day, level);

    static string Names(List<LeaderboardEntry> list) => string.Join(",", list.Select(entry => entry.Player));

    [Test]
    public void Seed_IsCreatedOncePerDay()
    {
        DateTime next = TestGames.Noon.Date.AddDays(1);
        Run(now: next.AddSeconds(-1));
        Assert.That(store.FindSeed(20261227), Is.Null);
        Run(now: next);
        long? seed = store.FindSeed(20261227);
        Assert.That(seed, Is.Not.Null.And.Positive);
        Run(now: next.AddHours(5));
        Assert.That(store.FindSeed(20261227), Is.EqualTo(seed));
        Assert.That(store.FindSeed(TestGames.Day), Is.EqualTo(TestGames.Seed));
        Assert.That(string.Join("", log), Does.Not.Contain(seed.ToString()));
    }

    [Test]
    public void TwoLists_HaveTheirOwnOrder()
    {
        store.Send(TestGames.Send(TestGames.Play(pause: 0.8f), "careful", "a"));
        store.Send(TestGames.Send(TestGames.Play(pause: 0.3f, wastedClicks: 8), "quick", "b"));
        Assert.That(Run(), Is.EqualTo(new JobReport(2, 0, 0)));
        Assert.That(Names(Read().FewestClicks), Is.EqualTo("careful,quick"));
        Assert.That(Names(Read().ShortestTime), Is.EqualTo("quick,careful"));
        Assert.That(store.ReadQueue(9), Is.Empty);
    }

    [Test]
    public void EachLevel_HasItsOwnLeaderboard()
    {
        store.Send(TestGames.Send(TestGames.Play(SkillLevel.Novice), "ana", "a"));
        store.Send(TestGames.Send(TestGames.Play(SkillLevel.Insane), "ana", "b"));
        Assert.That(Run().Accepted, Is.EqualTo(2));
        Assert.That(Read().FewestClicks, Has.Count.EqualTo(1));
        Assert.That(Read(SkillLevel.Insane).FewestClicks, Has.Count.EqualTo(1));
    }

    [Test]
    public void OnlyTheFirstGame_Counts()
    {
        store.Send(TestGames.Send(TestGames.Play(), "ana", "better", TestGames.Noon.AddMinutes(5)));
        store.Send(TestGames.Send(TestGames.Play(wastedClicks: 6), "ana", "first", TestGames.Noon));
        Assert.That(Run(), Is.EqualTo(new JobReport(1, 1, 0)));
        Assert.That(Read().FewestClicks.Single().Clicks, Is.EqualTo(TestGames.Play(wastedClicks: 6).clicks));
        Assert.That(File.ReadAllText(Path.Combine(folder, "refused", "better.json")), Does.Contain("NotTheFirst"));
    }

    // Whatever the moment of the stop, the next visit ends with the same leaderboard.
    [Test]
    public void StoppingInTheMiddle_CountsNoGameTwice([Range(0, 6)] int steps)
    {
        store.Send(TestGames.Send(TestGames.Play(), "ana", "a"));
        store.Send(TestGames.Send(TestGames.Play(wastedClicks: 4), "bia", "b", TestGames.Noon.AddMinutes(1)));
        try
        {
            Run(new StoppingStore(store, steps));
        }
        catch (OperationCanceledException)
        {
        }
        Run();
        Assert.That(Names(Read().FewestClicks), Is.EqualTo("ana,bia"));
        Assert.That(Names(Read().ShortestTime), Is.EqualTo("ana,bia"));
        Assert.That(Read().ClickPlaces.Total, Is.EqualTo(2));
        Assert.That(Read().TimePlaces.Total, Is.EqualTo(2));
        Assert.That(store.ReadQueue(9), Is.Empty);
        Assert.That(Directory.GetFiles(Path.Combine(folder, "refused")), Is.Empty);
    }

    [Test]
    public void GameThatAlwaysFails_LeavesTheQueue()
    {
        var broken = new BrokenSeedStore(store);
        DateTime now = TestGames.Noon;
        store.Send(TestGames.Send(TestGames.Play(day: 20261225), "bad", "a", now.AddDays(-1)));
        store.Send(TestGames.Send(TestGames.Play(), "ana", "b", now));
        Assert.That(Run(broken), Is.EqualTo(new JobReport(1, 0, 1)));
        Assert.That(Run(broken), Is.EqualTo(new JobReport(0, 0, 1)));
        Assert.That(store.ReadQueue(9), Has.Count.EqualTo(1));
        Assert.That(Run(broken), Is.EqualTo(new JobReport(0, 0, 1)));
        Assert.That(store.ReadQueue(9), Is.Empty);
        Assert.That(File.ReadAllText(Path.Combine(folder, "refused", "a.json")), Does.Contain("FailedTooOften"));
    }

    [Test]
    public void Leaderboard_KeepsOnlyTheBest()
    {
        var leaderboard = new Leaderboard();
        for (int i = 0; i < Leaderboard.Length + 50; i++)
            leaderboard.Add(new Result(TestGames.Day, SkillLevel.Novice, "p" + i, null, 500 - i, 10 + i, "s" + i));
        Assert.That(leaderboard.FewestClicks, Has.Count.EqualTo(Leaderboard.Length));
        Assert.That(leaderboard.FewestClicks[0].Player, Is.EqualTo("p149"));
        Assert.That(leaderboard.ShortestTime[0].Player, Is.EqualTo("p0"));
        Assert.That(leaderboard.ClickPlaces.Total, Is.EqualTo(150));
        Assert.That(leaderboard.ClickPlaces.GetPlace(500), Is.EqualTo(150), "Out of the list, but not of the count.");
    }

    [Test]
    public void EqualResults_KeepTheOrderOfArrival()
    {
        var leaderboard = new Leaderboard();
        foreach (string player in new[] { "first", "second", "third" })
            leaderboard.Add(new Result(TestGames.Day, SkillLevel.Novice, player, null, 30, 20, player));
        Assert.That(Names(leaderboard.FewestClicks), Is.EqualTo("first,second,third"));
    }
}
