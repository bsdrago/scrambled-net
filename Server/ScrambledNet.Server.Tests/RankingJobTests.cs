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

// The same questions for the two places where the ranking can live.
[TestFixture(false)]
[TestFixture(true)]
public class RankingJobTests(bool isFirestore)
{
    sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }

    // Passes everything on. The other two change only a part.
    class PassingStore(IRankingStore store) : IRankingStore
    {
        protected virtual T Step<T>(Func<T> action) => action();

        void Step(Action action) => Step(() => { action(); return 0; });

        public virtual long? FindSeed(int day) => store.FindSeed(day);
        public void AddSeed(int day, long seed) => store.AddSeed(day, seed);
        public IEnumerable<Submission> ReadQueue(int maximum) => store.ReadQueue(maximum);
        public Leaderboard ReadLeaderboard(int day, SkillLevel level) => store.ReadLeaderboard(day, level);
        public IEnumerable<Report> ReadReports(int maximum) => store.ReadReports(maximum);
        public Review? FindReview(string player) => store.FindReview(player);
        public IEnumerable<Review> ReadDecisions(int maximum) => store.ReadDecisions(maximum);
        public IEnumerable<string> ReadRemovals(int maximum) => store.ReadRemovals(maximum);
        public IReadOnlyList<Result> FindResults(string player) => store.FindResults(player);
        public bool AddResult(Result result) => Step(() => store.AddResult(result));
        public void WriteLeaderboard(Leaderboard leaderboard) => Step(() => store.WriteLeaderboard(leaderboard));
        public void Remove(Submission submission) => Step(() => store.Remove(submission));
        public void Refuse(Submission submission, Refusal reason) => Step(() => store.Refuse(submission, reason));
        public void CountFailure(Submission submission) => Step(() => store.CountFailure(submission));
        public void CloseReport(Report report, Review? review) => Step(() => store.CloseReport(report, review));
        public void MarkHidden(Review review) => Step(() => store.MarkHidden(review));
        public void RemoveResult(Result result) => Step(() => store.RemoveResult(result));
        public void RemovePlayer(string player) => Step(() => store.RemovePlayer(player));
        public int RemoveOld(int day, int maximum) => Step(() => store.RemoveOld(day, maximum));
    }

    // Stops the program in the middle, like a computer that is turned off.
    sealed class StoppingStore(IRankingStore store, int steps) : PassingStore(store)
    {
        int left = steps;

        protected override T Step<T>(Func<T> action) => left-- > 0 ? action() : throw new OperationCanceledException();
    }

    // One game makes the checker itself fail, and not only refuse.
    sealed class BrokenSeedStore(IRankingStore store) : PassingStore(store)
    {
        public override long? FindSeed(int day)
        {
            return day == TestGames.Day ? base.FindSeed(day) : throw new InvalidOperationException();
        }
    }

    ITestRanking ranking = null!;
    IRankingStore store = null!;
    readonly List<string> log = [];

    [SetUp]
    public void SetUp()
    {
        ranking = isFirestore ? new EmulatorRanking() : new FolderRanking();
        store = ranking.Store;
        store.AddSeed(TestGames.Day, TestGames.Seed);
        log.Clear();
    }

    [TearDown]
    public void TearDown() => ranking?.Dispose();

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

    // The first visit of 2026-12-27 keeps what is from 2025-12-27 on.
    [Test]
    public void AfterAYear_ResultsAreRemoved()
    {
        foreach (int day in new[] { 20250301, 20251226, 20251227 })
        {
            var result = new Result(day, SkillLevel.Novice, "ana", "Ana", 9, 8f, "old" + day);
            store.AddResult(result);
            Leaderboard leaderboard = store.ReadLeaderboard(day, SkillLevel.Novice);
            leaderboard.Add(result);
            store.WriteLeaderboard(leaderboard);
        }
        Submission game = TestGames.Send(TestGames.Play(), "bob", "x");
        DateTime limit = new(2025, 12, 27, 0, 0, 0, DateTimeKind.Utc);
        store.Refuse(game with { Id = "bob-old", ReceivedAt = limit.AddSeconds(-1) }, Refusal.NotTheFirst);
        store.Refuse(game with { Id = "bob-new", ReceivedAt = limit }, Refusal.NotTheFirst);

        Assert.That(Run().Expired, Is.Zero, "Only the first visit of a day looks for them");
        Assert.That(Run(now: TestGames.Noon.AddDays(1)).Expired, Is.EqualTo(5));
        Assert.That(store.FindResults("ana").Select(result => result.Day), Is.EqualTo(new[] { 20251227 }));
        Assert.That(store.ReadLeaderboard(20251226, SkillLevel.Novice).FewestClicks, Is.Empty);
        Assert.That(store.ReadLeaderboard(20251227, SkillLevel.Novice).FewestClicks, Has.Count.EqualTo(1));
        Assert.That(ranking.FindRefusal("bob-old"), Is.Null);
        Assert.That(ranking.FindRefusal("bob-new"), Is.Not.Null);
    }

    [Test]
    public void ManyOldResults_GoInTheSameVisit()
    {
        for (int i = 0; i < RankingJob.BatchSize + 5; i++)
            store.AddResult(new Result(20250301, SkillLevel.Novice, "p" + i, null, 9, 8f, "s" + i));
        Assert.That(Run(now: TestGames.Noon.AddDays(1)).Expired, Is.EqualTo(RankingJob.BatchSize + 5));
    }

    [Test]
    public void TwoLists_HaveTheirOwnOrder()
    {
        ranking.Send(TestGames.Send(TestGames.Play(pause: 0.8f), "careful", "a"));
        ranking.Send(TestGames.Send(TestGames.Play(pause: 0.3f, wastedClicks: 8), "quick", "b"));
        Assert.That(Run(), Is.EqualTo(new JobReport(2, 0, 0)));
        Assert.That(Names(Read().FewestClicks), Is.EqualTo("careful,quick"));
        Assert.That(Names(Read().ShortestTime), Is.EqualTo("quick,careful"));
        Assert.That(store.ReadQueue(9), Is.Empty);
    }

    [Test]
    public void EachLevel_HasItsOwnLeaderboard()
    {
        ranking.Send(TestGames.Send(TestGames.Play(SkillLevel.Novice), "ana", "a"));
        ranking.Send(TestGames.Send(TestGames.Play(SkillLevel.Insane), "ana", "b"));
        Assert.That(Run().Accepted, Is.EqualTo(2));
        Assert.That(Read().FewestClicks, Has.Count.EqualTo(1));
        Assert.That(Read(SkillLevel.Insane).FewestClicks, Has.Count.EqualTo(1));
    }

    [Test]
    public void OnlyTheFirstGame_Counts()
    {
        ranking.Send(TestGames.Send(TestGames.Play(), "ana", "better", TestGames.Noon.AddMinutes(5)));
        ranking.Send(TestGames.Send(TestGames.Play(wastedClicks: 6), "ana", "first", TestGames.Noon));
        Assert.That(Run(), Is.EqualTo(new JobReport(1, 1, 0)));
        Assert.That(Read().FewestClicks.Single().Clicks, Is.EqualTo(TestGames.Play(wastedClicks: 6).clicks));
        Assert.That(ranking.FindRefusal("better"), Is.EqualTo("NotTheFirst"));
    }

    // The queue lets the same id come back after the first game has left it.
    [Test]
    public void SameIdAtAnotherTime_IsAnotherGame()
    {
        ranking.Send(TestGames.Send(TestGames.Play(wastedClicks: 6), "ana", "a"));
        Run();
        ranking.Send(TestGames.Send(TestGames.Play(), "bia", "b"));
        Run();
        ranking.Send(TestGames.Send(TestGames.Play(), "ana", "a", TestGames.Noon.AddMinutes(9)));
        Assert.That(Run(), Is.EqualTo(new JobReport(0, 1, 0)));
        Assert.That(Read().ClickPlaces.Total, Is.EqualTo(2));
        Assert.That(ranking.FindRefusal("a"), Is.EqualTo("NotTheFirst"));
    }

    [Test]
    public void LongQueue_ComesInOrder()
    {
        for (int i = 0; i < 45; i++)
            ranking.Send(new Submission($"s{i:00}", "p", null, TestGames.Noon.AddSeconds(-(i / 2)), "x"));
        List<string> all = store.ReadQueue(200).Select(submission => submission.Id).ToList();
        Assert.That(all, Has.Count.EqualTo(45));
        Assert.That(all, Is.Unique);
        Assert.That(all[0], Is.EqualTo("s44"));
        Assert.That(all[^2..], Is.EqualTo(new[] { "s00", "s01" }));
        Assert.That(store.ReadQueue(30).Count(), Is.EqualTo(30));
        Assert.That(Run(), Is.EqualTo(new JobReport(0, 45, 0)));
    }

    [Test]
    public void NameAndCountry_ReachTheLeaderboard()
    {
        ranking.Send(TestGames.Send(TestGames.Play(), nickname: "José さくら") with { Country = "BR" });
        Run();
        LeaderboardEntry entry = Read().ShortestTime.Single();
        Assert.That((entry.Nickname, entry.Country), Is.EqualTo(("José さくら", "BR")));
        Assert.That(entry.Time, Is.GreaterThan(5f));
    }

    // Whatever the moment of the stop, the next visit ends with the same leaderboard.
    [Test]
    public void StoppingInTheMiddle_CountsNoGameTwice([Range(0, 6)] int steps)
    {
        ranking.Send(TestGames.Send(TestGames.Play(), "ana", "a"));
        ranking.Send(TestGames.Send(TestGames.Play(wastedClicks: 4), "bia", "b", TestGames.Noon.AddMinutes(1)));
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
        Assert.That(ranking.FindRefusal("a") ?? ranking.FindRefusal("b"), Is.Null);
    }

    [Test]
    public void GameThatAlwaysFails_LeavesTheQueue()
    {
        var broken = new BrokenSeedStore(store);
        DateTime now = TestGames.Noon;
        ranking.Send(TestGames.Send(TestGames.Play(day: 20261225), "bad", "a", now.AddDays(-1)));
        ranking.Send(TestGames.Send(TestGames.Play(), "ana", "b", now));
        Assert.That(Run(broken), Is.EqualTo(new JobReport(1, 0, 1)));
        Assert.That(Run(broken), Is.EqualTo(new JobReport(0, 0, 1)));
        Assert.That(store.ReadQueue(9).Count(), Is.EqualTo(1));
        Assert.That(Run(broken), Is.EqualTo(new JobReport(0, 0, 1)));
        Assert.That(store.ReadQueue(9), Is.Empty);
        Assert.That(ranking.FindRefusal("a"), Is.EqualTo("FailedTooOften"));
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

    static readonly string Board = $"{TestGames.Day}-0";

    void SendThree()
    {
        ranking.Send(TestGames.Send(TestGames.Play(), "ana", $"ana-{Board}"));
        ranking.Send(TestGames.Send(TestGames.Play(wastedClicks: 4), "bia", $"bia-{Board}", TestGames.Noon.AddMinutes(1), "Bia"));
        ranking.Send(TestGames.Send(TestGames.Play(SkillLevel.Normal), "bia", $"bia-{TestGames.Day}-1", TestGames.Noon.AddMinutes(2), "Bia"));
    }

    [Test]
    public void OffensiveName_IsNotPublished()
    {
        ranking.Send(TestGames.Send(TestGames.Play(), nickname: "f.u.c.k"));
        Assert.That(Run().Accepted, Is.EqualTo(1));
        Assert.That(Read().FewestClicks.Single().Nickname, Is.Null);
    }

    [Test]
    public void Reports_WaitForAPerson()
    {
        SendThree();
        Run();
        ranking.SendReport("ana", "bia", Board);
        ranking.SendReport("caio", "bia", Board);
        Assert.That(Run().Reported, Is.EqualTo(2));
        Assert.That(store.FindReview("bia"), Is.EqualTo(new Review("bia", "Bia", 2)));
        Assert.That(Read().FindName("bia"), Is.EqualTo("Bia"), "Reports alone hide nobody.");
        Assert.That(store.ReadReports(9), Is.Empty);

        ranking.HideNames("bia");
        Assert.That(Run().Hidden, Is.EqualTo(1));
        Assert.That(Read().FindName("bia") ?? Read(SkillLevel.Normal).FindName("bia"), Is.Null);
        Assert.That(Read().FewestClicks, Has.Count.EqualTo(2), "The result stays.");
        Assert.That(Read().FindName("ana"), Is.EqualTo("Ana"));
        Assert.That(Run().Hidden, Is.Zero);

        ranking.Send(TestGames.Send(TestGames.Play(SkillLevel.Expert), "bia", $"bia-{TestGames.Day}-2", nickname: "Other"));
        Run();
        Assert.That(Read(SkillLevel.Expert).FewestClicks.Single().Nickname, Is.Null, "Nor the next names.");
    }

    // Another report may arrive between the decision and the next visit.
    [Test]
    public void NewReport_KeepsTheDecision()
    {
        SendThree();
        Run();
        ranking.SendReport("ana", "bia", Board);
        Run();
        ranking.HideNames("bia");
        ranking.SendReport("caio", "bia", Board);
        Assert.That(Run().Hidden, Is.EqualTo(1));
        Assert.That(Read().FindName("bia"), Is.Null);
    }

    [Test]
    public void FalseReport_IsForgotten()
    {
        SendThree();
        Run();
        ranking.SendReport("ana", "nobody", Board);
        ranking.SendReport("ana", "bia", "99999999-4");
        Assert.That(Run().Reported, Is.Zero);
        Assert.That(store.FindReview("nobody") ?? store.FindReview("bia"), Is.Null);
        Assert.That(store.ReadReports(9), Is.Empty);
    }

    [Test]
    public void WhoLeaves_IsErasedEverywhere()
    {
        SendThree();
        Run();
        ranking.SendReport("ana", "bia", Board);
        Run();
        ranking.Send(TestGames.Send(TestGames.Play(), "bia", $"bia-{Board}", TestGames.Noon.AddMinutes(8)));
        Run();
        ranking.Send(new Submission($"bia-{TestGames.Day}-3", "bia", null, TestGames.Noon, "x"));
        ranking.AskForRemoval("bia");
        Assert.That(Run().Removed, Is.EqualTo(1));
        Assert.That(Names(Read().FewestClicks), Is.EqualTo("ana"));
        Assert.That(Read().ClickPlaces.Total, Is.EqualTo(1));
        Assert.That(Read(SkillLevel.Normal).TimePlaces.Total, Is.Zero);
        Assert.That(store.FindResults("bia"), Is.Empty);
        Assert.That(store.FindReview("bia"), Is.Null);
        Assert.That(store.ReadRemovals(9), Is.Empty);
        Assert.That(ranking.FindRefusal($"bia-{Board}"), Is.Null);
        Assert.That(ranking.FindRefusal($"bia-{TestGames.Day}-3"), Is.Null);
        Assert.That(store.FindResults("ana"), Has.Count.EqualTo(1));
        if (ranking is EmulatorRanking emulator)
            Assert.That(emulator.FindTraces("bia"), Is.Empty);
    }

    // A name that begins like another one is another player.
    [Test]
    public void Leaving_TouchesNobodyElse()
    {
        ranking.Send(new Submission($"bia2-{Board}", "bia2", null, TestGames.Noon, "x"));
        ranking.Send(new Submission($"bi-{Board}", "bi", null, TestGames.Noon, "x"));
        Run();
        ranking.AskForRemoval("bia");
        Run();
        Assert.That(ranking.FindRefusal($"bia2-{Board}"), Is.Not.Null);
        Assert.That(ranking.FindRefusal($"bi-{Board}"), Is.Not.Null);
    }

    [Test]
    public void StoppingInTheMiddle_RemovesNobodyTwice([Range(0, 5)] int steps)
    {
        SendThree();
        Run();
        ranking.AskForRemoval("bia");
        try
        {
            Run(new StoppingStore(store, steps));
        }
        catch (OperationCanceledException)
        {
        }
        Run();
        Assert.That(Names(Read().ShortestTime), Is.EqualTo("ana"));
        Assert.That(Read().ClickPlaces.Total, Is.EqualTo(1));
        Assert.That(Read(SkillLevel.Normal).ClickPlaces.Total, Is.Zero);
        Assert.That(store.ReadRemovals(9), Is.Empty);
    }

    // The game was in the leaderboard, but the visit stopped before saying so.
    [Test]
    public void LeavingAfterAStop_KeepsTheCountRight([Range(0, 3)] int steps)
    {
        ranking.Send(TestGames.Send(TestGames.Play(), "ana", $"ana-{Board}"));
        Run();
        ranking.Send(TestGames.Send(TestGames.Play(), "bia", $"bia-{Board}"));
        try
        {
            Run(new StoppingStore(store, steps));
        }
        catch (OperationCanceledException)
        {
        }
        ranking.AskForRemoval("bia");
        Run();
        Assert.That(Read().ClickPlaces.Total, Is.EqualTo(1));
        Assert.That(Names(Read().FewestClicks), Is.EqualTo("ana"));
    }

    [Test]
    public void PlaceLeftInAFullList_IsNotGivenToAWorseResult()
    {
        static Result Create(int i) => new(TestGames.Day, SkillLevel.Novice, "p" + i, null, 100 + i, 10 + i, "s" + i);
        var leaderboard = new Leaderboard();
        for (int i = 0; i < Leaderboard.Length + 10; i++)
            leaderboard.Add(Create(i));
        leaderboard.Remove(Create(5));
        leaderboard.Add(Create(500));
        Assert.That(leaderboard.FewestClicks, Has.Count.EqualTo(Leaderboard.Length - 1));
        Assert.That(leaderboard.ClickPlaces.GetPlace(600), Is.EqualTo(110));
        leaderboard.Add(Create(5));
        Assert.That(leaderboard.FewestClicks[5].Player, Is.EqualTo("p5"));
    }
}
