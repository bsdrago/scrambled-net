// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;

namespace ScrambledNet.Core
{
    /// <summary>
    /// The boards of the day, one for each level, the same for everyone. A day is one number, such as 20261225, and
    /// it is always the day in UTC: the new boards arrive at the same moment in every country.
    /// </summary>
    public static class DailyChallenge
    {
        public static int GetDay(DateTime utcTime)
        {
            return utcTime.Year * 10000 + utcTime.Month * 100 + utcTime.Day;
        }

        public static bool IsDay(int day)
        {
            int year = day / 10000, month = day / 100 % 100, dayOfMonth = day % 100;
            return year >= 2000 && year < 10000 && month >= 1 && month <= 12
                && dayOfMonth >= 1 && dayOfMonth <= DateTime.DaysInMonth(year, month);
        }

        // For playing without the ranking. Its seed comes from another place, because anyone
        // could find this one, and practice, before the day begins.
        public static long GetOfflineSeed(int day)
        {
            if (!IsDay(day))
                throw new ArgumentOutOfRangeException(nameof(day));
            return day;
        }

        // Each level has its own board every day.
        public static Random CreateRandom(long seed, SkillLevel level)
        {
            return new DailyRandom(unchecked((ulong)seed * 10 + (ulong)level));
        }

        // True if this game began with the real board of its day, made from this seed.
        public static bool HasTrueBoard(SavedGame saved, long seed)
        {
            if (saved == null || !saved.IsValid || !saved.HasMoves || !IsDay(saved.day))
                return false;

            var session = new GameSession();
            session.StartDaily(saved.day, (SkillLevel)saved.level, seed);
            SavedGame real = session.Save();
            return saved.width == real.width && saved.height == real.height
                && saved.server == real.server && saved.startCells.AsSpan().SequenceEqual(real.startCells);
        }

        // The first result on the real board counts. One on the board of the date gives its place to it,
        // because it was another board. The seed is null while nobody knows it.
        public static bool CanKeep(SavedGame result, SavedGame old, long? seed)
        {
            return old == null || seed != null && !HasTrueBoard(old, seed.Value) && HasTrueBoard(result, seed.Value);
        }

        /// <summary>
        /// SplitMix64. The numbers of System.Random may change between versions of .NET,
        /// and then two players would have different boards on the same day.
        /// </summary>
        sealed class DailyRandom : Random
        {
            ulong state;

            public DailyRandom(ulong seed)
            {
                state = seed;
            }

            public override int Next(int maxValue)
            {
                unchecked
                {
                    state += 0x9E3779B97F4A7C15UL;
                    ulong mix = state;
                    mix = (mix ^ mix >> 30) * 0xBF58476D1CE4E5B9UL;
                    mix = (mix ^ mix >> 27) * 0x94D049BB133111EBUL;
                    mix ^= mix >> 31;
                    return (int)((mix >> 32) * (ulong)maxValue >> 32);
                }
            }
        }
    }
}
