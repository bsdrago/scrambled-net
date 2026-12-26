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
    /// The choices of the menu. Unity itself remembers the language and the window.
    /// </summary>
    [Serializable]
    public sealed class Settings
    {
        public const int NoDaily = -1;

        public SkillLevel level = SkillLevel.Novice;
        public SoundMode soundMode = SoundMode.Full;
        public bool isAnimated = true;
        public string themeId = "";       // Empty until the player chooses one.
        public string customStartId = ""; // The theme that the player began to change. Empty for none.
        public PartColor[] customColors = Array.Empty<PartColor>();
        public string keys = "";         // Only what the player changed.
        public bool isRotationLocked = true;
        public bool isSizeCustom;
        public int openDaily = NoDaily;   // The level of the daily challenge that was open.
        public ReminderChoice reminder;
        public int reminderHour = 9;      // In the time of the phone.
        public string openedReminder = ""; // The last one that opened the game.
        public Vector2Int chosenSize;     // It may be larger than the limit of the window now.

        // Where the ranking opens.
        public SkillLevel DailyLevel => openDaily == NoDaily ? SkillLevel.Novice : (SkillLevel)openDaily;

        // The text may come from another version of the game, or be damaged.
        public void Repair()
        {
            if (!Enum.IsDefined(typeof(SkillLevel), level))
                level = SkillLevel.Novice;
            if (!Enum.IsDefined(typeof(SoundMode), soundMode))
                soundMode = SoundMode.Full;
            if (!Enum.IsDefined(typeof(ReminderChoice), reminder))
                reminder = ReminderChoice.NotAsked;
            if (reminderHour is < 0 or > 23)
                reminderHour = 9;
            openedReminder ??= "";
            themeId ??= "";
            customStartId ??= "";
            keys ??= "";
            customColors ??= Array.Empty<PartColor>();
            if (chosenSize.x < BoardSize.Minimum || chosenSize.y < BoardSize.Minimum)
            {
                chosenSize = Vector2Int.zero;
                isSizeCustom = false;
            }
        }
    }
}
