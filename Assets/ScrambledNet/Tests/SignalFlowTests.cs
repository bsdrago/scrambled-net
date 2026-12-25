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
    public class SignalFlowTests
    {
        const Direction Horizontal = Direction.Left | Direction.Right;

        // Server, straight cable, straight cable, terminal.
        static Board CreateLine()
        {
            var board = new Board(4, 1, false);
            board[0, 0].Connections = Direction.Right;
            board[1, 0].Connections = Horizontal;
            board[2, 0].Connections = Horizontal;
            board[3, 0].Connections = Direction.Left;
            board.Server = board[0, 0];
            board.Server.IsServer = true;
            return board;
        }

        [Test]
        public void Pulse_MovesHalfACellPerStep()
        {
            Board board = CreateLine();
            var flow = new SignalFlow(board);

            flow.Step();
            Assert.That(flow.GetOutgoing(board[0, 0]), Is.EqualTo(Direction.Right));
            Assert.That(flow.GetIncoming(board[1, 0]), Is.EqualTo(Direction.None));

            flow.Step();
            Assert.That(flow.GetOutgoing(board[0, 0]), Is.EqualTo(Direction.None));
            Assert.That(flow.GetIncoming(board[1, 0]), Is.EqualTo(Direction.Left));

            flow.Step();
            Assert.That(flow.GetIncoming(board[1, 0]), Is.EqualTo(Direction.None));
            Assert.That(flow.GetOutgoing(board[1, 0]), Is.EqualTo(Direction.Right));
            Assert.That(flow.GetIncoming(board[2, 0]), Is.EqualTo(Direction.None));
        }

        [Test]
        public void Pulse_EndsAtTheTerminal()
        {
            Board board = CreateLine();
            var flow = new SignalFlow(board);
            for (int i = 0; i < 6; i++)
                flow.Step();
            Assert.That(flow.GetIncoming(board[3, 0]), Is.EqualTo(Direction.Left));

            // The seventh step: the terminal absorbs it and the server sends another.
            flow.Step();
            Assert.That(flow.GetIncoming(board[3, 0]), Is.EqualTo(Direction.None));
            Assert.That(flow.GetOutgoing(board[3, 0]), Is.EqualTo(Direction.None));
            Assert.That(flow.GetOutgoing(board[0, 0]), Is.EqualTo(Direction.Right));
        }

        [Test]
        public void Pulse_SplitsAtAJunction()
        {
            var board = new Board(3, 3, false);
            board[0, 1].Connections = Direction.Right;
            board[1, 1].Connections = Direction.Left | Direction.Up | Direction.Down;
            board.Server = board[0, 1];
            board.Server.IsServer = true;
            var flow = new SignalFlow(board);
            for (int i = 0; i < 3; i++)
                flow.Step();
            Assert.That(flow.GetOutgoing(board[1, 1]), Is.EqualTo(Direction.Up | Direction.Down));
        }

        [Test]
        public void Pulse_DoesNotJumpToACableThatDoesNotMeet()
        {
            Board board = CreateLine();
            board[1, 0].Connections = Direction.Up | Direction.Down;
            var flow = new SignalFlow(board);
            for (int i = 0; i < 20; i++)
            {
                flow.Step();
                Assert.That(flow.GetIncoming(board[1, 0]), Is.EqualTo(Direction.None));
            }
        }

        [Test]
        public void ClearedCell_LosesItsPulses()
        {
            Board board = CreateLine();
            var flow = new SignalFlow(board);
            flow.Step();
            flow.Step();
            flow.Clear(board[1, 0]);
            flow.Step();
            Assert.That(flow.GetOutgoing(board[1, 0]), Is.EqualTo(Direction.None));
        }

        [Test]
        public void TurningCell_StopsThePulse()
        {
            Board board = CreateLine();
            var flow = new SignalFlow(board);
            flow.Step();
            board[1, 0].Turn(1);
            flow.Step();
            Assert.That(flow.GetIncoming(board[1, 0]), Is.EqualTo(Direction.None));
        }

        [Test]
        public void SolvedNetwork_SendsPulsesToEveryTerminal([Values] SkillLevel level)
        {
            LevelRules rules = LevelRules.For(level);
            BoardSize size = BoardSize.For(level);
            var board = new Board(size.Major, size.Minor, rules.Wraps);
            new BoardGenerator(new Random(5)).Generate(board, rules);

            var flow = new SignalFlow(board);
            var reached = new HashSet<Cell>();
            for (int i = 0; i < board.Width * board.Height * 2; i++)
            {
                flow.Step();
                foreach (Cell cell in board.Cells)
                {
                    Direction pulses = flow.GetIncoming(cell) | flow.GetOutgoing(cell);
                    Assert.That(pulses & ~cell.Connections, Is.EqualTo(Direction.None), "Pulse outside a cable");
                    if (flow.GetIncoming(cell) != Direction.None)
                        reached.Add(cell);
                }
            }
            Assert.That(board.Cells.Where(cell => cell.IsTerminal).All(reached.Contains), Is.True);
        }
    }
}
