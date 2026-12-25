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
    public class HighScoresTests
    {
        // Solves a real board, one tap at a time, so that clicks and time come from the rules.
        static GameSession Solve(SkillLevel level, int width, int height, int seed = 42, float wait = 0f)
        {
            var session = new GameSession();
            session.StartGame(level, width, height, new Random(seed));
            while (session.Board.Cells.Any(cell => cell.IsTurning))
                session.Tick(0.3f);
            foreach (Cell cell in session.Board.Cells)
            {
                while (!session.IsSolved && cell.Connections != session.Solution[cell.X, cell.Y])
                {
                    session.TurnCell(cell, 1);
                    session.Tick(0.3f + wait);
                }
            }
            Assert.IsTrue(session.IsSolved);
            Assert.Greater(session.Clicks, 0);
            return session;
        }

        static HighScore Score(SkillLevel level, int shortSide, int longSide, int clicks = 9, float time = 9f)
        {
            return new HighScore
            {
                level = (int)level, shortSide = shortSide, longSide = longSide, clicks = clicks, time = time
            };
        }

        [Test]
        public void Add_FirstVictory_KeepsBoth()
        {
            var highScores = new HighScores();
            GameSession session = Solve(SkillLevel.Novice, 7, 6);

            Assert.AreEqual(NewRecord.Both, highScores.Add(session));
            HighScore score = highScores.Find(SkillLevel.Novice, 7, 6);
            Assert.AreEqual(session.Clicks, score.clicks);
            Assert.AreEqual(session.ElapsedTime, score.time);
            Assert.IsTrue(score.IsLevelSize);
        }

        [Test]
        public void Add_StandingAndLyingBoards_ShareTheRecord()
        {
            var highScores = new HighScores();
            highScores.Add(Solve(SkillLevel.Novice, 10, 5));
            highScores.Add(Solve(SkillLevel.Novice, 5, 10));

            Assert.AreEqual(1, highScores.scores.Count);
            Assert.AreEqual(5, highScores.scores[0].shortSide);
            Assert.AreEqual(10, highScores.scores[0].longSide);
        }

        [Test]
        public void Add_SameCellCountOrOtherLevel_AreSeparate()
        {
            var highScores = new HighScores();
            highScores.Add(Solve(SkillLevel.Novice, 8, 8));
            highScores.Add(Solve(SkillLevel.Novice, 4, 16));
            highScores.Add(Solve(SkillLevel.Insane, 8, 8));

            Assert.AreEqual(3, highScores.scores.Count);
        }

        [Test]
        public void Add_ImprovesEachRecordAlone()
        {
            GameSession session = Solve(SkillLevel.Novice, 7, 6);
            var highScores = new HighScores();
            HighScore score = Score(SkillLevel.Novice, 6, 7, session.Clicks + 1, session.ElapsedTime - 1f);
            highScores.scores.Add(score);
            float oldTime = score.time;

            Assert.AreEqual(NewRecord.Clicks, highScores.Add(session));
            Assert.AreEqual(session.Clicks, score.clicks);
            Assert.AreEqual(oldTime, score.time);

            score.clicks = session.Clicks - 1;
            score.time = session.ElapsedTime + 1f;
            Assert.AreEqual(NewRecord.Time, highScores.Add(session));
            Assert.AreEqual(session.Clicks - 1, score.clicks);
            Assert.AreEqual(session.ElapsedTime, score.time);
        }

        [Test]
        public void Add_EqualOrWorse_IsNotARecord()
        {
            var highScores = new HighScores();
            highScores.Add(Solve(SkillLevel.Novice, 7, 6));

            Assert.AreEqual(NewRecord.None, highScores.Add(Solve(SkillLevel.Novice, 7, 6)));
            Assert.AreEqual(NewRecord.None, highScores.Add(Solve(SkillLevel.Novice, 7, 6, wait: 1f)));
        }

        [Test]
        public void Add_SolverOrUnsolved_DoesNotCount()
        {
            var highScores = new HighScores();
            GameSession session = Solve(SkillLevel.Novice, 7, 6);
            session.SolverUsed = true;
            Assert.AreEqual(NewRecord.None, highScores.Add(session));

            var unsolved = new GameSession();
            unsolved.StartGame(SkillLevel.Novice, 7, 6, new Random(42));
            Assert.AreEqual(NewRecord.None, highScores.Add(unsolved));
            Assert.IsEmpty(highScores.scores);
        }

        [Test]
        public void GetSorted_LevelsFirst_ThenByCellCount()
        {
            var highScores = new HighScores();
            highScores.scores.Add(Score(SkillLevel.Novice, 8, 8));
            highScores.scores.Add(Score(SkillLevel.Insane, 10, 17));
            highScores.scores.Add(Score(SkillLevel.Insane, 5, 10));
            highScores.scores.Add(Score(SkillLevel.Novice, 4, 16));
            highScores.scores.Add(Score(SkillLevel.Novice, 5, 10));
            highScores.scores.Add(Score(SkillLevel.Novice, 6, 7));
            highScores.scores.Add(Score(SkillLevel.Master, 10, 17));

            string order = string.Join(", ", highScores.GetSorted()
                .Select(score => $"{score.Level} {score.shortSide}x{score.longSide}"));
            Assert.AreEqual("Novice 6x7, Master 10x17, Insane 10x17, Novice 5x10, Insane 5x10, "
                + "Novice 4x16, Novice 8x8", order);
        }

        [Test]
        public void Clear_ForgetsEveryBoard()
        {
            var highScores = new HighScores();
            highScores.scores.Add(Score(SkillLevel.Novice, 5, 10));
            highScores.scores.Add(Score(SkillLevel.Insane, 8, 8));
            highScores.Clear();
            Assert.IsEmpty(highScores.scores);
            Assert.IsNull(highScores.Find(SkillLevel.Novice, 5, 10));
        }

        [Test]
        public void Repair_RemovesOnlyWhatIsDamaged()
        {
            var highScores = new HighScores();
            highScores.scores.Add(null);
            highScores.scores.Add(Score((SkillLevel)9, 5, 10));
            highScores.scores.Add(Score(SkillLevel.Novice, 10, 5));
            highScores.scores.Add(Score(SkillLevel.Novice, 5, 41));
            highScores.scores.Add(Score(SkillLevel.Novice, 5, 10, 0));
            highScores.scores.Add(Score(SkillLevel.Novice, 5, 10, 9, float.NaN));
            highScores.scores.Add(Score(SkillLevel.Novice, 5, 10));
            highScores.Repair();
            Assert.AreEqual(1, highScores.scores.Count);

            highScores.scores = null;
            highScores.Repair();
            Assert.IsEmpty(highScores.scores);
        }
    }
}
