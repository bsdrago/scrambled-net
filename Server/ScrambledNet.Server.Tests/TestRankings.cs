// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using NUnit.Framework;
using ScrambledNet.Core;

namespace ScrambledNet.Server.Tests;

interface ITestRanking : IDisposable
{
    IRankingStore Store { get; }

    void Send(Submission submission);

    void SendReport(string reporter, string player, string board);

    void AskForRemoval(string player);

    // What a person does in the database, after reading the reports.
    void HideNames(string player);

    // Null means that this one was not refused.
    string? FindRefusal(string id);
}

sealed class FolderRanking : ITestRanking
{
    readonly string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "ranking-" + Guid.NewGuid().ToString("N"));
    readonly FileStore store;

    public FolderRanking() => store = new FileStore(folder);

    public IRankingStore Store => store;

    public void Send(Submission submission) => store.Send(submission);

    public void SendReport(string reporter, string player, string board)
    {
        string[] parts = board.Split('-');
        store.Send(new Report($"{reporter}-{player}", player, int.Parse(parts[0]), (SkillLevel)int.Parse(parts[1])));
    }

    public void AskForRemoval(string player) => store.AskForRemoval(player);

    public void HideNames(string player) => store.Decide(player);

    public string? FindRefusal(string id)
    {
        string path = Path.Combine(folder, "refused", id + ".json");
        return File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path))!["Reason"]!.GetValue<string>() : null;
    }

    public void Dispose() => Directory.Delete(folder, true);
}

/// <summary>
/// The emulator of Firestore. Its command sets the address, and without it these tests are skipped.
/// </summary>
sealed class EmulatorRanking : ITestRanking
{
    const string Project = "demo-scrambled-net";
    const string Documents = $"projects/{Project}/databases/(default)/documents";

    readonly HttpClient http = new();
    readonly string address;

    public EmulatorRanking()
    {
        string? host = Environment.GetEnvironmentVariable("FIRESTORE_EMULATOR_HOST");
        if (string.IsNullOrEmpty(host))
            Assert.Ignore("The emulator of Firestore is not running.");
        address = $"http://{host}";
        http.DeleteAsync($"{address}/emulator/v1/{Documents}").Result.EnsureSuccessStatusCode();
        Store = new FirestoreStore(http, Project, "owner", address);
    }

    public IRankingStore Store { get; } = null!;

    public void Send(Submission submission)
    {
        JsonObject write = CreateWrite(submission);
        write["update"]!["fields"]!["receivedAt"] = new JsonObject { ["timestampValue"] = submission.ReceivedAt.ToString("O") };
        Commit(write, "owner").EnsureSuccessStatusCode();
    }

    public void SendReport(string reporter, string player, string board)
    {
        SendAsPlayer($"reports/{reporter}-{player}", new() { ["player"] = Text(player), ["board"] = Text(board) },
            reporter).EnsureSuccessStatusCode();
    }

    public void AskForRemoval(string player)
    {
        SendAsPlayer($"removals/{player}", [], player).EnsureSuccessStatusCode();
    }

    public void HideNames(string player)
    {
        Commit(new JsonObject
        {
            ["update"] = new JsonObject
            {
                ["name"] = $"{Documents}/reviews/{player}",
                ["fields"] = new JsonObject { ["hide"] = new JsonObject { ["booleanValue"] = true } }
            },
            ["updateMask"] = new JsonObject { ["fieldPaths"] = new JsonArray("hide") }
        }, "owner").EnsureSuccessStatusCode();
    }

    public HttpResponseMessage SendAsPlayer(string path, JsonObject fields, string user)
    {
        return Commit(new JsonObject
        {
            ["update"] = new JsonObject { ["name"] = $"{Documents}/{path}", ["fields"] = fields },
            ["updateTransforms"] = new JsonArray(new JsonObject
            {
                ["fieldPath"] = "receivedAt", ["setToServerValue"] = "REQUEST_TIME"
            })
        }, CreateToken(user));
    }

    // Every document that still has something of this player, for the server and for all.
    public string[] FindTraces(string player)
    {
        return new[] { "queue", "refused", "results", "leaderboards", "reports", "reviews", "removals" }
            .Where(collection =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{address}/v1/{Documents}/{collection}?pageSize=300");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "owner");
                using HttpResponseMessage response = http.Send(request);
                return new StreamReader(response.Content.ReadAsStream()).ReadToEnd().Contains(player);
            }).ToArray();
    }

    static JsonObject Text(string value) => new() { ["stringValue"] = value };

    // Exactly what the game will do: the rules apply, and the clock is the one of the database.
    public HttpResponseMessage SendAsPlayer(Submission submission, string user)
    {
        JsonObject write = CreateWrite(submission);
        write["currentDocument"] = new JsonObject { ["exists"] = false };
        write["updateTransforms"] = new JsonArray(new JsonObject
        {
            ["fieldPath"] = "receivedAt", ["setToServerValue"] = "REQUEST_TIME"
        });
        return Commit(write, CreateToken(user));
    }

    public HttpResponseMessage ReadAsPlayer(string path, string user)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{address}/v1/{Documents}/{path}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(user));
        return http.Send(request);
    }

    public string? FindRefusal(string id)
    {
        HttpResponseMessage response = http.GetAsync($"{address}/v1/{Documents}/refused/{id}").Result;
        return response.IsSuccessStatusCode
            ? JsonNode.Parse(response.Content.ReadAsStream())!["fields"]!["reason"]!["stringValue"]!.GetValue<string>() : null;
    }

    public void Dispose() => http.Dispose();

    HttpResponseMessage Commit(JsonObject write, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{address}/v1/{Documents}:commit");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new JsonObject { ["writes"] = new JsonArray(write) });
        request.Content.LoadIntoBufferAsync().Wait();
        return http.Send(request);
    }

    static JsonObject CreateWrite(Submission submission)
    {
        var fields = new JsonObject();
        void Add(string name, string? value)
        {
            if (value != null)
                fields[name] = new JsonObject { ["stringValue"] = value };
        }
        Add("player", submission.Player);
        Add("nickname", submission.Nickname);
        Add("country", submission.Country);
        Add("game", submission.Game);
        return new() { ["update"] = new JsonObject { ["name"] = $"{Documents}/queue/{submission.Id}", ["fields"] = fields } };
    }

    // The emulator does not check signatures.
    static string CreateToken(string user)
    {
        static string Encode(object data)
        {
            return Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(data)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return Encode(new { alg = "none", typ = "JWT" }) + "." + Encode(new
        {
            iss = "https://securetoken.google.com/" + Project, aud = Project, sub = user, user_id = user,
            auth_time = now, iat = now, exp = now + 3600
        }) + ".";
    }
}
