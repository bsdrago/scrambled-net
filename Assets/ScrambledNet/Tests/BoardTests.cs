// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Linq;
using NUnit.Framework;
using ScrambledNet.Core;

namespace ScrambledNet.Tests
{
    public class BoardTests
    {
        [TestCase(Direction.Left, 1, 2)]
        [TestCase(Direction.Right, 3, 2)]
        [TestCase(Direction.Up, 2, 1)]
        [TestCase(Direction.Down, 2, 3)]
        public void Neighbor_InTheMiddle(Direction side, int x, int y)
        {
            var board = new Board(5, 5, false);
            Assert.That(board.GetNeighbor(board[2, 2], side), Is.SameAs(board[x, y]));
        }

        [TestCase(0, 0, Direction.Left)]
        [TestCase(0, 0, Direction.Up)]
        [TestCase(6, 5, Direction.Right)]
        [TestCase(6, 5, Direction.Down)]
        public void Neighbor_PastTheEdge_IsNull(int x, int y, Direction side)
        {
            var board = new Board(7, 6, false);
            Assert.That(board.GetNeighbor(board[x, y], side), Is.Null);
        }

        [TestCase(0, 0, Direction.Left, 16, 0)]
        [TestCase(0, 0, Direction.Up, 0, 9)]
        [TestCase(16, 9, Direction.Right, 0, 9)]
        [TestCase(16, 9, Direction.Down, 16, 0)]
        public void Neighbor_WithWrap_IsOnTheOtherSide(int x, int y, Direction side, int nx, int ny)
        {
            var board = new Board(17, 10, true);
            Assert.That(board.GetNeighbor(board[x, y], side), Is.SameAs(board[nx, ny]));
        }

        // Any size must work, because the sizes will change for larger screens.
        [Test]
        public void GoingAndComingBack_ReturnsToTheSameCell(
            [Values(2, 7, 30)] int width, [Values(2, 10, 21)] int height, [Values] bool wraps)
        {
            var board = new Board(width, height, wraps);
            Assert.That(board.Cells.Count(), Is.EqualTo(width * height));

            foreach (Cell cell in board.Cells)
            {
                foreach (Direction side in Board.Sides)
                {
                    Cell neighbor = board.GetNeighbor(cell, side);
                    if (neighbor != null)
                        Assert.That(board.GetNeighbor(neighbor, side.Opposite()), Is.SameAs(cell));
                    else
                        Assert.That(wraps, Is.False);
                }
            }
        }

        [TestCase(SkillLevel.Novice, 7, 6, false, 9)]
        [TestCase(SkillLevel.Normal, 11, 8, false, 9)]
        [TestCase(SkillLevel.Expert, 15, 8, false, 9)]
        [TestCase(SkillLevel.Master, 17, 10, true, 9)]
        [TestCase(SkillLevel.Insane, 17, 10, true, 3)]
        public void Levels_MatchTheOriginalGame(
            SkillLevel level, int major, int minor, bool hard, int blindFrom)
        {
            BoardSize size = BoardSize.For(level);
            LevelRules rules = LevelRules.For(level);
            Assert.That(size.Major, Is.EqualTo(major));
            Assert.That(size.Minor, Is.EqualTo(minor));
            Assert.That(rules.Wraps, Is.EqualTo(hard));
            Assert.That(rules.AllowsThirdBranch, Is.EqualTo(hard));
            Assert.That(rules.BlindFrom, Is.EqualTo(blindFrom));
        }
    }
}
