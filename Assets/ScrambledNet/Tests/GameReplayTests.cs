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
using System.Linq;
using NUnit.Framework;
using ScrambledNet.Core;
using UnityEngine;
using Random = System.Random;
using Range = NUnit.Framework.RangeAttribute;

namespace ScrambledNet.Tests
{
    public class GameReplayTests
    {
        // The replay looks 60 times a second, and the game when the frame allows.
        const float LongestFrame = 0.05f;

        static readonly (SkillLevel, int, int)[] Boards =
        {
            (SkillLevel.Novice, 7, 6), (SkillLevel.Novice, 4, 4), (SkillLevel.Normal, 8, 11),
            (SkillLevel.Expert, 10, 17), (SkillLevel.Master, 17, 10), (SkillLevel.Insane, 10, 17)
        };

        static GameSession NewGame(SkillLevel level, int width, int height, Random random)
        {
            var session = new GameSession();
            session.StartGame(level, width, height, random);
            Wait(session, 1f, random);
            return session;
        }

        // The frames of a real game never have the same length.
        static void Wait(GameSession session, float duration, Random random)
        {
            float end = session.ElapsedTime + duration;
            while (!session.IsSolved && session.ElapsedTime < end)
                session.Tick(0.004f + (float)random.NextDouble() * (LongestFrame - 0.004f));
        }

        static SavedGame ThroughText(SavedGame saved)
        {
            return JsonUtility.FromJson<SavedGame>(JsonUtility.ToJson(saved));
        }

        // Plays like a person: wrong turns, locks, both directions, and turns before others end.
        static GameSession Play(GameSession session, Random random, bool closesTheGame = false)
        {
            var cells = session.Board.Cells.Where(cell => !cell.IsEmpty)
                .Select(cell => (cell.X, cell.Y)).OrderBy(cell => random.Next()).ToList();
            foreach ((int x, int y) in cells)
            {
                for (int i = random.Next(3); i > 0; i--)
                {
                    session.TurnCell(session.Board[x, y], random.Next(2) * 2 - 1);
                    Wait(session, (float)random.NextDouble() * 0.4f, random);
                }
            }
            foreach ((int x, int y) in cells)
            {
                if (session.IsSolved)
                    return session;
                if (closesTheGame && random.Next(6) == 0)
                {
                    Wait(session, 2f, random);
                    if (session.IsSolved)
                        return session;     // The game deletes a solved board.
                    SavedGame saved = ThroughText(session.Save());
                    session = new GameSession();
                    Assert.IsTrue(session.Restore(saved));
                }

                while (!session.IsSolved && GetFinalSide(session.Board[x, y]) != session.Solution[x, y])
                {
                    session.TurnCell(session.Board[x, y], 1);
                    Wait(session, (float)random.NextDouble() * 0.4f, random);
                }
                if (random.Next(3) == 0)
                    session.ToggleLock(session.Board[x, y]);
            }
            Wait(session, 3f, random);
            return session;
        }

        static Direction GetFinalSide(Cell cell)
        {
            Direction side = cell.Connections;
            for (int i = cell.PendingTurns & 3; i > 0; i--)
                side = side.RotateClockwise();
            return side;
        }

        static void AssertSameResult(GameSession session)
        {
            GameReplay replay = GameReplay.Run(ThroughText(session.Save()));
            Assert.IsNotNull(replay);
            Assert.IsTrue(session.IsSolved);
            Assert.IsTrue(replay.IsSolved);
            Assert.AreEqual(session.Clicks, replay.Clicks);
            Assert.AreEqual(session.ElapsedTime, replay.Time, LongestFrame + 0.02f);
        }

        [Test]
        public void Replay_FindsTheClicksAndTheTime([ValueSource(nameof(Boards))] (SkillLevel, int, int) board,
            [Range(1, 12)] int seed)
        {
            var random = new Random(seed);
            AssertSameResult(Play(NewGame(board.Item1, board.Item2, board.Item3, random), random));
        }

