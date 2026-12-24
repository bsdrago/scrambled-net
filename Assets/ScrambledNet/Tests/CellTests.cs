// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using NUnit.Framework;
using ScrambledNet.Core;

namespace ScrambledNet.Tests
{
    public class CellTests
    {
        const float Quarter = Cell.DefaultTurnDuration;

        static Cell NewCell(Direction connections)
        {
            return new Cell(0, 0) { Connections = connections };
        }

        [Test]
        public void Angle_IsHalfwayInTheMiddleOfATurn()
        {
            Cell cell = NewCell(Direction.Up);
            cell.Turn(1);
            cell.Tick(Quarter / 2f);
            Assert.That(cell.Angle, Is.EqualTo(45f).Within(0.01f));
        }

        [Test]
        public void Angle_IsNegativeCounterclockwise()
        {
            Cell cell = NewCell(Direction.Up);
            cell.Turn(-1);
            cell.Tick(Quarter / 2f);
            Assert.That(cell.Angle, Is.EqualTo(-45f).Within(0.01f));
        }

        [Test]
        public void Connections_ChangeOnlyWhenTheTurnEnds()
        {
            Cell cell = NewCell(Direction.Up);
            cell.Turn(1);

            Assert.That(cell.Tick(Quarter / 2f), Is.False);
            Assert.That(cell.Connections, Is.EqualTo(Direction.Up));

            Assert.That(cell.Tick(Quarter / 2f), Is.True);
            Assert.That(cell.Connections, Is.EqualTo(Direction.Right));
            Assert.That(cell.IsTurning, Is.False);
            Assert.That(cell.Angle, Is.Zero);
        }

        [Test]
        public void TwoTurns_AreQueued()
        {
            Cell cell = NewCell(Direction.Up);
            cell.Turn(1);
            cell.Turn(1);

            cell.Tick(Quarter);
            Assert.That(cell.Connections, Is.EqualTo(Direction.Right));
            Assert.That(cell.IsTurning, Is.True);

            cell.Tick(Quarter);
            Assert.That(cell.Connections, Is.EqualTo(Direction.Down));
            Assert.That(cell.IsTurning, Is.False);
        }

        [Test]
        public void SpareTime_GoesToTheNextTurn()
        {
            Cell cell = NewCell(Direction.Up);
            cell.Turn(2);
            cell.Tick(Quarter * 1.5f);
            Assert.That(cell.Connections, Is.EqualTo(Direction.Right));
            Assert.That(cell.Angle, Is.EqualTo(45f).Within(0.01f));
        }

        [Test]
        public void OppositeTurns_CancelOut()
        {
            Cell cell = NewCell(Direction.Up);
            cell.Turn(1);
            cell.Turn(-1);
            Assert.That(cell.IsTurning, Is.False);
            Assert.That(cell.Tick(Quarter), Is.False);
            Assert.That(cell.Connections, Is.EqualTo(Direction.Up));
        }

        [Test]
        public void TurningCell_IsDisconnected()
        {
            Cell cell = NewCell(Direction.Up);
            Assert.That(cell.HasConnection(Direction.Up), Is.True);
            cell.Turn(1);
            Assert.That(cell.HasConnection(Direction.Up), Is.False);
            cell.Tick(Quarter);
            Assert.That(cell.HasConnection(Direction.Right), Is.True);
        }

        [TestCase(Direction.Up, false, true)]
        [TestCase(Direction.Up, true, false)]
        [TestCase(Direction.Up | Direction.Down, false, false)]
        [TestCase(Direction.None, false, false)]
        public void Terminal_HasOneCableAndIsNotTheServer(Direction d, bool server, bool expected)
        {
            Cell cell = NewCell(d);
            cell.IsServer = server;
            Assert.That(cell.IsTerminal, Is.EqualTo(expected));
        }
    }
}
