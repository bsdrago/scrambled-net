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

/// <summary>
/// Where the ranking lives. The program may stop at any point and begin again,
/// so every action can be repeated without harm.
/// </summary>
public interface IRankingStore
{
    long? FindSeed(int day);

    // Does nothing if the day already has a seed.
    void AddSeed(int day, long seed);

    // The oldest ones first. They may come little by little, because together they can be large.
    IEnumerable<Submission> ReadQueue(int maximum);

    // False if this player already has a result from another submission.
    bool AddResult(Result result);

    Leaderboard ReadLeaderboard(int day, SkillLevel level);

    void WriteLeaderboard(Leaderboard leaderboard);

    void Remove(Submission submission);

    void Refuse(Submission submission, Refusal reason);

    // The submission stays in the queue, with one more failure.
    void CountFailure(Submission submission);
}
