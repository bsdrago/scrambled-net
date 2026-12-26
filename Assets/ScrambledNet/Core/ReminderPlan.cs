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

namespace ScrambledNet.Core
{
    /// <summary>
    /// When to remind the player of the daily challenge. The phone shows the reminders alone,
    /// so they are planned every time the game closes.
    /// </summary>
    public static class ReminderPlan
    {
        // Who does not come back for a week does not want more reminders.
        public const int Days = 7;

        // In the time of the phone. The boards follow another clock, which is UTC.
        public static IEnumerable<DateTime> GetTimes(DateTime now, int hour, Func<DateTime, DateTime> toUtc,
            Func<int, bool> hasPlayed)
        {
            for (int i = 0; i < Days; i++)
            {
                DateTime time = now.Date.AddDays(i).AddHours(hour);
                if (time > now && !hasPlayed(DailyChallenge.GetDay(toUtc(time))))
                    yield return time;
            }
        }
    }
}
