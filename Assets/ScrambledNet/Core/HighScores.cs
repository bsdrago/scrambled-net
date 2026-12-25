// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from NetScramble.java:
// https://github.com/SilentServices/Scrambled-Net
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
    /// The two records of one level and board size: fewest clicks and shortest time.
    /// They may come from different games.
    /// </summary>
    [Serializable]
    public sealed class HighScore
    {
        public int level;
        public int shortSide;     // 5 x 10 and 10 x 5 are the same board, lying or standing.
        public int longSide;
        public int clicks;
        public float time;

        public SkillLevel Level => (SkillLevel)level;
        public int CellCount => shortSide * longSide;

        public bool IsLevelSize
        {
            get
            {
                BoardSize size = BoardSize.For(Level);
                return shortSide == size.Minor && longSide == size.Major;
            }
        }

        public bool IsValid => Enum.IsDefined(typeof(SkillLevel), level)
            && shortSide >= BoardSize.Minimum && shortSide <= longSide && longSide <= BoardSize.Maximum
            && clicks > 0 && time > 0f && !float.IsInfinity(time);
    }

    [Flags]
    public enum NewRecord { None = 0, Clicks = 1, Time = 2, Both = Clicks | Time }

    /// <summary>All the records of the player.</summary>
    [Serializable]
    public sealed class HighScores
    {
        public List<HighScore> scores = new List<HighScore>();

        // Null means that this board was never solved.
        public HighScore Find(SkillLevel level, int width, int height)
        {
            int shortSide = Math.Min(width, height);
            int longSide = Math.Max(width, height);
            return scores.Find(score => score.Level == level
                && score.shortSide == shortSide && score.longSide == longSide);
        }

        // Keeps what the solved game improved, and tells what that was.
        public NewRecord Add(GameSession session)
        {
            // The scramble itself may solve a small board, without any click.
            if (!session.IsSolved || session.SolverUsed || session.Clicks == 0)
                return NewRecord.None;

            Board board = session.Board;
            HighScore score = Find(session.Level, board.Width, board.Height);
            if (score == null)
            {
                scores.Add(new HighScore
                {
                    level = (int)session.Level,
                    shortSide = Math.Min(board.Width, board.Height),
                    longSide = Math.Max(board.Width, board.Height),
                    clicks = session.Clicks,
                    time = session.ElapsedTime
                });
                return NewRecord.Both;
            }

            NewRecord improved = NewRecord.None;
            if (session.Clicks < score.clicks)
            {
                score.clicks = session.Clicks;
                improved |= NewRecord.Clicks;
            }
            if (session.ElapsedTime < score.time)
            {
                score.time = session.ElapsedTime;
                improved |= NewRecord.Time;
            }
            return improved;
        }

        // The sizes of the levels come first, from Novice to Insane.
        // The others go from the smallest to the largest board.
        public List<HighScore> GetSorted()
        {
            var sorted = new List<HighScore>(scores);
            sorted.Sort(Compare);
            return sorted;
        }

        static int Compare(HighScore a, HighScore b)
        {
            if (a.IsLevelSize != b.IsLevelSize)
                return a.IsLevelSize ? -1 : 1;
            if (!a.IsLevelSize && a.CellCount != b.CellCount)
                return a.CellCount.CompareTo(b.CellCount);
            if (!a.IsLevelSize && a.shortSide != b.shortSide)
                return a.shortSide.CompareTo(b.shortSide);
            return a.level.CompareTo(b.level);
        }

        public void Clear() => scores.Clear();

        // The text may come from another version of the game, or be damaged.
        public void Repair()
        {
            scores ??= new List<HighScore>();
            scores.RemoveAll(score => score == null || !score.IsValid);
        }
    }
}
