// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using ScrambledNet.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ScrambledNet.View
{
    // Failed may work later. Refused will not.
    public enum SendResult { Sent, Refused, Failed }

    /// <summary>
    /// Talks to Firebase through its REST interface, so the game needs no library of Google.
    /// Without a connection every answer is empty, and never an exception.
    /// </summary>
    public sealed class RankingClient
    {
        // The database writes the time by itself.
        const string ReceivedAt =
            "\"updateTransforms\":[{\"fieldPath\":\"receivedAt\",\"setToServerValue\":\"REQUEST_TIME\"}]";

        const int Timeout = 5;                // Seconds.
        const float TokenMargin = 60f;        // The token is renewed a little before its end.

        readonly RankingService service;
        readonly RankingProfile profile;
        string token;
        float tokenEnd;
        Task<bool> login;

        public RankingClient(RankingService service, RankingProfile profile)
        {
            this.service = service;
            this.profile = profile;
        }

        // Needs no login: this asks for a number, and says nothing about the player.
        public async Task<long?> ReadSeed(int day)
        {
            Answer answer = await Send(Read($"seeds/{day}"));
            return answer.IsSuccess ? ParseSeed(answer.Text) : null;
        }

        // An empty leaderboard means that nobody is in it yet, and null that there was no answer.
        public async Task<OnlineLeaderboard> ReadLeaderboard(int day, SkillLevel level)
        {
            if (!await LogIn())
                return null;
            Answer answer = await Send(Authorize(Read($"leaderboards/{day}-{(int)level}")));
            if (answer.Code == 404)
                return new OnlineLeaderboard();
            return answer.IsSuccess ? ParseLeaderboard(answer.Text) : null;
        }

        public async Task<SendResult> SendGame(SavedGame game)
        {
            if (!profile.HasJoined || !await LogIn())
                return SendResult.Failed;
            Answer answer = await Send(Authorize(Post(
                $"{service.databaseAddress}/v1/{service.Documents}:commit", "application/json",
                CreateCommit(service.Documents, profile, game))));
            if (answer.IsSuccess)
                return SendResult.Sent;

            // The same game may already be there, if the answer to the first try was lost.
            return answer.Code is 400 or 403 or 409 ? SendResult.Refused : SendResult.Failed;
        }

        public async Task<SendResult> SendReport(string player, string board)
        {
            if (!await LogIn())
                return SendResult.Failed;
            Answer answer = await SendDocument($"reports/{profile.player}-{player}",
                CreateField("player", player) + "," + CreateField("board", board));
            if (answer.IsSuccess)
                return SendResult.Sent;
            return answer.Code is 400 or 403 or 409 ? SendResult.Refused : SendResult.Failed;
        }

        // Asks the server to erase everything, and then removes the login. Repeating it is safe.
        public async Task<bool> EraseLogin()
        {
            if (!await LogIn())
                return !profile.HasLogin;
            Answer answer = await SendDocument($"removals/{profile.player}", "");
            if (!answer.IsSuccess)
                return false;
            answer = await Send(Post($"{service.loginAddress}/v1/accounts:delete?key={service.key}",
                "application/json", "{\"idToken\":\"" + token + "\"}"));
            if (!answer.IsSuccess && answer.Code != 400)
                return false;     // This code says that the login is already gone.
            token = null;
            return true;
        }

        Task<Answer> SendDocument(string path, string fields)
        {
            return Send(Authorize(Post($"{service.databaseAddress}/v1/{service.Documents}:commit", "application/json",
                "{\"writes\":[{\"update\":{\"name\":\"" + service.Documents + "/" + path + "\",\"fields\":{" + fields
                + "}}," + ReceivedAt + "}]}")));
        }

        // Two requests at the same time must not create two players.
        async Task<bool> LogIn()
        {
            if (token != null && Time.realtimeSinceStartup < tokenEnd)
                return true;
            if (!profile.HasJoined && !profile.isLeaving)
                return false;
            login ??= RequestToken();
            Task<bool> current = login;
            try
            {
                return await current;
            }
            finally
            {
                if (login == current)
                    login = null;
            }
        }

        async Task<bool> RequestToken()
        {
            token = null;
            if (profile.HasLogin)
            {
                Answer renewal = await Send(Post($"{service.tokenAddress}/v1/token?key={service.key}",
                    "application/x-www-form-urlencoded",
                    "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(profile.refreshToken)));
                if (renewal.IsSuccess)
                {
                    var data = JsonUtility.FromJson<Renewal>(renewal.Text);
                    return Accept(data.id_token, data.refresh_token, data.user_id, data.expires_in);
                }
                if (renewal.Code != 400)
                    return false;     // Only this code says that the login no longer exists.
                if (profile.isLeaving)
                {
                    profile.ForgetLogin();
                    return false;
                }
            }
            Answer answer = await Send(Post($"{service.loginAddress}/v1/accounts:signUp?key={service.key}",
                "application/json", "{\"returnSecureToken\":true}"));
            if (!answer.IsSuccess)
                return false;
            var created = JsonUtility.FromJson<Login>(answer.Text);
            return Accept(created.idToken, created.refreshToken, created.localId, created.expiresIn);
        }

        bool Accept(string newToken, string refreshToken, string player, string seconds)
        {
            if (string.IsNullOrEmpty(newToken) || string.IsNullOrEmpty(refreshToken) || string.IsNullOrEmpty(player))
                return false;
            float.TryParse(seconds, NumberStyles.Float, CultureInfo.InvariantCulture, out float duration);
            token = newToken;
            tokenEnd = Time.realtimeSinceStartup + duration - TokenMargin;
            profile.refreshToken = refreshToken;
            profile.player = player;
            SaveStore.WriteRankingProfile(profile);
            return true;
        }

        UnityWebRequest Read(string path)
        {
            return UnityWebRequest.Get($"{service.databaseAddress}/v1/{service.Documents}/{path}");
        }

        static UnityWebRequest Post(string address, string type, string body)
        {
            return new UnityWebRequest(address, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = type },
                downloadHandler = new DownloadHandlerBuffer()
            };
        }

        UnityWebRequest Authorize(UnityWebRequest request)
        {
            request.SetRequestHeader("Authorization", "Bearer " + token);
            return request;
        }

        static async Task<Answer> Send(UnityWebRequest request)
        {
            using (request)
            {
                request.timeout = Timeout;
                await request.SendWebRequest();
                return new Answer(request.responseCode, request.downloadHandler.text);
            }
        }

        // The database writes the time, and refuses a second game with the same name.
        public static string CreateCommit(string documents, RankingProfile profile, SavedGame game)
        {
            var fields = new List<string>
            {
                CreateField("player", profile.player), CreateField("game", JsonUtility.ToJson(game))
            };
            if (profile.nickname != "")
                fields.Add(CreateField("nickname", profile.nickname));
            if (profile.country != "")
                fields.Add(CreateField("country", profile.country));

            string name = $"{documents}/queue/{profile.player}-{game.day}-{game.level}";
            return "{\"writes\":[{\"update\":{\"name\":\"" + name + "\",\"fields\":{" + string.Join(",", fields)
                + "}},\"currentDocument\":{\"exists\":false}," + ReceivedAt + "}]}";
        }

        static string CreateField(string name, string text)
        {
            return $"\"{name}\":" + JsonUtility.ToJson(new TextValue { stringValue = text });
        }

        // The database sends whole numbers as text.
        public static long? ParseSeed(string text)
        {
            string value = Parse<SeedDocument>(text)?.fields?.seed?.integerValue;
            return long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long seed)
                ? seed : null;
        }

        public static OnlineLeaderboard ParseLeaderboard(string text)
        {
            return Parse<OnlineLeaderboard>(Parse<LeaderboardDocument>(text)?.fields?.data?.stringValue);
        }

        static T Parse<T>(string text) where T : class
        {
            try
            {
                return JsonUtility.FromJson<T>(text ?? "");
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        readonly struct Answer
        {
            public readonly long Code;     // Zero when nobody answered.
            public readonly string Text;

            public Answer(long code, string text)
            {
                Code = code;
                Text = text;
            }

            public bool IsSuccess => Code == 200;
        }

        [Serializable] class TextValue { public string stringValue; }
        [Serializable] class NumberValue { public string integerValue; }
        [Serializable] class SeedFields { public NumberValue seed; }
        [Serializable] class SeedDocument { public SeedFields fields; }
        [Serializable] class LeaderboardFields { public TextValue data; }
        [Serializable] class LeaderboardDocument { public LeaderboardFields fields; }
        [Serializable] class Login { public string idToken, refreshToken, localId, expiresIn; }
        [Serializable] class Renewal { public string id_token, refresh_token, user_id, expires_in; }
    }
}
