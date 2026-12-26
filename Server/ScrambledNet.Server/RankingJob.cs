// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Security.Cryptography;
using ScrambledNet.Core;

namespace ScrambledNet.Server;

public sealed record JobReport(int Accepted, int Refused, int Failed);

/// <summary>
/// One visit to the ranking: publishes the seed of the day, checks what arrived, and leaves.
/// </summary>
public sealed class RankingJob(IRankingStore store, TimeProvider clock, Action<string> log)
{
    public const int BatchSize = 200;
    public const int MaximumFailures = 3;

    // The server stops the program after two minutes. What is left waits for the next visit.
    static readonly TimeSpan Budget = TimeSpan.FromSeconds(90);

    readonly Dictionary<int, long?> seeds = [];

    public JobReport Run()
    {
        long start = clock.GetTimestamp();
        PublishSeed();

        int accepted = 0, refused = 0, failed = 0;
        foreach (Submission submission in store.ReadQueue(BatchSize))
        {
            if (clock.GetElapsedTime(start) > Budget)
                break;

            Refusal reason;
            Result? result;
            try
            {
                reason = GameChecker.Check(submission, FindSeed, out result);
            }
            catch (Exception exception)
            {
                // One bad game must not stop the others, nor come back forever.
                log($"Failure in {submission.Id}: {exception.GetType().Name}");
                failed++;
                if (submission.Failures + 1 >= MaximumFailures)
                    store.Refuse(submission, Refusal.FailedTooOften);
                else
                    store.CountFailure(submission);
                continue;
            }

            if (result != null && !store.AddResult(result))
                reason = Refusal.NotTheFirst;
            if (reason != Refusal.None)
            {
                store.Refuse(submission, reason);
                refused++;
                continue;
            }

            Publish(result!);
            store.Remove(submission);     // The last step: until here, the next visit would repeat all.
            accepted++;
        }
        return new JobReport(accepted, refused, failed);
    }

    // The seed does not exist before its day, so nobody can see it or practice.
    void PublishSeed()
    {
        int today = DailyChallenge.GetDay(clock.GetUtcNow().UtcDateTime);
        if (store.FindSeed(today) == null)
            store.AddSeed(today, BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)) & long.MaxValue);
    }

    long? FindSeed(int day)
    {
        if (!seeds.TryGetValue(day, out long? seed))
            seeds[day] = seed = store.FindSeed(day);
        return seed;
    }

    void Publish(Result result)
    {
        Leaderboard leaderboard = store.ReadLeaderboard(result.Day, result.Level);
        leaderboard.Add(result);
        store.WriteLeaderboard(leaderboard);
    }
}
