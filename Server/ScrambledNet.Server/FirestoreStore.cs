// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ScrambledNet.Core;

namespace ScrambledNet.Server;

/// <summary>
/// The ranking in Cloud Firestore, through its REST interface. It needs no library of Google.
/// </summary>
public sealed class FirestoreStore : IRankingStore
{
    const string GoogleAddress = "https://firestore.googleapis.com";

    // A game may have 256 KB, so a page of them stays far from the memory limit of the server.
    const int PageSize = 20;

    // The game reads this text with its own names, which begin with a small letter.
    static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { IncludeFields = true };

    readonly HttpClient http;
    readonly string root;          // The name of the database, which begins the name of every document.
    readonly string address;

    public FirestoreStore(HttpClient http, string project, string token, string address = GoogleAddress)
    {
        this.http = http;
        root = $"projects/{project}/databases/(default)/documents";
        this.address = $"{address}/v1/{root}";
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public long? FindSeed(int day)
    {
        return Find($"seeds/{day}") is JsonNode fields ? GetInteger(fields, "seed") : null;
    }

    public void AddSeed(int day, long seed) => TryCreate($"seeds/{day}", new() { ["seed"] = Integer(seed) });

    public IEnumerable<Submission> ReadQueue(int maximum)
    {
        JsonNode? last = null;
        for (int left = maximum; left > 0; left -= PageSize)
        {
            int size = Math.Min(left, PageSize);
            List<JsonNode> page = ReadPage(size, last);
            foreach (JsonNode document in page)
                yield return ToSubmission(document);
            if (page.Count < size)
                yield break;
            last = page[^1];
        }
    }

    public bool AddResult(Result result)
    {
        string path = $"results/{result.Day}-{(int)result.Level}-{result.Player}";
        var fields = new JsonObject
        {
            ["day"] = Integer(result.Day), ["level"] = Integer((int)result.Level),
            ["player"] = Text(result.Player), ["clicks"] = Integer(result.Clicks),
            ["time"] = new JsonObject { ["doubleValue"] = result.Time }, ["submission"] = Text(result.SubmissionKey)
        };
        return TryCreate(path, fields) || GetText(Find(path), "submission") == result.SubmissionKey;
    }

    public Leaderboard ReadLeaderboard(int day, SkillLevel level)
    {
        string? text = GetText(Find(GetLeaderboardPath(day, level)), "data");
        return text == null
            ? new Leaderboard { Day = day, Level = level }
            : JsonSerializer.Deserialize<Leaderboard>(text, Options)!;
    }

    public void WriteLeaderboard(Leaderboard leaderboard)
    {
        Commit(Set(GetLeaderboardPath(leaderboard.Day, leaderboard.Level),
            new() { ["data"] = Text(JsonSerializer.Serialize(leaderboard, Options)) }));
    }

    public void Remove(Submission submission) => Commit(Delete($"queue/{submission.Id}"));

    // Both or none.
    public void Refuse(Submission submission, Refusal reason)
    {
        Commit(Set($"refused/{submission.Id}", new()
        {
            ["reason"] = Text(reason.ToString()), ["receivedAt"] = Time(submission.ReceivedAt)
        }), Delete($"queue/{submission.Id}"));
    }

    public void CountFailure(Submission submission)
    {
        JsonObject write = Set($"queue/{submission.Id}", new() { ["failures"] = Integer(submission.Failures + 1) });
        write["updateMask"] = new JsonObject { ["fieldPaths"] = new JsonArray("failures") };
        Commit(write);
    }

    List<JsonNode> ReadPage(int size, JsonNode? last)
    {
        var query = new JsonObject
        {
            ["from"] = new JsonArray(new JsonObject { ["collectionId"] = "queue" }),
            ["orderBy"] = new JsonArray(Order("receivedAt"), Order("__name__")),
            ["limit"] = size
        };
        if (last != null)
        {
            query["startAt"] = new JsonObject
            {
                ["before"] = false,
                ["values"] = new JsonArray(last["fields"]!["receivedAt"]!.DeepClone(),
                    new JsonObject { ["referenceValue"] = last["name"]!.GetValue<string>() })
            };
        }
        using HttpResponseMessage response = Send(HttpMethod.Post, address + ":runQuery",
            new JsonObject { ["structuredQuery"] = query });
        response.EnsureSuccessStatusCode();
        return Parse(response).AsArray().Select(item => item!["document"]).OfType<JsonNode>().ToList();
    }

    static Submission ToSubmission(JsonNode document)
    {
        JsonNode fields = document["fields"]!;
        string id = document["name"]!.GetValue<string>().Split('/')[^1];
        string time = fields["receivedAt"]!["timestampValue"]!.GetValue<string>();
        return new Submission(id, GetText(fields, "player") ?? "", GetText(fields, "nickname"),
            DateTime.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal),
            GetText(fields, "game") ?? "", (int)(GetInteger(fields, "failures") ?? 0), GetText(fields, "country"));
    }

    // Null means that the document does not exist.
    JsonNode? Find(string path)
    {
        using HttpResponseMessage response = Send(HttpMethod.Get, $"{address}/{path}", null);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return Parse(response)["fields"] ?? new JsonObject();
    }

    // False if the document already exists.
    bool TryCreate(string path, JsonObject fields)
    {
        JsonObject write = Set(path, fields);
        write["currentDocument"] = new JsonObject { ["exists"] = false };
        using HttpResponseMessage response = SendCommit(write);
        if (response.StatusCode == HttpStatusCode.Conflict)
            return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    void Commit(params JsonNode[] writes)
    {
        using HttpResponseMessage response = SendCommit(writes);
        response.EnsureSuccessStatusCode();
    }

    HttpResponseMessage SendCommit(params JsonNode[] writes)
    {
        return Send(HttpMethod.Post, address + ":commit", new JsonObject { ["writes"] = new JsonArray(writes) });
    }

    HttpResponseMessage Send(HttpMethod method, string uri, JsonNode? body)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body != null)
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        return http.Send(request);
    }

    static JsonNode Parse(HttpResponseMessage response) => JsonNode.Parse(response.Content.ReadAsStream())!;

    static string GetLeaderboardPath(int day, SkillLevel level) => $"leaderboards/{day}-{(int)level}";

    JsonObject Set(string path, JsonObject fields)
    {
        return new() { ["update"] = new JsonObject { ["name"] = $"{root}/{path}", ["fields"] = fields } };
    }

    JsonObject Delete(string path) => new() { ["delete"] = $"{root}/{path}" };

    static JsonObject Order(string field)
    {
        return new() { ["field"] = new JsonObject { ["fieldPath"] = field }, ["direction"] = "ASCENDING" };
    }

    static JsonObject Text(string value) => new() { ["stringValue"] = value };

    static JsonObject Integer(long value) => new() { ["integerValue"] = value.ToString(CultureInfo.InvariantCulture) };

    static JsonObject Time(DateTime value) => new() { ["timestampValue"] = value.ToString("O", CultureInfo.InvariantCulture) };

    static string? GetText(JsonNode? fields, string name) => fields?[name]?["stringValue"]?.GetValue<string>();

    static long? GetInteger(JsonNode? fields, string name)
    {
        return fields?[name]?["integerValue"] is JsonNode value
            ? long.Parse(value.GetValue<string>(), CultureInfo.InvariantCulture) : null;
    }
}
