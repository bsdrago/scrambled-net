// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Security.Cryptography;
using System.Text;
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
    public string? LastRemoval { get; set; }     // Without the name of the player, who asked to be forgotten.

    // Adding the last result again changes nothing. A stopped visit repeats only that one.
    public void Add(Result result)
    {
        if (result.SubmissionKey == LastSubmission)
            return;
        LastSubmission = result.SubmissionKey;
        bool isComplete = FewestClicks.Count == ClickPlaces.Total;
        ClickPlaces.Add(result.Clicks);
        TimePlaces.Add(PlaceCounts.GetTimeStep(result.Time));

        var entry = new LeaderboardEntry(result.Player, result.Nickname, result.Country, result.Clicks, result.Time);
        Add(FewestClicks, entry, isComplete, (a, b) => (a.Clicks, a.Time).CompareTo((b.Clicks, b.Time)));
        Add(ShortestTime, entry, isComplete, (a, b) => (a.Time, a.Clicks).CompareTo((b.Time, b.Clicks)));
    }

    // Removing the last one again changes nothing, like adding it.
    public void Remove(Result result)
    {
        string removal = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(result.SubmissionKey)));
        if (removal == LastRemoval)
            return;
        LastRemoval = removal;
        if (LastSubmission == result.SubmissionKey)
            LastSubmission = null;
        ClickPlaces.Remove(result.Clicks);
        TimePlaces.Remove(PlaceCounts.GetTimeStep(result.Time));
        FewestClicks.RemoveAll(entry => entry.Player == result.Player);
        ShortestTime.RemoveAll(entry => entry.Player == result.Player);
    }

    // The result stays, with "Player" and a number.
    public void HideName(string player)
    {
        foreach (List<LeaderboardEntry> list in new[] { FewestClicks, ShortestTime })
        {
            int index = list.FindIndex(entry => entry.Player == player);
            if (index >= 0)
                list[index] = list[index] with { Nickname = null };
        }
    }

    public string? FindName(string player)
    {
        return FewestClicks.Concat(ShortestTime).FirstOrDefault(entry => entry.Player == player)?.Nickname;
    }

    static void Add(List<LeaderboardEntry> list, LeaderboardEntry entry, bool isComplete,
        Comparison<LeaderboardEntry> compare)
    {
        if (list.Exists(other => other.Player == entry.Player))
            return;

        // After the equal ones: who arrived first stays ahead.
        int place = list.FindIndex(other => compare(entry, other) < 0);
        // When somebody left a full list, the ones who were out of it may be better than this one.
        if (place < 0 && !isComplete)
            return;
        list.Insert(place < 0 ? list.Count : place, entry);
        if (list.Count > Length)
            list.RemoveAt(Length);
    }
}
