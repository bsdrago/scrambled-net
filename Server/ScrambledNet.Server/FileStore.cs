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
/// The ranking in a folder, for tests on any computer.
/// </summary>
public sealed class FileStore : IRankingStore
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, IncludeFields = true };

    readonly string root;

    public FileStore(string root)
    {
        this.root = root;
        foreach (string folder in new[] { "seeds", "queue", "refused", "results", "leaderboards" })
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
