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
    public class DirectionTests
    {
        [TestCase(Direction.Up, Direction.Right)]
        [TestCase(Direction.Right, Direction.Down)]
        [TestCase(Direction.Down, Direction.Left)]
        [TestCase(Direction.Left, Direction.Up)]
        public void RotateClockwise_MovesToTheNextSide(Direction before, Direction after)
        {
            Assert.That(before.RotateClockwise(), Is.EqualTo(after));
        }

        [Test]
        public void FourTurns_ReturnToStart([Range(0, 15)] int bits)
        {
            var start = (Direction)bits;
            Direction d = start;
            for (int i = 0; i < 4; i++)
                d = d.RotateClockwise();
            Assert.That(d, Is.EqualTo(start));
        }

        [Test]
        public void RotateCounterclockwise_UndoesClockwise([Range(0, 15)] int bits)
        {
            var start = (Direction)bits;
            Assert.That(start.RotateClockwise().RotateCounterclockwise(), Is.EqualTo(start));
        }

        [TestCase(Direction.Up, Direction.Down)]
        [TestCase(Direction.Down, Direction.Up)]
        [TestCase(Direction.Left, Direction.Right)]
        [TestCase(Direction.Right, Direction.Left)]
        public void Opposite_IsTheOtherSide(Direction side, Direction opposite)
        {
            Assert.That(side.Opposite(), Is.EqualTo(opposite));
        }

        [TestCase(Direction.None, 0)]
        [TestCase(Direction.Up, 1)]
        [TestCase(Direction.Up | Direction.Right, 2)]
        [TestCase(Direction.Up | Direction.Right | Direction.Down, 3)]
        [TestCase(Direction.All, 4)]
        public void CountConnections_CountsCables(Direction d, int expected)
        {
            Assert.That(d.CountConnections(), Is.EqualTo(expected));
        }

        [Test]
        public void Has_FindsOnlyExistingCables()
        {
            Direction curve = Direction.Up | Direction.Right;
            Assert.That(curve.Has(Direction.Up), Is.True);
            Assert.That(curve.Has(Direction.Left), Is.False);
        }
    }
}
