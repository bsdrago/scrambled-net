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

public class GameCheckerTests
{
    static Refusal Check(Submission submission, out Result? result)
    {
        return GameChecker.Check(submission, day => day == TestGames.Day ? TestGames.Seed : null, out result);
    }

    static Refusal CheckChanged(Action<SavedGame> change)
    {
        SavedGame game = TestGames.Play();
        change(game);
        return Check(TestGames.Send(game), out _);
    }

    [Test]
    public void GoodGame_GetsItsOwnClicksAndTime([Values] SkillLevel level)
    {
        SavedGame game = TestGames.Play(level);
        Assert.That(Check(TestGames.Send(game), out Result? result), Is.EqualTo(Refusal.None));
        Assert.That(result!.Clicks, Is.EqualTo(game.clicks));
        Assert.That(result.Time, Is.EqualTo(game.elapsedTime).Within(0.07f));
        Assert.That((result.Day, result.Level, result.Player), Is.EqualTo((TestGames.Day, level, "ana")));
    }

    [Test]
    public void FalseNumbers_ChangeNothing()
    {
        SavedGame game = TestGames.Play();
        int clicks = game.clicks;
        game.clicks = 1;
        game.elapsedTime = 1f;
        Assert.That(Check(TestGames.Send(game), out Result? result), Is.EqualTo(Refusal.None));
        Assert.That(result!.Clicks, Is.EqualTo(clicks));
        Assert.That(result.Time, Is.GreaterThan(5f));
    }

    [Test]
    public void BoardOfAnotherSeed_IsRefused()
    {
        SavedGame game = TestGames.Play(seed: DailyChallenge.GetOfflineSeed(TestGames.Day));
        Assert.That(Check(TestGames.Send(game), out _), Is.EqualTo(Refusal.WrongBoard));
    }

    [Test]
    public void EasierBoard_IsRefused()
    {
        Assert.That(CheckChanged(game => game.level = (int)SkillLevel.Expert), Is.EqualTo(Refusal.WrongBoard));
    }

    [Test]
    public void ChangedMoves_AreRefused()
    {
        Assert.That(CheckChanged(game => (game.moves, game.times) = (game.moves[..^3], game.times[..^3])),
            Is.EqualTo(Refusal.NotSolved));
        Assert.That(CheckChanged(game => game.times[2] = -1), Is.EqualTo(Refusal.Unreadable));
        Assert.That(CheckChanged(game => game.moves = []), Is.EqualTo(Refusal.Unreadable));
        Assert.That(CheckChanged(game => game.solverUsed = true), Is.EqualTo(Refusal.ImpossibleMoves));
    }

    [Test]
    public void PaceOfAMachine_IsRefused()
    {
        Assert.That(Check(TestGames.Send(TestGames.Play(SkillLevel.Expert, pause: 0.02f)), out _),
            Is.EqualTo(Refusal.TooFast));
    }

    [Test]
    public void TimeLongerThanTheDay_IsRefusedWithoutPlaying()
    {
        Assert.That(CheckChanged(game => Array.Fill(game.times, int.MaxValue)), Is.EqualTo(Refusal.LongerThanTheDay));
    }

    [TestCase(-1, Refusal.WrongDay)]
    [TestCase(24 * 60, Refusal.None)]
    [TestCase(24 * 60 + 59, Refusal.None)]
    [TestCase(25 * 60, Refusal.WrongDay)]
    public void OnlyItsOwnDay_IsAccepted(int minutes, Refusal expected)
    {
        DateTime at = new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Utc).AddMinutes(minutes);
        Assert.That(Check(TestGames.Send(TestGames.Play(), at: at), out _), Is.EqualTo(expected));
    }

    [Test]
    public void DayWithoutSeed_IsRefused()
    {
        SavedGame game = TestGames.Play(day: 20261225);
        Assert.That(Check(TestGames.Send(game, at: TestGames.Noon.AddDays(-1)), out _), Is.EqualTo(Refusal.WrongDay));
    }

    [TestCase("")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("{}")]
    [TestCase("{\"width\":\"x\"}")]
    [TestCase("{\"width\":1e99}")]
    [TestCase("not a game")]
    public void OtherTexts_AreRefused(string text)
    {
        Submission submission = TestGames.Send(TestGames.Play()) with { Game = text };
        Assert.That(Check(submission, out _), Is.EqualTo(Refusal.Unreadable));
    }

    [Test]
    public void HugeText_IsRefused()
    {
        Submission submission = TestGames.Send(TestGames.Play());
        submission = submission with { Game = submission.Game + new string(' ', GameChecker.LongestText) };
        Assert.That(Check(submission, out _), Is.EqualTo(Refusal.TooLarge));
    }

    [TestCase("")]
    [TestCase("../ana")]
    [TestCase("a/b")]
    [TestCase("a b")]
    public void StrangePlayers_AreRefused(string player)
    {
        Assert.That(Check(TestGames.Send(TestGames.Play(), player), out _), Is.EqualTo(Refusal.BadPlayer));
    }

    [TestCase("  Ana   Maria ", "Ana Maria")]
    [TestCase("José_7", "José_7")]
    [TestCase("さくら", "さくら")]
    [TestCase("12345678901234567", "1234567890123456")]
    [TestCase("<b>x</b>", "bxb")]
    [TestCase("a\nb", "ab")]
    [TestCase("   ", null)]
    [TestCase(null, null)]
    public void Nickname_IsCleaned(string? nickname, string? expected)
    {
        Assert.That(GameChecker.CleanNickname(nickname), Is.EqualTo(expected));
    }

    [TestCase("BR", "BR")]
    [TestCase("br", null)]
    [TestCase("BRA", null)]
    [TestCase("B1", null)]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void Country_IsACodeOrNothing(string? country, string? expected)
    {
        Submission submission = TestGames.Send(TestGames.Play()) with { Country = country };
        Assert.That(Check(submission, out Result? result), Is.EqualTo(Refusal.None));
        Assert.That(result!.Country, Is.EqualTo(expected));
        var leaderboard = new Leaderboard();
        leaderboard.Add(result);
        Assert.That(leaderboard.FewestClicks[0].Country, Is.EqualTo(expected));
    }

    // A person never does this. It shows how long one game may keep the server busy.
    [Test]
    public void LargestGame_IsFastToCheck()
    {
        SavedGame game = TestGames.Play(SkillLevel.Insane, pause: 0.26f, wastedClicks: MoveLog.MaximumMoves - 600);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.That(Check(TestGames.Send(game), out _), Is.EqualTo(Refusal.None));
        TestContext.Out.WriteLine($"{game.moves.Length} moves, {TestGames.ToText(game).Length} letters, {watch.ElapsedMilliseconds} ms");
        Assert.That(watch.Elapsed.TotalSeconds, Is.LessThan(5));
    }
}
