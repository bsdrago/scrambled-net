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
    /// Keeps the game in progress and the settings between two openings, as JSON in PlayerPrefs.
    /// </summary>
    public static class SaveStore
    {
        const string GameKey = "saved-game";
        const string SettingsKey = "settings";

        public static void WriteGame(SavedGame game) => Write(GameKey, game);

        // Null means that there is no game to continue.
        public static SavedGame ReadGame() => Read<SavedGame>(GameKey);

        public static void DeleteGame()
        {
            PlayerPrefs.DeleteKey(GameKey);
            PlayerPrefs.Save();
        }

        public static bool HasSettings => PlayerPrefs.HasKey(SettingsKey);

        public static void WriteSettings(Settings settings) => Write(SettingsKey, settings);

        public static Settings ReadSettings()
        {
            Settings settings = Read<Settings>(SettingsKey) ?? new Settings();
            settings.Repair();
            return settings;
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
