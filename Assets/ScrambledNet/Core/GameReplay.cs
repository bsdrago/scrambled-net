// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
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
    /// Plays a recorded game again, with the same rules, to find its real clicks and time.
    /// It believes only in the first board and in the moves, never in the numbers of the player.
    /// </summary>
    public sealed class GameReplay
    {
        // Long games are fast to check, because nothing happens while no cell is turning.
        const float Step = 1f / 60f;

        public bool IsSolved { get; private set; }
        public int Clicks { get; private set; }
        public float Time { get; private set; }

        // Null means that this game is not possible: it has damaged data, or a forbidden move.
        public static GameReplay Run(SavedGame saved)
        {
            if (saved == null || !saved.IsValid || !saved.HasMoves || saved.solverUsed)
                return null;

            var session = new GameSession();
            if (!session.Restore(GetStart(saved)))
                return null;

            long time = 0;
            for (int i = 0; i < saved.moves.Length && !session.IsSolved; i++)
            {
                time += saved.times[i];
                Advance(session, time / 1000f);
                if (session.IsSolved)
                    break;

                int move = saved.moves[i];
                Cell cell = session.CellAt(MoveLog.GetCell(move));
                bool isPossible = MoveLog.IsLock(move)
                    ? session.ToggleLock(cell)
                    : session.TurnCell(cell, MoveLog.GetTurns(move));
                if (!isPossible)
                    return null;
            }
            Finish(session);
            return new GameReplay
            {
                IsSolved = session.IsSolved,
                Clicks = session.Clicks,
                Time = session.ElapsedTime
            };
        }

        static SavedGame GetStart(SavedGame saved)
        {
            return new SavedGame
            {
                level = saved.level,
                width = saved.width,
                height = saved.height,
                server = saved.server,
                cells = saved.startCells
            };
        }

        static void Advance(GameSession session, float time)
        {
            while (!session.IsSolved && session.IsTurning && session.ElapsedTime < time)
                session.Tick(Math.Min(Step, time - session.ElapsedTime));
            if (!session.IsSolved && session.ElapsedTime < time)
                session.Tick(time - session.ElapsedTime);
        }

        static void Finish(GameSession session)
        {
            while (!session.IsSolved && session.IsTurning)
                session.Tick(Step);
        }
    }
}
