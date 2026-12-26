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

namespace ScrambledNet.Core
{
    /// <summary>
    /// A game in progress as plain data, ready to become JSON. Each cell is one number, whose
    /// bits hold everything about it, so a large board stays small.
    /// </summary>
    [Serializable]
    public sealed class SavedGame
    {
        public const int CurrentVersion = 1;

        // Bits of each cell: 0-3 connections, 4-7 solution, 8 locked, 9 blind, 10-11 turns to do.
        const int SideMask = 0b1111;
        const int SolutionShift = 4;
        const int LockedBit = 1 << 8;
        const int BlindBit = 1 << 9;
        const int TurnsShift = 10;
        const int TurnsMask = 0b11;

        public int version = CurrentVersion;
        public int level;
        public int width;
        public int height;
        public int server;             // Index of the cell: x * height + y.
        public int lastClicked = -1;   // The same index, or -1 before the first click.
        public int clicks;
        public float elapsedTime;
        public bool solverUsed;
        public int day;     // Of the daily challenge. Zero for the other games.
        public bool wideWindow;        // The shape of the window for which the board was made.
        public int[] cells;

        // The first board and the moves, for MoveLog. Empty when the game cannot be played again.
        public int[] startCells;
        public int[] moves;
        public int[] times;

        // The text may come from an older version of the game, or be damaged.
        public bool IsValid
        {
            get
            {
                if (version != CurrentVersion || !Enum.IsDefined(typeof(SkillLevel), level)
                    || width < 1 || width > BoardSize.Maximum
                    || height < 1 || height > BoardSize.Maximum)
                    return false;

                int count = width * height;
                return cells != null && cells.Length == count
                    && server >= 0 && server < count
                    && lastClicked >= -1 && lastClicked < count
                    && clicks >= 0 && elapsedTime >= 0f;
            }
        }

        public bool HasMoves
        {
            get
            {
                int count = width * height;
                return startCells != null && startCells.Length == count
                    && moves != null && times != null && moves.Length == times.Length
                    && moves.Length <= MoveLog.MaximumMoves
                    && Array.TrueForAll(moves, move => move >= 0 && MoveLog.GetCell(move) < count)
                    && Array.TrueForAll(times, time => time >= 0);
            }
        }

        // False for a board that was only opened.
        public bool HasBegun => clicks > 0 || moves is { Length: > 0 };

        public static int Pack(Cell cell, Direction solution)
        {
            int bits = (int)cell.Connections | (int)solution << SolutionShift;
            if (cell.IsLocked)
                bits |= LockedBit;
            if (cell.IsBlind)
                bits |= BlindBit;

            // One turn to the left ends like three to the right. The mask does this by itself.
            return bits | (cell.PendingTurns & TurnsMask) << TurnsShift;
        }

        // Fills the cell and returns its side in the solution.
        public static Direction Unpack(int bits, Cell cell)
        {
            cell.Connections = (Direction)(bits & SideMask);
            cell.IsLocked = (bits & LockedBit) != 0;
            cell.IsBlind = (bits & BlindBit) != 0;
            cell.Turn(bits >> TurnsShift & TurnsMask);
            return (Direction)(bits >> SolutionShift & SideMask);
        }
    }
}
