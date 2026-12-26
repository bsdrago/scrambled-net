// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Text.Json;
using ScrambledNet.Core;

namespace ScrambledNet.Server;

/// <summary>
/// Decides if a game is good, from the cheapest question to the most expensive one.
/// It proves that the game is possible, and not that a person played it.
/// </summary>
public static class GameChecker
{
    public const int LongestText = 256 * 1024;

    // A game may arrive a little after its day, because the connection failed or was slow.
    public static readonly TimeSpan Delay = TimeSpan.FromHours(1);

    // Nobody keeps this pace for a whole game.
    const float MovesPerSecond = 10f;

    static readonly NicknameFilter Filter = LoadFilter();

    static readonly JsonSerializerOptions Options = new() { IncludeFields = true, MaxDepth = 4 };

    public static Refusal Check(Submission submission, Func<int, long?> findSeed, out Result? result)
    {
        result = null;
        if (!IsPlayer(submission.Player))
            return Refusal.BadPlayer;
        if (submission.Game.Length > LongestText)
            return Refusal.TooLarge;

        SavedGame? game = Read(submission.Game);
        if (game == null || !game.IsValid || !game.HasMoves)
            return Refusal.Unreadable;
        if (!IsOnTime(game.day, submission.ReceivedAt) || findSeed(game.day) is not long seed)
            return Refusal.WrongDay;
        if (!DailyChallenge.HasTrueBoard(game, seed))
            return Refusal.WrongBoard;

        // Before playing: a false time must not make the server work.
        double seconds = 0;
        foreach (int time in game.times)
            seconds += time / 1000.0;
        if (seconds > (submission.ReceivedAt - GetStart(game.day)).TotalSeconds)
            return Refusal.LongerThanTheDay;

        GameReplay? replay = GameReplay.Run(game);
        if (replay == null)
            return Refusal.ImpossibleMoves;
        if (!replay.IsSolved)
            return Refusal.NotSolved;
        if (game.moves.Length > replay.Time * MovesPerSecond)
            return Refusal.TooFast;

        result = new Result(game.day, (SkillLevel)game.level, submission.Player,
            CleanNickname(submission.Nickname), replay.Clicks, replay.Time, submission.Key,
            CleanCountry(submission.Country));
        return Refusal.None;
    }

    // It becomes part of file names and addresses.
    public static bool IsPlayer(string? player)
    {
        return player is { Length: > 0 and <= 128 }
            && player.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is '-' or '_');
    }

    // Null means that the player has no name in the ranking. The game is still good.
    public static string? CleanNickname(string? nickname)
    {
        string clean = Nickname.Clean(nickname ?? "");
        return clean == "" || Filter.IsOffensive(clean) ? null : clean;
    }

    // The two letters of ISO 3166, such as BR. The game writes the name in the language of who reads.
    public static string? CleanCountry(string? country)
    {
        return country is { Length: 2 } && country.All(char.IsAsciiLetterUpper) ? country : null;
    }

    static NicknameFilter LoadFilter()
    {
        using Stream stream = typeof(GameChecker).Assembly.GetManifestResourceStream("BlockedWords.txt")!;
        using var reader = new StreamReader(stream);
        return new NicknameFilter(reader.ReadToEnd());
    }

    static SavedGame? Read(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<SavedGame>(text, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static bool IsOnTime(int day, DateTime receivedAt)
    {
        return DailyChallenge.IsDay(day) && receivedAt >= GetStart(day)
            && receivedAt < GetStart(day).AddDays(1) + Delay;
    }

    static DateTime GetStart(int day)
    {
        return new DateTime(day / 10000, day / 100 % 100, day % 100, 0, 0, 0, DateTimeKind.Utc);
    }
}
