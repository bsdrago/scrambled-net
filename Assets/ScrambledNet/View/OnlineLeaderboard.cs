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
    [Serializable]
    public sealed class OnlineEntry
    {
        public string player;
        public string nickname;
        public string country;
        public int clicks;
        public float time;
    }

    /// <summary>
    /// The leaderboard that the server writes, with its names.
    /// </summary>
    [Serializable]
    public sealed class OnlineLeaderboard
    {
        public OnlineEntry[] fewestClicks = Array.Empty<OnlineEntry>();
        public OnlineEntry[] shortestTime = Array.Empty<OnlineEntry>();
        public PlaceCounts clickPlaces = new();
        public PlaceCounts timePlaces = new();
    }
}
