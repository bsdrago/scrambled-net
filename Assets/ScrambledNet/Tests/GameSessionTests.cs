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
    public class GameSessionTests
    {
        static GameSession NewGame(SkillLevel level = SkillLevel.Novice, int seed = 3)
        {
            var session = new GameSession();
            session.StartGame(level, false, new Random(seed));
            FinishTurns(session);
            return session;
        }

        // One second, in small steps like real frames.
        static void FinishTurns(GameSession session)
        {
            for (int i = 0; i < 20; i++)
                session.Tick(0.05f);
        }

        static Cell[] UsedCells(GameSession session)
        {
            return session.Board.Cells.Where(cell => !cell.IsEmpty).ToArray();
        }

        static void Solve(GameSession session)
        {
            foreach (Cell cell in UsedCells(session))
            {
                Direction target = session.Solution[cell.X, cell.Y];
                for (Direction d = cell.Connections; d != target; d = d.RotateClockwise())
                    session.TurnCell(cell, 1);
            }
            FinishTurns(session);
        }

        [Test]
        public void NewGame_StartsFromZero()
        {
            var session = new GameSession();
            Assert.That(session.State, Is.EqualTo(GameState.Ready));

            session.StartGame(SkillLevel.Novice, false, new Random(3));
            Assert.That(session.State, Is.EqualTo(GameState.Running));
            Assert.That(session.Clicks, Is.Zero);
            Assert.That(session.ElapsedTime, Is.Zero);
            Assert.That(session.IsSolved, Is.False);
        }

        [Test]
        public void Portrait_SwapsWidthAndHeight()
        {
            var session = new GameSession();
            session.StartGame(SkillLevel.Normal, true, new Random(1));
            Assert.That(session.Board.Width, Is.EqualTo(8));
            Assert.That(session.Board.Height, Is.EqualTo(11));
        }

        [Test]
        public void RepeatedTaps_OnTheSameCell_CountOnce()
        {
            GameSession session = NewGame();
            Cell[] cells = UsedCells(session);

            session.TurnCell(cells[0], 1);
            session.TurnCell(cells[0], 1);
            session.TurnCell(cells[0], 1);
            Assert.That(session.Clicks, Is.EqualTo(1));

            session.TurnCell(cells[1], 1);
            session.TurnCell(cells[0], 1);
            Assert.That(session.Clicks, Is.EqualTo(3));
        }

        [Test]
        public void LockedCell_DoesNotTurn()
        {
            GameSession session = NewGame();
            Cell cell = UsedCells(session)[0];

            Assert.That(session.ToggleLock(cell), Is.True);
            Assert.That(session.TurnCell(cell, 1), Is.False);
            Assert.That(cell.IsTurning, Is.False);
            Assert.That(session.Clicks, Is.Zero);

            session.ToggleLock(cell);
            Assert.That(session.TurnCell(cell, 1), Is.True);
        }

        [Test]
        public void EmptyCell_DoesNotTurnOrLock()
        {
            GameSession session = NewGame();
            Cell cell = session.Board[0, 0];
            cell.Connections = Direction.None;
            Assert.That(session.TurnCell(cell, 1), Is.False);
            Assert.That(session.ToggleLock(cell), Is.False);
            Assert.That(session.Clicks, Is.Zero);
        }

        [Test]
        public void Pause_StopsTheClockAndTheCells()
        {
            GameSession session = NewGame();
            Cell cell = UsedCells(session)[0];
            float time = session.ElapsedTime;

            session.Pause();
            session.Tick(5f);
            Assert.That(session.ElapsedTime, Is.EqualTo(time));
            Assert.That(session.TurnCell(cell, 1), Is.False);
            Assert.That(session.ToggleLock(cell), Is.False);

            session.Resume();
            session.Tick(1f);
            Assert.That(session.ElapsedTime, Is.EqualTo(time + 1f).Within(0.001f));
            Assert.That(session.TurnCell(cell, 1), Is.True);
        }

        [Test]
        public void Victory_IsAnnouncedOnce([Values] SkillLevel level)
        {
            GameSession session = NewGame(level);
            int announcements = 0;
            session.Solved += () => announcements++;

            Solve(session);
            Assert.That(session.IsSolved, Is.True);
            Assert.That(announcements, Is.EqualTo(1));
            Assert.That(session.Board.Cells.Any(cell => cell.IsBlind), Is.False);

            // The player may keep playing, but the result no longer changes.
            int clicks = session.Clicks;
            float time = session.ElapsedTime;
            Cell used = UsedCells(session)[0];
            for (int i = 0; i < 4; i++)
                session.TurnCell(used, 1);
            FinishTurns(session);
            Assert.That(announcements, Is.EqualTo(1));
            Assert.That(session.Clicks, Is.EqualTo(clicks));
            Assert.That(session.ElapsedTime, Is.EqualTo(time));
        }

        [Test]
        public void NewConnection_IsAnnounced()
        {
            GameSession session = NewGame();
            int announcements = 0;
            session.ConnectionMade += () => announcements++;
            Solve(session);
            Assert.That(announcements, Is.GreaterThan(0));
        }

        [Test]
        public void SecondGame_ForgetsTheFirst()
        {
            GameSession session = NewGame();
            Solve(session);
            session.StartGame(SkillLevel.Novice, false, new Random(4));
            Assert.That(session.IsSolved, Is.False);
            Assert.That(session.Clicks, Is.Zero);
            Assert.That(session.ElapsedTime, Is.Zero);
        }

        [TestCase(BoardSize.Minimum, BoardSize.Minimum)]
        [TestCase(BoardSize.Minimum, 12)]
        [TestCase(BoardSize.Maximum, BoardSize.Maximum)]
        public void StartGame_WithAnySize_KeepsTheRulesOfTheLevel(int width, int height)
        {
            var session = new GameSession();
            session.StartGame(SkillLevel.Insane, width, height, new Random(5));

            Assert.AreEqual(width, session.Board.Width);
            Assert.AreEqual(height, session.Board.Height);
            Assert.AreEqual(SkillLevel.Insane, session.Level);
            Assert.IsNotNull(session.Board.GetNeighbor(session.Board[0, 0], Direction.Left));
            Assert.AreEqual(GameState.Running, session.State);
        }
    }
}
