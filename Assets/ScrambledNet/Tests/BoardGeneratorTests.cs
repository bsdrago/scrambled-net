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

namespace ScrambledNet.Tests
{
    public class BoardGeneratorTests
    {
        const int Seeds = 100;

        static Board NewNetwork(SkillLevel level, int seed, bool scramble = false)
        {
            LevelRules rules = LevelRules.For(level);
            BoardSize size = BoardSize.For(level);
            var board = new Board(size.Major, size.Minor, rules.Wraps);
            var generator = new BoardGenerator(new Random(seed));
            generator.Generate(board, rules);
            if (scramble)
                generator.Scramble(board, rules);
            return board;
        }

        static Direction[] CopyConnections(Board board)
        {
            return board.Cells.Select(cell => cell.Connections).ToArray();
        }

        [Test]
        public void Network_FillsMostOfTheBoard([Values] SkillLevel level)
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                Board board = NewNetwork(level, seed);
                int minimum = (int)(board.Width * board.Height * 0.85f);
                Assert.That(board.Cells.Count(cell => !cell.IsEmpty),
                    Is.GreaterThanOrEqualTo(minimum), $"seed {seed}");
            }
        }

        [Test]
        public void Cables_AlwaysMatchTheNeighbor([Values] SkillLevel level)
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                Board board = NewNetwork(level, seed);
                foreach (Cell cell in board.Cells)
                {
                    foreach (Direction side in Board.Sides.Where(side => cell.Connections.Has(side)))
                    {
                        Cell neighbor = board.GetNeighbor(cell, side);
                        Assert.That(neighbor, Is.Not.Null, $"seed {seed}");
                        Assert.That(neighbor.Connections.Has(side.Opposite()), Is.True, $"seed {seed}");
                    }
                }
            }
        }

        // A tree reaches every cell and has one link less than cells.
        [Test]
        public void Network_IsATree([Values] SkillLevel level)
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                Board board = NewNetwork(level, seed);
                int used = board.Cells.Count(cell => !cell.IsEmpty);
                int cableEnds = board.Cells.Sum(cell => cell.Connections.CountConnections());
                Assert.That(cableEnds / 2, Is.EqualTo(used - 1), $"seed {seed}");
                Assert.That(CountReached(board), Is.EqualTo(used), $"seed {seed}");
            }
        }

        static int CountReached(Board board)
        {
            var reached = new HashSet<Cell> { board.Server };
            var pending = new Queue<Cell>(reached);
            while (pending.Count > 0)
            {
                Cell cell = pending.Dequeue();
                foreach (Direction side in Board.Sides)
                {
                    if (cell.Connections.Has(side) && reached.Add(board.GetNeighbor(cell, side)))
                        pending.Enqueue(board.GetNeighbor(cell, side));
                }
            }
            return reached.Count;
        }

        [Test]
        public void Network_HasOneServer([Values] SkillLevel level)
        {
            Board board = NewNetwork(level, 1);
            Assert.That(board.Cells.Single(cell => cell.IsServer), Is.SameAs(board.Server));
        }

        [Test]
        public void SameSeed_CreatesTheSameBoard()
        {
            Direction[] first = CopyConnections(NewNetwork(SkillLevel.Master, 42));
            Assert.That(CopyConnections(NewNetwork(SkillLevel.Master, 42)), Is.EqualTo(first));
            Assert.That(CopyConnections(NewNetwork(SkillLevel.Master, 43)), Is.Not.EqualTo(first));
        }

        [Test]
        public void Scramble_TurnsCellsButKeepsTheirCables([Values] SkillLevel level)
        {
            Board solved = NewNetwork(level, 7);
            Board scrambled = NewNetwork(level, 7, scramble: true);
            Assert.That(scrambled.Cells.Any(cell => cell.IsTurning), Is.True);

            // The longest turn is half a turn.
            foreach (Cell cell in scrambled.Cells)
            {
                cell.Tick(Cell.DefaultTurnDuration);
                cell.Tick(Cell.DefaultTurnDuration);
                Assert.That(cell.IsTurning, Is.False);
            }

            Assert.That(CopyConnections(scrambled), Is.Not.EqualTo(CopyConnections(solved)));
            Assert.That(scrambled.Cells.Select(cell => cell.Connections.CountConnections()),
                Is.EqualTo(solved.Cells.Select(cell => cell.Connections.CountConnections())));
        }

        [Test]
        public void OnlyInsane_HidesCellsWithManyCables([Values] SkillLevel level)
        {
            Board board = NewNetwork(level, 7, scramble: true);
            foreach (Cell cell in board.Cells)
            {
                bool hidden = level == SkillLevel.Insane && cell.Connections.CountConnections() >= 3;
                Assert.That(cell.IsBlind, Is.EqualTo(hidden));
            }
        }
    }
}
