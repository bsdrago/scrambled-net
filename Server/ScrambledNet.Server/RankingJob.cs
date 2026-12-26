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

public sealed record JobReport(int Accepted, int Refused, int Failed, int Reported = 0, int Hidden = 0, int Removed = 0,
    int Expired = 0);

/// <summary>
/// One visit to the ranking: publishes the seed of the day, checks what arrived, takes care of the
/// reports and of who wants to leave, and ends.
/// </summary>
public sealed class RankingJob(IRankingStore store, TimeProvider clock, Action<string> log)
{
    public const int BatchSize = 200;
    public const int MaximumFailures = 3;
    public const int MonthsKept = 12;     // The privacy policy promises this.

    // The server stops the program after two minutes. What is left waits for the next visit.
    static readonly TimeSpan Budget = TimeSpan.FromSeconds(90);

    readonly Dictionary<int, long?> seeds = [];
    long start;

    public JobReport Run()
    {
        start = clock.GetTimestamp();
        bool isNewDay = PublishSeed();

        int accepted = 0, refused = 0, failed = 0;
        foreach (Submission submission in store.ReadQueue(BatchSize))
        {
            if (IsLate)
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

        // After the queue: a game that a stopped visit left half done is complete by now.
        return new JobReport(accepted, refused, failed, ReviewReports(), HideNames(), RemovePlayers(),
            isNewDay ? RemoveOld() : 0);
    }

    bool IsLate => clock.GetElapsedTime(start) > Budget;

    int ReviewReports()
    {
        int count = 0;
        foreach (Report report in store.ReadReports(BatchSize))
        {
            if (IsLate)
                break;

            // The name comes from the leaderboard, because a report can say anything.
            string? name = store.ReadLeaderboard(report.Day, report.Level).FindName(report.Player);
            Review? review = null;
            if (name != null)
            {
                review = store.FindReview(report.Player) ?? new Review(report.Player, name, 0);
                review = review with { Nickname = name, Reports = review.Reports + 1 };
                count++;
            }
            store.CloseReport(report, review);
        }
        return count;
    }

    int HideNames()
    {
        int count = 0;
        foreach (Review review in store.ReadDecisions(BatchSize))
        {
            foreach (Result result in store.FindResults(review.Player))
            {
                if (IsLate)
                    return count;
                Change(result, leaderboard => leaderboard.HideName(review.Player));
            }
            store.MarkHidden(review);
            count++;
        }
        return count;
    }

    int RemovePlayers()
    {
        int count = 0;
        foreach (string player in store.ReadRemovals(BatchSize))
        {
            foreach (Result result in store.FindResults(player))
            {
                if (IsLate)
                    return count;
                Change(result, leaderboard => leaderboard.Remove(result));
                store.RemoveResult(result);
            }
            store.RemovePlayer(player);
            count++;
        }
        return count;
    }

    // Only once a day, to spare the free quota. What is left waits for the next day.
    int RemoveOld()
    {
        int first = DailyChallenge.GetDay(clock.GetUtcNow().UtcDateTime.AddMonths(-MonthsKept));
        int count = 0;
        while (!IsLate)
        {
            int removed = store.RemoveOld(first, BatchSize);
            count += removed;
            if (removed < BatchSize)
                break;
        }
        return count;
    }

    // The seed does not exist before its day, so nobody can see it or practice.
    // True for the first visit of the day.
    bool PublishSeed()
    {
        int today = DailyChallenge.GetDay(clock.GetUtcNow().UtcDateTime);
        if (store.FindSeed(today) != null)
            return false;
        store.AddSeed(today, BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)) & long.MaxValue);
        return true;
    }

    long? FindSeed(int day)
    {
        if (!seeds.TryGetValue(day, out long? seed))
            seeds[day] = seed = store.FindSeed(day);
        return seed;
    }

    void Publish(Result result)
    {
        if (result.Nickname != null && store.FindReview(result.Player) is { Hide: true })
            result = result with { Nickname = null };
        Change(result, leaderboard => leaderboard.Add(result));
    }

    void Change(Result result, Action<Leaderboard> change)
    {
        Leaderboard leaderboard = store.ReadLeaderboard(result.Day, result.Level);
        change(leaderboard);
        store.WriteLeaderboard(leaderboard);
    }
}
