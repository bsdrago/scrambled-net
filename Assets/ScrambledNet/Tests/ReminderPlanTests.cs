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
    public class ReminderPlanTests
    {
        static readonly DateTime Morning = new DateTime(2026, 12, 26, 8, 0, 0);

        static DateTime[] Plan(DateTime now, int hour, double offset, params int[] playedDays)
        {
            return ReminderPlan.GetTimes(now, hour, time => time.AddHours(-offset), playedDays.Contains).ToArray();
        }

        [Test]
        public void OneADay_ForAWeek()
        {
            DateTime[] times = Plan(Morning, 9, -3);
            Assert.That(times, Has.Length.EqualTo(7));
            Assert.That(times[0], Is.EqualTo(Morning.AddHours(1)));
            Assert.That(times.Select(time => time.Date), Is.Unique);
            Assert.That(times.Select(time => time.Hour), Is.All.EqualTo(9));
        }

        [Test]
        public void HourThatPassed_WaitsForTomorrow()
        {
            Assert.That(Plan(Morning.AddHours(1), 9, -3)[0].Day, Is.EqualTo(27));
        }

        [Test]
        public void DayThatWasPlayed_HasNoReminder()
        {
            Assert.That(Plan(Morning, 9, -3, 20261226)[0].Day, Is.EqualTo(27));
        }

        // In Brazil the boards change at 21:00, so at 22:00 the ones of the next day are out.
        [Test]
        public void EveningReminder_IsAboutTheNextBoards()
        {
            Assert.That(Plan(Morning, 22, -3, 20261226)[0].Day, Is.EqualTo(26));
            Assert.That(Plan(Morning, 22, -3, 20261227)[0].Day, Is.EqualTo(27));
        }

        // In Japan the boards change at 9:00.
        [Test]
        public void EarlyReminder_IsAboutTheBoardsOfYesterday()
        {
            Assert.That(Plan(Morning.AddHours(-4), 8, 9, 20261225)[0].Day, Is.EqualTo(27));
            Assert.That(Plan(Morning.AddHours(-4), 9, 9, 20261225)[0].Day, Is.EqualTo(26));
        }
    }
}
