// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from BoardView.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

namespace ScrambledNet.Core
{
    public enum SkillLevel { Novice, Normal, Expert, Master, Insane }

    /// <summary>What changes from one level to another, except the board size.</summary>
    public readonly struct LevelRules
    {
        // No cell has more than 4 cables, so 9 means "never blind".
        const int NeverBlind = 9;

        static readonly LevelRules[] Table =
        {
            new LevelRules(false, false, NeverBlind),   // Novice
            new LevelRules(false, false, NeverBlind),   // Normal
            new LevelRules(false, false, NeverBlind),   // Expert
            new LevelRules(true,  true,  NeverBlind),   // Master
            new LevelRules(true,  true,  3)             // Insane
        };

        public readonly bool AllowsThirdBranch;
        public readonly bool Wraps;        // Opposite edges are connected.
        public readonly int BlindFrom;     // Cells with this many cables are hidden.

        LevelRules(bool allowsThirdBranch, bool wraps, int blindFrom)
        {
            AllowsThirdBranch = allowsThirdBranch;
            Wraps = wraps;
            BlindFrom = blindFrom;
        }

        public static LevelRules For(SkillLevel level) => Table[(int)level];
    }
}
