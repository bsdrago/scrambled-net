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
    public class NetworkTracerTests
    {
        const Direction Left = Direction.Left;
        const Direction Down = Direction.Down;
        const Direction Right = Direction.Right;
        const Direction Up = Direction.Up;

        // Builds a board from its rows. The server is the first cell.
        static Board NewBoard(bool wraps, params Direction[][] rows)
        {
            var board = new Board(rows[0].Length, rows.Length, wraps);
            foreach (Cell cell in board.Cells)
                cell.Connections = rows[cell.Y][cell.X];
            board.Server.IsServer = true;
            return board;
        }

        // Server - straight cable - terminal.
        static Board NewLine()
        {
            return NewBoard(false, new[] { Right, Left | Right, Left });
        }

        static void FinishTurn(Cell cell)
        {
            while (cell.IsTurning)
                cell.Tick(Cell.DefaultTurnDuration);
        }

        [Test]
        public void Signal_ReachesTheTerminal()
        {
            Board board = NewLine();
            Assert.That(NetworkTracer.UpdateConnections(board), Is.True);
            Assert.That(board.Cells.All(cell => cell.IsConnected), Is.True);
            Assert.That(NetworkTracer.IsSolved(board), Is.True);
        }

        [Test]
        public void TurningTheMiddleCell_CutsAndRestoresTheSignal()
        {
            Board board = NewLine();
            Cell middle = board[1, 0];
            Cell terminal = board[2, 0];
            NetworkTracer.UpdateConnections(board);

            // While it turns, the signal is already cut.
            middle.Turn(1);
            Assert.That(NetworkTracer.UpdateConnections(board), Is.False);
            Assert.That(board.Server.IsConnected, Is.True);
            Assert.That(middle.IsConnected, Is.False);
            Assert.That(terminal.IsConnected, Is.False);

            // Now it is vertical, so the cables do not meet.
            FinishTurn(middle);
            NetworkTracer.UpdateConnections(board);
            Assert.That(NetworkTracer.IsSolved(board), Is.False);
            Assert.That(NetworkTracer.CountUnusedCells(board), Is.EqualTo(2));

            middle.Turn(1);
            FinishTurn(middle);
            Assert.That(NetworkTracer.UpdateConnections(board), Is.True);
            Assert.That(NetworkTracer.IsSolved(board), Is.True);
        }

        [Test]
        public void BothCables_MustMeet()
        {
            // The server points to its neighbor, but the neighbor points down.
            Board board = NewBoard(false, new[] { Right, Down });
            NetworkTracer.UpdateConnections(board);
            Assert.That(board[1, 0].IsConnected, Is.False);
        }

        [Test]
        public void TurningServer_CutsEverything()
        {
            Board board = NewLine();
            board.Server.Turn(1);
            NetworkTracer.UpdateConnections(board);
            Assert.That(board.Cells.Any(cell => cell.IsConnected), Is.False);
            Assert.That(NetworkTracer.IsSolved(board), Is.False);
        }

        [Test]
        public void NothingNew_ReturnsFalse()
        {
            Board board = NewLine();
            NetworkTracer.UpdateConnections(board);
            Assert.That(NetworkTracer.UpdateConnections(board), Is.False);
        }

        // The player can form a loop. The search must still end.
        [Test]
        public void Loop_DoesNotHangTheSearch()
        {
            Board board = NewBoard(false,
                new[] { Right | Down, Left | Down },
                new[] { Right | Up, Left | Up });
            NetworkTracer.UpdateConnections(board);
            Assert.That(board.Cells.All(cell => cell.IsConnected), Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Signal_CrossesTheEdgeOnlyWithWrap(bool wraps)
        {
            Board board = NewBoard(wraps, new[] { Left, Direction.None, Right });
            NetworkTracer.UpdateConnections(board);
            Assert.That(board[2, 0].IsConnected, Is.EqualTo(wraps));
        }

        [Test]
        public void Victory_AllowsUnusedCables()
        {
            Board board = NewBoard(false, new[] { Right, Left, Up | Down });
            NetworkTracer.UpdateConnections(board);
            Assert.That(NetworkTracer.IsSolved(board), Is.True);
            Assert.That(NetworkTracer.CountUnusedCells(board), Is.EqualTo(1));
        }

        [Test]
        public void GeneratedNetwork_IsSolvedBeforeTheScramble([Values] SkillLevel level)
        {
            LevelRules rules = LevelRules.For(level);
            BoardSize size = BoardSize.For(level);
            for (int seed = 0; seed < 50; seed++)
            {
                var board = new Board(size.Major, size.Minor, rules.Wraps);
                new BoardGenerator(new Random(seed)).Generate(board, rules);
                NetworkTracer.UpdateConnections(board);
                Assert.That(NetworkTracer.IsSolved(board), Is.True, $"seed {seed}");
                Assert.That(NetworkTracer.CountUnusedCells(board), Is.Zero, $"seed {seed}");
            }
        }
    }
}
