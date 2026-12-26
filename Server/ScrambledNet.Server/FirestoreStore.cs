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
            List<JsonNode> page = ReadPage("queue", size, last);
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

    public IEnumerable<Report> ReadReports(int maximum)
    {
        return ReadPage("reports", maximum, null).Select(document =>
        {
            string[] board = GetText(document["fields"], "board")!.Split('-');
            return new Report(GetId(document), GetText(document["fields"], "player")!,
                int.Parse(board[0], CultureInfo.InvariantCulture), (SkillLevel)int.Parse(board[1], CultureInfo.InvariantCulture));
        });
    }

    // The person who decides may be changing the review now, so only the new numbers are written.
    public void CloseReport(Report report, Review? review)
    {
        var writes = new List<JsonNode> { Delete($"reports/{report.Id}") };
        if (review != null)
        {
            var fields = new JsonObject { ["nickname"] = Text(review.Nickname), ["reports"] = Integer(review.Reports) };
            bool isNew = review.Reports == 1;
            if (isNew)
            {
                fields["hide"] = Boolean(false);
                fields["isHidden"] = Boolean(false);
            }
            JsonObject write = Set($"reviews/{review.Player}", fields);
            if (!isNew)
                write["updateMask"] = new JsonObject { ["fieldPaths"] = new JsonArray("nickname", "reports") };
            writes.Add(write);
        }
        Commit([.. writes]);
    }

    public Review? FindReview(string player)
    {
        return Find($"reviews/{player}") is JsonNode fields ? ToReview(player, fields) : null;
    }

    public IEnumerable<Review> ReadDecisions(int maximum)
    {
        return Query("reviews", maximum, Equal("hide", Boolean(true)), Equal("isHidden", Boolean(false)))
            .Select(document => ToReview(GetId(document), document["fields"]!));
    }

    public void MarkHidden(Review review)
    {
        JsonObject write = Set($"reviews/{review.Player}", new() { ["isHidden"] = Boolean(true) });
        write["updateMask"] = new JsonObject { ["fieldPaths"] = new JsonArray("isHidden") };
        Commit(write);
    }

    public IEnumerable<string> ReadRemovals(int maximum) => ReadPage("removals", maximum, null).Select(GetId);

    public IReadOnlyList<Result> FindResults(string player)
    {
        return Query("results", null, Equal("player", Text(player))).Select(document =>
        {
            JsonNode fields = document["fields"]!;
            float time = (float)fields["time"]!["doubleValue"]!.GetValue<double>();
            return new Result((int)GetInteger(fields, "day")!, (SkillLevel)(int)GetInteger(fields, "level")!, player,
                null, (int)GetInteger(fields, "clicks")!, time, GetText(fields, "submission")!);
        }).ToList();
    }

    public void RemoveResult(Result result)
    {
        Commit(Delete($"results/{result.Day}-{(int)result.Level}-{result.Player}"));
    }

    public void RemovePlayer(string player)
    {
        foreach (string collection in new[] { "queue", "refused", "reports" })
        {
            // Every name that begins with the player and a hyphen. The dot comes right after it.
            foreach (JsonNode document in Query(collection, null,
                Compare("__name__", "GREATER_THAN", Reference($"{collection}/{player}-")),
                Compare("__name__", "LESS_THAN", Reference($"{collection}/{player}."))))
                Commit(Delete($"{collection}/{GetId(document)}"));
        }
        Commit(Delete($"reviews/{player}"), Delete($"removals/{player}"));
    }

    public int RemoveOld(int day, int maximum)
    {
        DateTime start = DateTime.ParseExact(day.ToString(CultureInfo.InvariantCulture), "yyyyMMdd",
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        int count = 0;
        foreach (string collection in new[] { "results", "leaderboards", "refused" })
        {
            if (count == maximum)
                break;

            // The names of the first two begin with the day.
            JsonObject isOld = collection == "refused"
                ? Compare("receivedAt", "LESS_THAN", Time(start))
                : Compare("__name__", "LESS_THAN", Reference($"{collection}/{day}"));
            JsonNode[] writes = Query(collection, maximum - count, isOld)
                .Select(document => (JsonNode)Delete($"{collection}/{GetId(document)}")).ToArray();
            if (writes.Length > 0)
                Commit(writes);
            count += writes.Length;
        }
        return count;
    }

    static Review ToReview(string player, JsonNode fields)
    {
        return new Review(player, GetText(fields, "nickname") ?? "", (int)(GetInteger(fields, "reports") ?? 0),
            GetBoolean(fields, "hide"), GetBoolean(fields, "isHidden"));
    }

    List<JsonNode> Query(string collection, int? maximum, params JsonNode[] filters)
    {
        var query = new JsonObject
        {
            ["from"] = new JsonArray(new JsonObject { ["collectionId"] = collection }),
            ["where"] = new JsonObject
            {
                ["compositeFilter"] = new JsonObject { ["op"] = "AND", ["filters"] = new JsonArray(filters) }
            }
        };
        if (maximum != null)
            query["limit"] = maximum;
        return Run(query);
    }

    List<JsonNode> Run(JsonObject query)
    {
        using HttpResponseMessage response = Send(HttpMethod.Post, address + ":runQuery",
            new JsonObject { ["structuredQuery"] = query });
        response.EnsureSuccessStatusCode();
        return Parse(response).AsArray().Select(item => item!["document"]).OfType<JsonNode>().ToList();
    }

    List<JsonNode> ReadPage(string collection, int size, JsonNode? last)
    {
        var query = new JsonObject
        {
            ["from"] = new JsonArray(new JsonObject { ["collectionId"] = collection }),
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
        return Run(query);
    }

    static Submission ToSubmission(JsonNode document)
    {
        JsonNode fields = document["fields"]!;
        string time = fields["receivedAt"]!["timestampValue"]!.GetValue<string>();
        return new Submission(GetId(document), GetText(fields, "player") ?? "", GetText(fields, "nickname"),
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

    static string GetId(JsonNode document) => document["name"]!.GetValue<string>().Split('/')[^1];

    static JsonObject Equal(string field, JsonObject value) => Compare(field, "EQUAL", value);

    static JsonObject Compare(string field, string comparison, JsonObject value)
    {
        return new()
        {
            ["fieldFilter"] = new JsonObject
            {
                ["field"] = new JsonObject { ["fieldPath"] = field }, ["op"] = comparison, ["value"] = value
            }
        };
    }

    JsonObject Reference(string path) => new() { ["referenceValue"] = $"{root}/{path}" };

    static JsonObject Boolean(bool value) => new() { ["booleanValue"] = value };

    static bool GetBoolean(JsonNode fields, string name) => fields[name]?["booleanValue"]?.GetValue<bool>() ?? false;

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
