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
    public class DailyHistoryTests
    {
        static readonly DateTime First = new DateTime(2026, 12, 25);

        static int Day(int offset) => DailyChallenge.GetDay(First.AddDays(offset));

        static DailyHistory Create(params int[] offsets)
        {
            var history = new DailyHistory();
            foreach (int offset in offsets)
                history.Add(Day(offset), SkillLevel.Novice, 30, 60f);
            return history;
        }

        [Test]
        public void OnlyTheFirstResult_IsKept()
        {
            DailyHistory history = Create(0);
            history.Add(Day(0), SkillLevel.Novice, 5, 5f);
            history.Add(Day(0), SkillLevel.Master, 90, 300f);
            Assert.AreEqual("30,90", string.Join(",", history.GetSorted().Select(entry => entry.clicks)));
        }

        // The days cross a month and a year.
        [Test]
        public void Streak_CountsDaysInARow()
        {
            DailyHistory history = Create(0, 1, 2, 3, 4, 5, 6, 7);
            Assert.AreEqual(8, history.GetStreak(Day(7)));
            Assert.AreEqual(8, history.GetStreak(Day(8)), "Today is not over.");
            Assert.AreEqual(0, history.GetStreak(Day(9)));
        }

        [Test]
        public void MissedDay_BeginsAgain()
        {
            DailyHistory history = Create(0, 1, 3);
            Assert.AreEqual(1, history.GetStreak(Day(3)));
        }

        [Test]
        public void ManyLevelsInADay_CountOnce()
        {
            DailyHistory history = Create(0, 1);
            foreach (SkillLevel level in Enum.GetValues(typeof(SkillLevel)))
                history.Add(Day(1), level, 50, 90f);
            Assert.AreEqual(2, history.GetStreak(Day(1)));
            Assert.AreEqual(6, history.entries.Count);
        }

        [Test]
        public void GameThatEndsAfterMidnight_KeepsTheStreak()
        {
            DailyHistory history = Create(0, 1, 2);
            history.Add(Day(1), SkillLevel.Insane, 90, 500f);
            Assert.AreEqual(3, history.GetStreak(Day(2)));
        }

        [Test]
        public void OldDays_LeaveTheListButStayInTheStreak()
        {
            DailyHistory history = Create(Enumerable.Range(0, 45).ToArray());
            Assert.AreEqual(DailyHistory.Length, history.entries.Count);
            Assert.AreEqual(Day(44), history.GetSorted()[0].day);
            Assert.AreEqual(Day(15), history.GetSorted().Last().day);
            Assert.AreEqual(45, history.GetStreak(Day(44)));
        }

        [Test]
        public void ClockThatWasWrong_DoesNotStopTheCount()
        {
            DailyHistory history = Create(400, 0, 1);
            Assert.AreEqual(2, history.GetStreak(Day(1)));
            Assert.AreEqual(2, history.entries.Count);
        }

        [Test]
        public void SavedText_BringsAllBack()
        {
            var copy = JsonUtility.FromJson<DailyHistory>(JsonUtility.ToJson(Create(0, 1)));
            Assert.AreEqual(2, copy.GetStreak(Day(1)));
            Assert.AreEqual(60f, copy.GetSorted()[1].time);
        }

        [Test]
        public void EmptyHistory_HasNoStreak()
        {
            Assert.AreEqual(0, new DailyHistory().GetStreak(Day(0)));
            Assert.IsEmpty(new DailyHistory().GetSorted());
            Assert.AreEqual(0, Create().entries.Count);
        }

        [Test]
        public void ReplacedResult_KeepsTheStreak()
        {
            var history = new DailyHistory();
            history.Add(20261225, SkillLevel.Novice, 30, 40f);
            history.Add(20261226, SkillLevel.Novice, 50, 60f);
            history.Replace(20261226, SkillLevel.Novice, 20, 25f);
            Assert.AreEqual(2, history.entries.Count);
            Assert.AreEqual(20, history.GetSorted()[0].clicks);
            Assert.AreEqual(2, history.GetStreak(20261226));
        }
    }
}
