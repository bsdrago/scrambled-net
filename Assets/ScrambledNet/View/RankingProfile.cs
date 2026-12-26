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
        const int MostHidden = 200;

        public RankingChoice choice;
        public string nickname = "";     // Empty shows "Player" and a number.
        public string country = "";      // Two letters of ISO 3166. Empty when hidden.
        public string player = "";       // Empty before the first login.
        public string refreshToken = "";
        public bool isLeaving;           // The server has not been asked to erase everything yet.
        public List<string> hiddenPlayers = new List<string>();      // The ones that this player reported.
        public List<string> waitingReports = new List<string>();     // Player and board, still to be sent.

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
            hiddenPlayers ??= new List<string>();
            waitingReports ??= new List<string>();
        }

        public void Leave()
        {
            choice = RankingChoice.StayOut;
            nickname = "";
            country = "";
            waitingReports.Clear();
            isLeaving = HasLogin;
        }

        public void ForgetLogin()
        {
            player = "";
            refreshToken = "";
            isLeaving = false;
        }

        public void Report(string otherPlayer, string board)
        {
            if (hiddenPlayers.Contains(otherPlayer))
                return;
            hiddenPlayers.Add(otherPlayer);
            if (hiddenPlayers.Count > MostHidden)
                hiddenPlayers.RemoveAt(0);
            waitingReports.Add($"{otherPlayer}|{board}");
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
