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

        public bool WasSent(int day, SkillLevel level) => current.day == day && current.WasSent(level);

        // Tries again what could not be sent before.
        public async Task SendResults()
        {
            if (client == null || !Profile.HasJoined || isSending)
                return;
            isSending = true;
            try
            {
                DailySeed sending = current;
                foreach (SkillLevel level in Enum.GetValues(typeof(SkillLevel)))
                {
                    SavedGame result = SaveStore.ReadDailyResult(sending.day, level);
                    if (sending.WasSent(level) || !CanEnter(result))
                        continue;
                    if (await client.SendGame(result) == SendResult.Failed)
                        return;
                    sending.sentLevels |= 1 << (int)level;
                    if (sending == current)
                        SaveStore.WriteDailySeed(sending);
                }
            }
            finally
            {
                isSending = false;
            }
        }

        public async Task<OnlineLeaderboard> ReadLeaderboard(int day, SkillLevel level)
        {
            return client == null ? null : await client.ReadLeaderboard(day, level);
        }
    }
}
