// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using ScrambledNet.Core;

namespace ScrambledNet.Server;

/// <summary>
/// The ranking in a folder, for tests on any computer.
/// </summary>
public sealed class FileStore : IRankingStore
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, IncludeFields = true };

    readonly string root;

    public FileStore(string root)
    {
        this.root = root;
        foreach (string folder in new[] { "seeds", "queue", "refused", "results", "leaderboards", "reports", "reviews", "removals" })
            Directory.CreateDirectory(Path.Combine(root, folder));
    }

    public long? FindSeed(int day)
    {
        string path = GetPath("seeds", $"{day}.json");
        return File.Exists(path) ? Read<long>(path) : null;
    }

    public void AddSeed(int day, long seed) => TryCreate(GetPath("seeds", $"{day}.json"), seed);

    // What the game will do through the internet.
    public void Send(Submission submission) => Write(GetQueuePath(submission), submission);

    public IEnumerable<Submission> ReadQueue(int maximum)
    {
        return Directory.GetFiles(GetPath("queue"), "*.json")
            .Select(Read<Submission>)
            .OrderBy(submission => submission.ReceivedAt)
            .ThenBy(submission => submission.Id, StringComparer.Ordinal)
            .Take(maximum)
            .ToList();
    }

    public bool AddResult(Result result)
    {
        string path = GetPath("results", $"{result.Day}-{(int)result.Level}-{result.Player}.json");
        return TryCreate(path, result) || Read<Result>(path).SubmissionKey == result.SubmissionKey;
    }

    public Leaderboard ReadLeaderboard(int day, SkillLevel level)
    {
        string path = GetLeaderboardPath(day, level);
        return File.Exists(path) ? Read<Leaderboard>(path) : new Leaderboard { Day = day, Level = level };
    }

    public void WriteLeaderboard(Leaderboard leaderboard)
    {
        Write(GetLeaderboardPath(leaderboard.Day, leaderboard.Level), leaderboard);
    }

    public void Remove(Submission submission) => File.Delete(GetQueuePath(submission));

    public void Refuse(Submission submission, Refusal reason)
    {
        Write(GetPath("refused", submission.Id + ".json"), new
        {
            submission.Id, submission.Player, submission.ReceivedAt, Reason = reason.ToString()
        });
        Remove(submission);
    }

    public void CountFailure(Submission submission)
    {
        Write(GetQueuePath(submission), submission with { Failures = submission.Failures + 1 });
    }

    public void Send(Report report) => Write(GetPath("reports", report.Id + ".json"), report);

    public void AskForRemoval(string player) => Write(GetPath("removals", player + ".json"), player);

    public void Decide(string player) => Write(GetReviewPath(player), FindReview(player)! with { Hide = true });

    public IEnumerable<Report> ReadReports(int maximum) => ReadAll<Report>("reports").Take(maximum).ToList();

    public void CloseReport(Report report, Review? review)
    {
        if (review != null)
            Write(GetReviewPath(review.Player), review);
        File.Delete(GetPath("reports", report.Id + ".json"));
    }

    public Review? FindReview(string player)
    {
        return File.Exists(GetReviewPath(player)) ? Read<Review>(GetReviewPath(player)) : null;
    }

    public IEnumerable<Review> ReadDecisions(int maximum)
    {
        return ReadAll<Review>("reviews").Where(review => review.Hide && !review.IsHidden).Take(maximum).ToList();
    }

    public void MarkHidden(Review review) => Write(GetReviewPath(review.Player), review with { IsHidden = true });

    public IEnumerable<string> ReadRemovals(int maximum) => ReadAll<string>("removals").Take(maximum).ToList();

    public IReadOnlyList<Result> FindResults(string player)
    {
        return ReadAll<Result>("results").Where(result => result.Player == player).ToList();
    }

    public void RemoveResult(Result result)
    {
        File.Delete(GetPath("results", $"{result.Day}-{(int)result.Level}-{result.Player}.json"));
    }

    public void RemovePlayer(string player)
    {
        foreach (string folder in new[] { "queue", "refused", "reports" })
        {
            foreach (string path in Directory.GetFiles(GetPath(folder), player + "-*.json"))
                File.Delete(path);
        }
        File.Delete(GetReviewPath(player));
        File.Delete(GetPath("removals", player + ".json"));
    }

    public int RemoveOld(int day, int maximum)
    {
        // The names of these begin with the day.
        IEnumerable<string> old = new[] { "results", "leaderboards" }
            .SelectMany(folder => Directory.GetFiles(GetPath(folder), "*.json"))
            .Where(path => int.Parse(Path.GetFileName(path).Split('-')[0], CultureInfo.InvariantCulture) < day)
            .Concat(Directory.GetFiles(GetPath("refused"), "*.json")
                .Where(path => DailyChallenge.GetDay(Read<JsonNode>(path)["ReceivedAt"]!.GetValue<DateTime>()) < day));
        List<string> paths = old.Take(maximum).ToList();
        paths.ForEach(File.Delete);
        return paths.Count;
    }

    IEnumerable<T> ReadAll<T>(string folder)
    {
        return Directory.GetFiles(GetPath(folder), "*.json").Order(StringComparer.Ordinal).Select(Read<T>);
    }

    string GetReviewPath(string player) => GetPath("reviews", player + ".json");

    string GetPath(params string[] parts) => Path.Combine([root, .. parts]);

    string GetQueuePath(Submission submission) => GetPath("queue", submission.Id + ".json");

    string GetLeaderboardPath(int day, SkillLevel level)
    {
        return GetPath("leaderboards", $"{day}-{(int)level}.json");
    }

    static T Read<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)!;

    // Through another file, so that nobody ever reads half of it.
    static void Write<T>(string path, T data)
    {
        File.WriteAllText(path + ".new", JsonSerializer.Serialize(data, Options));
        File.Move(path + ".new", path, true);
    }

    static bool TryCreate<T>(string path, T data)
    {
        if (File.Exists(path))
            return false;
        Write(path, data);
        return true;
    }
}
