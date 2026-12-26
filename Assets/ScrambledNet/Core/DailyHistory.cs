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
    [Serializable]
    public sealed class DailyEntry
    {
        public int day;
        public int level;
        public int clicks;
        public float time;

        public SkillLevel Level => (SkillLevel)level;
    }

    /// <summary>
    /// The results of the last daily challenges, and how many days in a row have one.
    /// Public fields, because JsonUtility saves it.
    /// </summary>
    [Serializable]
    public sealed class DailyHistory
    {
        public const int Length = 30;     // Days.

        public List<DailyEntry> entries = new List<DailyEntry>();
        // The count goes on after the first days leave the list.
        public int streak;
        public int lastDay;

        // Only the first result of each board counts.
        public void Add(int day, SkillLevel level, int clicks, float time)
        {
            if (!DailyChallenge.IsDay(day)
                || entries.Exists(entry => entry.day == day && entry.Level == level))
                return;

            entries.Add(new DailyEntry { day = day, level = (int)level, clicks = clicks, time = time });
            CountDay(day);
            int firstDay = Move(lastDay, 1 - Length);
            entries.RemoveAll(entry => entry.day < firstDay || entry.day > lastDay);
        }

        // For a result that gave its place to another one of the same day.
        public void Replace(int day, SkillLevel level, int clicks, float time)
        {
            entries.RemoveAll(entry => entry.day == day && entry.Level == level);
            Add(day, level, clicks, time);
        }

        // Today still counts as possible, so the streak only ends when a whole day was missed.
        public int GetStreak(int today)
        {
            return lastDay != 0 && (lastDay == today || Move(lastDay, 1) == today) ? streak : 0;
        }

        // The newest day first, from Novice to Insane.
        public List<DailyEntry> GetSorted()
        {
            var sorted = new List<DailyEntry>(entries);
            sorted.Sort((a, b) => a.day != b.day ? b.day.CompareTo(a.day) : a.level.CompareTo(b.level));
            return sorted;
        }

        void CountDay(int day)
        {
            // A board of yesterday may end after midnight, when today already has a result.
            if (lastDay != 0 && (day == lastDay || Move(day, 1) == lastDay))
                return;

            // An older day means that the clock was wrong before, so the count begins again.
            streak = lastDay != 0 && Move(lastDay, 1) == day ? streak + 1 : 1;
            lastDay = day;
        }

        static int Move(int day, int days)
        {
            return DailyChallenge.GetDay(new DateTime(day / 10000, day / 100 % 100, day % 100).AddDays(days));
        }
    }
}
