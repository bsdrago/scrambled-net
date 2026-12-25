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
using System.Linq;
using NUnit.Framework;
using ScrambledNet.Core;
using UnityEngine;
using Random = System.Random;

namespace ScrambledNet.Tests
{
    public class SavedGameTests
    {
        static GameSession NewGame(SkillLevel level, int seed = 3)
        {
            var session = new GameSession();
            session.StartGame(level, false, new Random(seed));
            FinishTurns(session);
            return session;
        }

        static void FinishTurns(GameSession session)
        {
            for (int i = 0; i < 100; i++)
                session.Tick(0.1f);
        }

        // Goes through the text, as the real game does.
        static GameSession Reopen(GameSession session)
        {
            string json = JsonUtility.ToJson(session.Save());
            var reopened = new GameSession();
            Assert.IsTrue(reopened.Restore(JsonUtility.FromJson<SavedGame>(json)));
            return reopened;
        }

        static void AssertSameBoard(GameSession expected, GameSession actual)
        {
            Assert.AreEqual(expected.Board.Width, actual.Board.Width);
            Assert.AreEqual(expected.Board.Height, actual.Board.Height);
            Assert.AreEqual(expected.Board.Wraps, actual.Board.Wraps);
            foreach (Cell cell in expected.Board.Cells)
            {
                Cell other = actual.Board[cell.X, cell.Y];
                Assert.AreEqual(cell.Connections, other.Connections);
                Assert.AreEqual(cell.IsServer, other.IsServer);
                Assert.AreEqual(cell.IsLocked, other.IsLocked);
                Assert.AreEqual(cell.IsBlind, other.IsBlind);
                Assert.AreEqual(cell.IsConnected, other.IsConnected);
                Assert.AreEqual(expected.Solution[cell.X, cell.Y], actual.Solution[cell.X, cell.Y]);
            }
        }

        [Test]
        public void Reopening_KeepsEverything([Values] SkillLevel level)
        {
            GameSession session = NewGame(level);
            Cell[] cells = session.Board.Cells.Where(c => !c.IsEmpty).Take(3).ToArray();
            session.ToggleLock(cells[0]);
            session.TurnCell(cells[1], 1);
            session.TurnCell(cells[2], -1);
            FinishTurns(session);
            session.SolverUsed = true;

            GameSession reopened = Reopen(session);

            AssertSameBoard(session, reopened);
            Assert.AreEqual(level, reopened.Level);
            Assert.AreEqual(2, reopened.Clicks);
            Assert.AreEqual(session.ElapsedTime, reopened.ElapsedTime, 0.001f);
            Assert.IsTrue(reopened.SolverUsed);
            Assert.AreEqual(GameState.Running, reopened.State);
        }

        [Test]
        public void TurnsInProgress_FinishAfterReopening([Values(-3, -2, -1, 1, 2, 3, 5)] int turns)
        {
            GameSession session = NewGame(SkillLevel.Novice);
            session.TurnCell(session.Board.Cells.First(c => !c.IsEmpty), turns);
            session.Tick(0.1f);

            GameSession reopened = Reopen(session);
            FinishTurns(session);
            FinishTurns(reopened);

            AssertSameBoard(session, reopened);
        }

        [Test]
        public void ReopeningDuringTheScramble_KeepsTheBoard()
        {
            var session = new GameSession();
            session.StartGame(SkillLevel.Expert, false, new Random(5));

            GameSession reopened = Reopen(session);
            FinishTurns(session);
            FinishTurns(reopened);

            AssertSameBoard(session, reopened);
        }

        [Test]
        public void LastClickedCell_StillCountsOnce()
        {
            GameSession session = NewGame(SkillLevel.Novice);
            Cell cell = session.Board.Cells.First(c => !c.IsEmpty);
            session.TurnCell(cell, 1);

            GameSession reopened = Reopen(session);
            reopened.TurnCell(reopened.Board[cell.X, cell.Y], 1);

            Assert.AreEqual(1, reopened.Clicks);
        }

        [Test]
        public void ReopenedGame_CanBeWon()
        {
            GameSession reopened = Reopen(NewGame(SkillLevel.Novice));
            int wins = 0;
            reopened.Solved += () => wins++;
            foreach (Cell cell in reopened.Board.Cells.Where(c => !c.IsEmpty))
            {
                for (int i = 0; i < 4 && cell.Connections != reopened.Solution[cell.X, cell.Y]; i++)
                {
                    reopened.TurnCell(cell, 1);
                    reopened.Tick(0.3f);
                }
            }

            Assert.AreEqual(1, wins);
        }

        [Test]
        public void DamagedGame_IsRefused_AndChangesNothing()
        {
            var damages = new Action<SavedGame>[]
            {
                s => s.version = 99,
                s => s.level = 7,
                s => s.width = 0,
                s => s.height = 1000,
                s => s.cells = null,
                s => s.cells = new int[3],
                s => s.server = 9999,
                s => s.lastClicked = -2,
                s => s.clicks = -1,
                s => s.elapsedTime = float.NaN
            };
            GameSession session = NewGame(SkillLevel.Novice);
            Board board = session.Board;

            Assert.IsFalse(session.Restore(null));
            foreach (Action<SavedGame> damage in damages)
            {
                SavedGame saved = session.Save();
                damage(saved);
                Assert.IsFalse(session.Restore(saved));
            }
            Assert.AreSame(board, session.Board);
        }

        [Test]
        public void LargestBoard_StaysSmallAsText()
        {
            var session = new GameSession();
            session.StartGame(SkillLevel.Insane, BoardSize.Maximum, BoardSize.Maximum, new Random(1));

            Assert.Less(JsonUtility.ToJson(session.Save()).Length, 20000);
        }
    }
}
