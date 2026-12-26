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
    public class PlaceCountsTests
    {
        [TestCase(10, 1)]
        [TestCase(30, 1)]
        [TestCase(31, 3)]
        [TestCase(42, 3)]
        [TestCase(50, 4)]
        [TestCase(99, 5)]
        public void Place_CountsTheBetterOnes(int value, int expected)
        {
            var places = new PlaceCounts();
            foreach (int other in new[] { 42, 30, 50, 30 })
                places.Add(other);
            Assert.AreEqual(expected, places.GetPlace(value));
            Assert.AreEqual(4, places.Total);
            Assert.AreEqual("30,42,50", string.Join(",", places.values));
        }

        [TestCase(0.9f, 0)]
        [TestCase(599.9f, 599)]
        [TestCase(609.9f, 600)]
        [TestCase(3599f, 3590)]
        [TestCase(3725f, 3720)]
        public void TimeSteps_GrowWithTheTime(float time, int expected)
        {
            Assert.AreEqual(expected, PlaceCounts.GetTimeStep(time));
        }
    }
}
