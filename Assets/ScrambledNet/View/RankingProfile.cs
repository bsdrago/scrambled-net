// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using ScrambledNet.Core;

namespace ScrambledNet.View
{
    public enum RankingChoice { NotAsked, Join, StayOut }

    /// <summary>
    /// What the player decided about the ranking, and the anonymous login that it created.
    /// </summary>
    [Serializable]
    public sealed class RankingProfile
    {
        public RankingChoice choice;
        public string nickname = "";     // Empty shows "Player" and a number.
        public string country = "";      // Two letters of ISO 3166. Empty when hidden.
        public string player = "";       // Empty before the first login.
        public string refreshToken = "";

        public bool HasJoined => choice == RankingChoice.Join;
        public bool HasLogin => player != "" && refreshToken != "";

        // The text may come from another version of the game, or be damaged.
        public void Repair()
        {
            if (!Enum.IsDefined(typeof(RankingChoice), choice))
                choice = RankingChoice.NotAsked;
            nickname = Nickname.Clean(nickname);
            if (country is not { Length: 2 } || country[0] is < 'A' or > 'Z' || country[1] is < 'A' or > 'Z')
                country = "";
            player ??= "";
            refreshToken ??= "";
        }

        // Four digits made from the anonymous code, so everyone sees the same number.
        // It does not use GetHashCode, which changes between devices.
        public static int GetNumber(string player)
        {
            uint hash = 2166136261;
            foreach (char letter in player)
                hash = unchecked((hash ^ letter) * 16777619);
            return (int)(hash % 9000) + 1000;
        }
    }
}
