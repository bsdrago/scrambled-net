// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Linq;
using NUnit.Framework;
using ScrambledNet.Core;

namespace ScrambledNet.Tests
{
    public class AutoSolverTests
    {
        static GameSession Start(SkillLevel level, int seed)
        {
            var session = new GameSession();
            session.StartGame(level, true, new Random(seed));
            return session;
        }

        // Returns the seconds that the solver took.
        static float Run(GameSession session)
        {
            float time = 0f;
            for (; session.IsSolving && time < 300f; time += 0.05f)
                session.Tick(0.05f);
            Assert.IsFalse(session.IsSolving, "It never finished");
            return time;
        }

        static void AssertSolution(GameSession session)
        {
            Assert.IsTrue(session.IsSolved);
            foreach (Cell cell in session.Board.Cells)
                Assert.AreEqual(session.Solution[cell.X, cell.Y], cell.Connections);
            Assert.AreEqual(0, NetworkTracer.CountUnusedCells(session.Board));
        }

        // It starts in the middle of the scramble, when the cells are still turning.
        [Test]
        public void Solver_SolvesEveryLevel([Values] SkillLevel level, [Range(1, 20)] int seed)
        {
            GameSession session = Start(level, seed);
            session.Tick(0.1f);
            session.StartSolver();
            Run(session);

            AssertSolution(session);
            Assert.AreEqual(0, session.Clicks);
            Assert.AreEqual(NewRecord.None, new HighScores().Add(session));
        }

        [Test]
        public void Solver_UnlocksOnlyTheCellsThatItTurns()
        {
            GameSession session = Start(SkillLevel.Insane, 7);
            for (int i = 0; i < 40; i++)
                session.Tick(0.05f);
            Cell right = session.Board.Cells.First(cell => !cell.IsEmpty
                && cell.Connections == session.Solution[cell.X, cell.Y]);
            Cell wrong = session.Board.Cells.First(cell =>
                cell.Connections != session.Solution[cell.X, cell.Y]);
            session.ToggleLock(right);
            session.ToggleLock(wrong);
            session.StartSolver();
            Run(session);

            AssertSolution(session);
            Assert.IsTrue(right.IsLocked);
            Assert.IsFalse(wrong.IsLocked);
        }

        [Test]
        public void Solver_StartsAtTheServerAndSpreads()
        {
            GameSession session = Start(SkillLevel.Expert, 5);
            for (int i = 0; i < 40; i++)
                session.Tick(0.05f);

            // Every turned cell must touch the network that is already lit.
            int turned = 0;
            session.SolverTurned += cell =>
            {
                turned++;
                bool touches = cell.IsServer || Board.Sides.Any(side =>
                    session.Solution[cell.X, cell.Y].Has(side)
                    && session.Board.GetNeighbor(cell, side).IsConnected);
                Assert.IsTrue(touches, $"{cell.X} {cell.Y}");
            };
            session.StartSolver();
            Run(session);
            Assert.Greater(turned, 0);
        }

        [Test]
        public void Player_WaitsForTheSolver_AndPlaysAfterStopping()
        {
            GameSession session = Start(SkillLevel.Novice, 3);
            Cell cell = session.Board.Cells.First(item => !item.IsEmpty);
            session.StartSolver();
            Assert.IsFalse(session.TurnCell(cell, 1));
            Assert.IsFalse(session.ToggleLock(cell));

            session.StopSolver();
            Assert.IsTrue(session.TurnCell(cell, 1));
            Assert.IsTrue(session.SolverUsed, "It is still not worth a record");
        }

        [Test]
        public void Pause_StopsTheSolverToo()
        {
            GameSession session = Start(SkillLevel.Novice, 3);
            session.StartSolver();
            session.Pause();
            int turned = 0;
            session.SolverTurned += _ => turned++;
            for (int i = 0; i < 50; i++)
                session.Tick(0.1f);
            Assert.AreEqual(0, turned);

            session.Resume();
            Run(session);
            AssertSolution(session);
        }

        [Test]
        public void HugeBoard_StillTakesAboutAMinuteAndAHalf()
        {
            var session = new GameSession();
            session.StartGame(SkillLevel.Insane, 40, 40, new Random(1));
            session.StartSolver();
            Assert.Less(Run(session), 95f);
            AssertSolution(session);
        }

        [Test]
        public void NewOrRestoredGame_HasNoSolver()
        {
            GameSession session = Start(SkillLevel.Novice, 3);
            session.StartSolver();
            SavedGame saved = session.Save();
            Assert.IsTrue(session.Restore(saved));
            Assert.IsFalse(session.IsSolving);
            Assert.IsTrue(session.SolverUsed);

            session.StartSolver();
            session.StartGame(SkillLevel.Novice, true, new Random(4));
            Assert.IsFalse(session.IsSolving);
            Assert.IsFalse(session.SolverUsed);
        }
    }
}
