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

namespace ScrambledNet.Core
{
    /// <summary>
    /// The first board of a game and everything that the player did to it, so that the whole
    /// game can be played again. Each move is one number: the cell, and what was done to it.
    /// </summary>
    public sealed class MoveLog
    {
        public const int MaximumMoves = 10000;

        // Bits of a move: 0-1 quarter turns to the right (0 is the lock), the others are the cell.
        const int CellShift = 2;
        const int TurnsMask = 0b11;
        const int Lock = 0;

        readonly int[] startCells;
        readonly List<int> moves = new List<int>();
        readonly List<int> times = new List<int>();     // Milliseconds since the move before.
        int lastTime;

        public MoveLog(int[] startCells)
        {
            this.startCells = startCells;
        }

        public int Count => moves.Count;

        // A game with too many moves is still a good game, but it cannot be played again.
        public bool IsFull { get; private set; }

        public void AddTurn(int cellIndex, int quarterTurns, float gameTime)
        {
            // One turn to the left ends like three to the right. A full circle is not a move.
            int turns = quarterTurns & TurnsMask;
            if (turns != Lock)
                Add(cellIndex << CellShift | turns, gameTime);
        }

        public void AddLock(int cellIndex, float gameTime)
        {
            Add(cellIndex << CellShift | Lock, gameTime);
        }

        void Add(int move, float gameTime)
        {
            if (moves.Count == MaximumMoves)
            {
                IsFull = true;
                return;
            }
            int time = (int)(gameTime * 1000.0);
            moves.Add(move);
            times.Add(time - lastTime);
            lastTime = time;
        }

        public static int GetCell(int move) => move >> CellShift;

        public static bool IsLock(int move) => (move & TurnsMask) == Lock;

        // Three turns to the right were one to the left, which is also faster.
        public static int GetTurns(int move)
        {
            int turns = move & TurnsMask;
            return turns == 3 ? -1 : turns;
        }

        public void Write(SavedGame saved)
        {
            if (IsFull)
                return;
            saved.startCells = startCells;
            saved.moves = moves.ToArray();
            saved.times = times.ToArray();
        }

        // Null means that the moves are not all there, such as in a game from an older version.
        public static MoveLog Read(SavedGame saved)
        {
            if (!saved.HasMoves)
                return null;

            var log = new MoveLog(saved.startCells);
            log.moves.AddRange(saved.moves);
            log.times.AddRange(saved.times);
            foreach (int time in saved.times)
                log.lastTime += time;
            return log;
        }
    }
}
