// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using ScrambledNet.Core;

namespace ScrambledNet.Server;

public sealed record LeaderboardEntry(string Player, string? Nickname, string? Country, int Clicks, float Time);

/// <summary>
/// The best players of one board of the day, in two lists, like the two records of the game,
/// and the place of everyone else. The game downloads it whole, so it stays small.
/// </summary>
public sealed class Leaderboard
{
    public const int Length = 100;

    public int Day { get; init; }
    public SkillLevel Level { get; init; }
    public List<LeaderboardEntry> FewestClicks { get; init; } = [];
    public List<LeaderboardEntry> ShortestTime { get; init; } = [];

    public PlaceCounts ClickPlaces { get; init; } = new();
    public PlaceCounts TimePlaces { get; init; } = new();
    public string? LastSubmission { get; set; }

    // Adding the last result again changes nothing. A stopped visit repeats only that one.
    public void Add(Result result)
    {
        if (result.SubmissionKey == LastSubmission)
            return;
        LastSubmission = result.SubmissionKey;
        ClickPlaces.Add(result.Clicks);
        TimePlaces.Add(PlaceCounts.GetTimeStep(result.Time));

        var entry = new LeaderboardEntry(result.Player, result.Nickname, result.Country, result.Clicks, result.Time);
        Add(FewestClicks, entry, (a, b) => (a.Clicks, a.Time).CompareTo((b.Clicks, b.Time)));
        Add(ShortestTime, entry, (a, b) => (a.Time, a.Clicks).CompareTo((b.Time, b.Clicks)));
    }

    static void Add(List<LeaderboardEntry> list, LeaderboardEntry entry, Comparison<LeaderboardEntry> compare)
    {
        if (list.Exists(other => other.Player == entry.Player))
            return;

        // After the equal ones: who arrived first stays ahead.
        int place = list.FindIndex(other => compare(entry, other) < 0);
        list.Insert(place < 0 ? list.Count : place, entry);
        if (list.Count > Length)
            list.RemoveAt(Length);
    }
}
