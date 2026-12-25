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
    /// <summary>
    /// The board size of each level, and the limits of the sizes that the player may choose.
    /// These come from the largest screen of the original game and suit phones.
    /// </summary>
    public readonly struct BoardSize
    {
        public const int Minimum = 4;    // Cells on each side.
        public const int Maximum = 40;

        static readonly BoardSize[] Table =
        {
            new BoardSize( 7,  6),   // Novice
            new BoardSize(11,  8),   // Normal
            new BoardSize(15,  8),   // Expert
            new BoardSize(17, 10),   // Master
            new BoardSize(17, 10)    // Insane
        };

        public readonly int Major;   // Along the longer side of the screen.
        public readonly int Minor;   // Along the shorter side of the screen.

        public BoardSize(int major, int minor)
        {
            Major = major;
            Minor = minor;
        }

        public static BoardSize For(SkillLevel level) => Table[(int)level];
    }
}
