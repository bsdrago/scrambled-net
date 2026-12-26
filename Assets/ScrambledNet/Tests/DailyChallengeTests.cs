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
using UnityEngine;

namespace ScrambledNet.Tests
{
    public class DailyChallengeTests
    {
        const int Day = 20261225;

        static GameSession Start(int day, SkillLevel level = SkillLevel.Normal)
        {
            var session = new GameSession();
            session.StartDaily(day, level, DailyChallenge.GetOfflineSeed(day));
            return session;
        }

        [Test]
        public void Day_IsTheDateInUtc()
        {
            Assert.AreEqual(Day, DailyChallenge.GetDay(new DateTime(2026, 12, 25, 23, 59, 59, DateTimeKind.Utc)));
            Assert.IsTrue(DailyChallenge.IsDay(20280229));
        }

        [TestCase(0)]
        [TestCase(-20261225)]
        [TestCase(20261301)]
        [TestCase(20270229)]
        [TestCase(20261200)]
        public void WrongDays_AreRefused(int day)
        {
            Assert.IsFalse(DailyChallenge.IsDay(day));
        }

        // If this test fails, players with different versions no longer have the same board.
        [Test]
        public void Board_NeverChanges()
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (int cell in Start(Day).Save().startCells)
                    hash = (hash ^ (uint)cell) * 16777619;
                Assert.AreEqual(3416820245u, hash);
            }
        }

        // A year of boards: none repeats, and none is solved by the scramble itself.
        [Test]
        public void EveryDay_HasAnotherBoardThatNeedsThePlayer([Values] SkillLevel level)
        {
            var boards = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 366; i++)
            {
                int day = DailyChallenge.GetDay(new DateTime(2026, 12, 25).AddDays(i));
                GameSession session = Start(day, level);
                Assert.IsTrue(boards.Add(string.Join(",", session.Save().startCells)));
                for (int frame = 0; frame < 40; frame++)
                    session.Tick(0.05f);
                Assert.IsFalse(session.IsSolved, day.ToString());
            }
        }

        [Test]
        public void SavedGame_KeepsTheDay()
        {
            var session = new GameSession();
            Assert.IsTrue(session.Restore(JsonUtility.FromJson<SavedGame>(JsonUtility.ToJson(Start(Day).Save()))));
            Assert.AreEqual(Day, session.Day);
            session.StartGame(SkillLevel.Novice, true, new System.Random(1));
            Assert.IsFalse(session.IsDaily);
        }

        [Test]
        public void Solver_DoesNotPlayTheChallenge()
        {
            GameSession session = Start(Day);
            session.StartSolver();
            Assert.IsFalse(session.IsSolving);
            Assert.IsFalse(session.SolverUsed);
        }

        [Test]
        public void OnlyTheRealBoard_IsAccepted()
        {
            SavedGame saved = Start(Day).Save();
            Assert.IsTrue(DailyChallenge.HasTrueBoard(saved, Day));

            Assert.IsFalse(DailyChallenge.HasTrueBoard(saved, Day + 1));
            saved.day = 20261301;
            Assert.IsFalse(DailyChallenge.HasTrueBoard(saved, Day));
            saved.day = 0;
            Assert.IsFalse(DailyChallenge.HasTrueBoard(saved, Day));

            saved = Start(Day).Save();
            int first = Array.FindIndex(saved.startCells, cell => (cell & 15) != 0);
            saved.startCells[first] ^= 1 << 10;
            Assert.IsFalse(DailyChallenge.HasTrueBoard(saved, Day));
        }

        static SavedGame CreateDaily(long seed)
        {
            var session = new GameSession();
            session.StartDaily(20261226, SkillLevel.Normal, seed);
            return session.Save();
        }

        [Test]
        public void ResultOnTheRealBoard_TakesThePlaceOfTheOther()
        {
            SavedGame real = CreateDaily(77), other = CreateDaily(20261226);
            Assert.IsTrue(DailyChallenge.CanKeep(real, null, 77));
            Assert.IsTrue(DailyChallenge.CanKeep(other, null, null));
            Assert.IsTrue(DailyChallenge.CanKeep(real, other, 77));
            Assert.IsFalse(DailyChallenge.CanKeep(real, real, 77), "Only the first one counts");
            Assert.IsFalse(DailyChallenge.CanKeep(other, real, 77));
            Assert.IsFalse(DailyChallenge.CanKeep(other, other, 77));
            Assert.IsFalse(DailyChallenge.CanKeep(other, other, null), "Nobody knows the real board yet");
        }

        [Test]
        public void OpenedBoard_HasNotBegun()
        {
            var session = new GameSession();
            session.StartDaily(20261226, SkillLevel.Normal, 77);
            session.Tick(5f);
            Assert.IsFalse(session.Save().HasBegun);
            session.ToggleLock(session.Board[0, 0]);
            Assert.IsTrue(session.Save().HasBegun);
        }
    }
}
