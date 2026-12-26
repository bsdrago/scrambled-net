// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Threading.Tasks;
using ScrambledNet.Core;

namespace ScrambledNet.View
{
    [Serializable]
    public sealed class DailySeed
    {
        public int day;
        public long seed;
        public int sentLevels;     // One bit for each level that needs no other try.

        public bool WasSent(SkillLevel level) => (sentLevels & 1 << (int)level) != 0;
    }

    /// <summary>
    /// Joins the daily challenge and the ranking: brings the seed of the day, and sends the
    /// results of who joined. The game never waits for it, except for a moment for the seed.
    /// </summary>
    public sealed class DailyRanking
    {
        readonly RankingClient client;     // Null without a ranking.
        DailySeed current;
        Task<long?> reading;
        int readingDay;
        bool isSending;
        bool mustRepeat;

        public RankingProfile Profile { get; }

        public DailyRanking(RankingService service)
        {
            Profile = SaveStore.ReadRankingProfile();
            current = SaveStore.ReadDailySeed() ?? new DailySeed();
            client = service == null ? null : new RankingClient(service, Profile);
        }

        public bool IsAvailable => client != null;

        // Without an answer the board comes from the date, and stays out of the ranking.
        public async Task<long> GetSeed(int day)
        {
            return await FindSeed(day) ? current.seed : DailyChallenge.GetOfflineSeed(day);
        }

        // Also for asking early, so that the seed is ready when the player chooses a level.
        public async Task<bool> FindSeed(int day)
        {
            if (current.day == day)
                return true;
            if (client == null)
                return false;
            if (reading == null || reading.IsCompleted || readingDay != day)
            {
                reading = client.ReadSeed(day);
                readingDay = day;
            }
            long? seed = await reading;
            if (seed == null)
                return false;
            if (current.day != day)
            {
                current = new DailySeed { day = day, seed = seed.Value };
                SaveStore.WriteDailySeed(current);
            }
            return true;
        }

        // Only a board that came from the server can enter.
        public bool CanEnter(SavedGame result)
        {
            return result != null && result.day == current.day && DailyChallenge.HasTrueBoard(result, current.seed);
        }

        // A board from the date, although the real one of that day is already known.
        public bool IsOutside(SavedGame game)
        {
            return client != null && game != null && game.day == current.day && !CanEnter(game);
        }

        public bool CanKeep(SavedGame result, SavedGame old)
        {
            return DailyChallenge.CanKeep(result, old, client != null && current.day == result.day ? current.seed : null);
        }

        public bool WasSent(int day, SkillLevel level) => current.day == day && current.WasSent(level);

        // Everything that was sent is erased, now or when there is a connection.
        public void Leave()
        {
            Profile.Leave();
            SaveStore.WriteRankingProfile(Profile);
            current.sentLevels = 0;     // Who joins again is a new player.
            SaveStore.WriteDailySeed(current);
            _ = SendResults();
        }

        public void Report(string player, int day, SkillLevel level)
        {
            Profile.Report(player, $"{day}-{(int)level}");
            SaveStore.WriteRankingProfile(Profile);
            _ = SendResults();
        }

        // Tries again what could not be sent before.
        public async Task SendResults()
        {
            mustRepeat = true;
            if (client == null || isSending)
                return;
            isSending = true;
            try
            {
                while (mustRepeat)
                {
                    mustRepeat = false;
                    if (await EraseLogin())
                        await SendAll();
                }
            }
            finally
            {
                isSending = false;
            }
        }

        async Task<bool> EraseLogin()
        {
            if (!Profile.isLeaving)
                return true;
            if (!await client.EraseLogin())
                return false;
            Profile.ForgetLogin();
            SaveStore.WriteRankingProfile(Profile);
            return true;
        }

        // Stops at the first failure: without a connection, the others would fail too.
        async Task SendAll()
        {
            DailySeed sending = current;
            foreach (SkillLevel level in Enum.GetValues(typeof(SkillLevel)))
            {
                SavedGame result = SaveStore.ReadDailyResult(sending.day, level);
                if (!Profile.HasJoined || sending.WasSent(level) || !CanEnter(result))
                    continue;
                if (await client.SendGame(result) == SendResult.Failed)
                    return;
                if (!Profile.HasJoined)
                    return;
                sending.sentLevels |= 1 << (int)level;
                if (sending == current)
                    SaveStore.WriteDailySeed(sending);
            }
            while (Profile.HasJoined && Profile.waitingReports.Count > 0)
            {
                string report = Profile.waitingReports[0];
                string[] parts = report.Split('|');
                if (parts.Length == 2 && await client.SendReport(parts[0], parts[1]) == SendResult.Failed)
                    return;
                Profile.waitingReports.Remove(report);
                SaveStore.WriteRankingProfile(Profile);
            }
        }

        public async Task<OnlineLeaderboard> ReadLeaderboard(int day, SkillLevel level)
        {
            return client == null ? null : await client.ReadLeaderboard(day, level);
        }
    }
}
