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
    /// How many players had each result. With it, anyone finds the own place among all,
    /// without downloading the results of the others.
    /// </summary>
    [Serializable]
    public sealed class PlaceCounts
    {
        // In order, and with the same length.
        public List<int> values = new List<int>();
        public List<int> counts = new List<int>();

        public int Total
        {
            get
            {
                int total = 0;
                foreach (int count in counts)
                    total += count;
                return total;
            }
        }

        public void Add(int value)
        {
            int index = values.BinarySearch(value);
            if (index >= 0)
            {
                counts[index]++;
                return;
            }
            values.Insert(~index, value);
            counts.Insert(~index, 1);
        }

        public void Remove(int value)
        {
            int index = values.BinarySearch(value);
            if (index < 0 || --counts[index] > 0)
                return;
            values.RemoveAt(index);
            counts.RemoveAt(index);
        }

        public bool Contains(int value) => values.BinarySearch(value) >= 0;

        // The best place is 1. Equal results share a place.
        public int GetPlace(int value)
        {
            int place = 1;
            for (int i = 0; i < values.Count && values[i] < value; i++)
                place += counts[i];
            return place;
        }

        // Seconds. The steps grow with the time, so that the list stays small.
        public static int GetTimeStep(float time)
        {
            int seconds = (int)time;
            int step = seconds < 600 ? 1 : seconds < 3600 ? 10 : 60;
            return seconds / step * step;
        }
    }
}
