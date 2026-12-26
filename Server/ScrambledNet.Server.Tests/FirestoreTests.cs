// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NUnit.Framework;
using ScrambledNet.Core;

namespace ScrambledNet.Server.Tests;

public class FirestoreTests
{
    // From the phone of a player to the leaderboard, through the real rules.
    [Test]
    public void GameOfAPlayer_MakesTheWholeWay()
    {
        using var ranking = new EmulatorRanking();
        var job = new RankingJob(ranking.Store, TimeProvider.System, _ => { });
        job.Run();
        int day = DailyChallenge.GetDay(DateTime.UtcNow);
        long seed = ranking.Store.FindSeed(day)!.Value;
        Assert.That(ranking.ReadAsPlayer($"seeds/{day}", "ana").StatusCode, Is.EqualTo(HttpStatusCode.OK));

        Submission mine = TestGames.Send(TestGames.Play(day: day, seed: seed, pause: 0.11f), "ana", $"ana-{day}-0") with { Country = "BR" };
        Assert.That(ranking.SendAsPlayer(mine, "bia").StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(ranking.SendAsPlayer(mine, "ana").StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(ranking.SendAsPlayer(mine, "ana").IsSuccessStatusCode, Is.False);

        Assert.That(job.Run(), Is.EqualTo(new JobReport(1, 0, 0)));
        HttpResponseMessage board = ranking.ReadAsPlayer($"leaderboards/{day}-0", "bia");
        string text = JsonNode.Parse(board.Content.ReadAsStream())!["fields"]!["data"]!["stringValue"]!.GetValue<string>();
        JsonNode entry = JsonNode.Parse(text)!["fewestClicks"]![0]!;
        Assert.That(entry["nickname"]!.GetValue<string>(), Is.EqualTo("Ana"));
        Assert.That(entry["country"]!.GetValue<string>(), Is.EqualTo("BR"));
        Assert.That(ranking.ReadAsPlayer($"results/{day}-0-ana", "ana").StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public void Assertion_IsSignedByTheAccount()
    {
        using var key = RSA.Create(2048);
        var account = new ServiceAccount { ProjectId = "p", Email = "server@p", PrivateKey = key.ExportPkcs8PrivateKeyPem() };
        string[] parts = account.CreateAssertion(DateTimeOffset.FromUnixTimeSeconds(1000)).Split('.');
        Assert.That(key.VerifyData(Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), Decode(parts[2]),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), Is.True);
        JsonElement claims = JsonDocument.Parse(Decode(parts[1])).RootElement;
        Assert.That(claims.GetProperty("iss").GetString(), Is.EqualTo("server@p"));
        Assert.That(claims.GetProperty("exp").GetInt64(), Is.EqualTo(1600));
    }

    static byte[] Decode(string text)
    {
        text = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(text.PadRight((text.Length + 3) / 4 * 4, '='));
    }
}