        [Test]
        public void ClosingTheGame_KeepsTheMoves([ValueSource(nameof(Boards))] (SkillLevel, int, int) board,
            [Range(1, 6)] int seed)
        {
            var random = new Random(seed);
            AssertSameResult(Play(NewGame(board.Item1, board.Item2, board.Item3, random), random, true));
        }

        static SavedGame SolvedGame()
        {
            var random = new Random(5);
            return Play(NewGame(SkillLevel.Novice, 7, 6, random), random).Save();
        }

        [Test]
        public void ChangedNumbers_AreIgnored()
        {
            SavedGame saved = SolvedGame();
            int clicks = saved.clicks;
            saved.clicks = 1;
            saved.elapsedTime = 0.5f;
            GameReplay replay = GameReplay.Run(saved);
            Assert.AreEqual(clicks, replay.Clicks);
            Assert.Greater(replay.Time, 1f);
        }

        [Test]
        public void MissingMoves_DoNotSolve()
        {
            SavedGame saved = SolvedGame();
            saved.moves = saved.moves.Take(saved.moves.Length / 2).ToArray();
            saved.times = saved.times.Take(saved.moves.Length).ToArray();
            Assert.IsFalse(GameReplay.Run(saved).IsSolved);
        }

        [Test]
        public void ImpossibleGames_AreRefused()
        {
            var changes = new List<Action<SavedGame>>
            {
                saved => saved.moves[0] = -1,
                saved => saved.moves[0] = 42 << 2 | 1,
                saved => saved.times[0] = -5,
                saved => saved.times = saved.times.Skip(1).ToArray(),
                saved => saved.moves = null,
                saved => saved.startCells = new int[3],
                saved => saved.startCells = new int[42],
                saved => saved.solverUsed = true
            };
            Assert.IsNotNull(GameReplay.Run(SolvedGame()));
            foreach (Action<SavedGame> change in changes)
            {
                SavedGame saved = SolvedGame();
                change(saved);
                Assert.IsNull(GameReplay.Run(saved));
            }
            Assert.IsNull(GameReplay.Run(null));
        }

        [Test]
        public void TurningALockedCell_IsRefused()
        {
            GameSession session = NewGame(SkillLevel.Novice, 7, 6, new Random(5));
            Cell cell = session.Board.Cells.First(c => !c.IsEmpty);
            session.ToggleLock(cell);
            SavedGame saved = session.Save();
            saved.moves = new[] { saved.moves[0], saved.moves[0] | 1 };
            saved.times = new[] { saved.times[0], 500 };
            Assert.IsNull(GameReplay.Run(saved));
        }

        [Test]
        public void Solver_LeavesNoMoves()
        {
            GameSession session = NewGame(SkillLevel.Novice, 7, 6, new Random(5));
            session.TurnCell(session.Board.Cells.First(c => !c.IsEmpty), 1);
            session.StartSolver();
            session.StopSolver();
            Assert.IsFalse(ThroughText(session.Save()).HasMoves);
        }

        [Test]
        public void GameOfAnOlderVersion_ContinuesWithoutMoves()
        {
            SavedGame saved = NewGame(SkillLevel.Novice, 7, 6, new Random(5)).Save();
            saved.startCells = saved.moves = saved.times = null;
            var session = new GameSession();
            Assert.IsTrue(session.Restore(ThroughText(saved)));
            session.TurnCell(session.Board.Cells.First(c => !c.IsEmpty), 1);
            Assert.IsFalse(session.Save().HasMoves);
        }

        [Test]
        public void TooManyMoves_AreNotKept()
        {
            GameSession session = NewGame(SkillLevel.Novice, 7, 6, new Random(5));
            Cell cell = session.Board.Cells.First(c => !c.IsEmpty);
            for (int i = 0; i < MoveLog.MaximumMoves; i++)
                session.ToggleLock(cell);
            Assert.IsTrue(session.Save().HasMoves);
            session.ToggleLock(cell);
            Assert.IsFalse(session.Save().HasMoves);
        }
    }
}
