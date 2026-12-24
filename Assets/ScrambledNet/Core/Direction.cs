// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from Cell.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;

namespace ScrambledNet.Core
{
    /// <summary>The sides of a cell that have a cable. Sides can be combined.</summary>
    [Flags]
    public enum Direction : byte
    {
        None  = 0,
        Left  = 1,   // 0001
        Down  = 2,   // 0010
        Right = 4,   // 0100
        Up    = 8,   // 1000
        All   = 15   // 1111
    }

    public static class DirectionExtensions
    {
        // Clockwise: up -> right -> down -> left -> up.
        public static Direction RotateClockwise(this Direction d)
        {
            int bits = (int)d;
            return (Direction)((bits >> 1) | ((bits & 1) << 3));
        }

        // Counterclockwise: the opposite way.
        public static Direction RotateCounterclockwise(this Direction d)
        {
            int bits = (int)d;
            return (Direction)(((bits << 1) & 15) | (bits >> 3));
        }

        // The opposite side is half a turn away: two 90-degree turns.
        public static Direction Opposite(this Direction d)
        {
            return d.RotateClockwise().RotateClockwise();
        }

        // How many cables leave the cell (how many bits are set).
        public static int CountConnections(this Direction d)
        {
            int bits = (int)d;
            int count = 0;
            while (bits != 0)
            {
                count += bits & 1;
                bits >>= 1;
            }
            return count;
        }

        // True if the cell has a cable on the given side.
        public static bool Has(this Direction d, Direction side)
        {
            return (d & side) == side;
        }
    }
}
