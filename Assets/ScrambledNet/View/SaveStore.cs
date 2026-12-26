// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from NetScramble.java
// and BoardView.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using ScrambledNet.Core;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>
    /// Keeps the game in progress, the settings and the records between two openings, as JSON in PlayerPrefs.
    /// </summary>
    public static class SaveStore
    {
        const string GameKey = "saved-game";
        const string DailyKey = "daily-game-";
        const string DailyResultKey = "daily-result-";
        const string DailyHistoryKey = "daily-history";
        const string DailySeedKey = "daily-seed";
        const string RankingProfileKey = "ranking-profile";
        const string SettingsKey = "settings";
        const string HighScoresKey = "high-scores";

        // Each daily challenge has its own place, so that it never replaces another game.
        public static void WriteGame(SavedGame game)
        {
            Write(game.day != 0 ? DailyKey + game.level : GameKey, game);
        }

        // Null means that there is no game to continue.
        public static SavedGame ReadGame() => Read<SavedGame>(GameKey);

        // The challenge of another day is over.
        public static SavedGame ReadDaily(int day, SkillLevel level) => ReadOfDay(DailyKey, day, level);

        public static void DeleteGame(GameSession session)
        {
            PlayerPrefs.DeleteKey(session.IsDaily ? DailyKey + (int)session.Level : GameKey);
            PlayerPrefs.Save();
        }

        // The whole game, and not only its numbers: the ranking will want to play it again.
        public static void WriteDailyResult(SavedGame game) => Write(DailyResultKey + game.level, game);

        public static SavedGame ReadDailyResult(int day, SkillLevel level)
        {
            return ReadOfDay(DailyResultKey, day, level);
        }

        public static void WriteDailyHistory(DailyHistory history) => Write(DailyHistoryKey, history);

        public static DailyHistory ReadDailyHistory()
        {
            var history = Read<DailyHistory>(DailyHistoryKey);
            if (history != null)
                return history;

            // The results from before the history existed.
            history = new DailyHistory();
            foreach (SkillLevel level in Enum.GetValues(typeof(SkillLevel)))
            {
                var game = Read<SavedGame>(DailyResultKey + (int)level);
                if (game != null)
                    history.Add(game.day, level, game.clicks, game.elapsedTime);
            }
            return history;
        }

        public static void WriteDailySeed(DailySeed seed) => Write(DailySeedKey, seed);

        public static DailySeed ReadDailySeed() => Read<DailySeed>(DailySeedKey);

        public static void WriteRankingProfile(RankingProfile profile) => Write(RankingProfileKey, profile);

        public static RankingProfile ReadRankingProfile()
        {
            RankingProfile profile = Read<RankingProfile>(RankingProfileKey) ?? new RankingProfile();
            profile.Repair();
            return profile;
        }

        static SavedGame ReadOfDay(string key, int day, SkillLevel level)
        {
            SavedGame game = Read<SavedGame>(key + (int)level);
            return game != null && game.day == day ? game : null;
        }

        public static bool HasSettings => PlayerPrefs.HasKey(SettingsKey);

        public static void WriteSettings(Settings settings) => Write(SettingsKey, settings);

        public static Settings ReadSettings()
        {
            Settings settings = Read<Settings>(SettingsKey) ?? new Settings();
            settings.Repair();
            return settings;
        }

        public static void WriteHighScores(HighScores highScores) => Write(HighScoresKey, highScores);

        public static HighScores ReadHighScores()
        {
            HighScores highScores = Read<HighScores>(HighScoresKey) ?? new HighScores();
            highScores.Repair();
            return highScores;
        }

        static void Write(string key, object data)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();     // Now, because the system may close the game without warning.
        }

        static T Read<T>(string key) where T : class
        {
            try
            {
                return JsonUtility.FromJson<T>(PlayerPrefs.GetString(key, ""));
            }
            catch (ArgumentException)
            {
                return null;     // Damaged text is the same as no text.
            }
        }
    }
}
