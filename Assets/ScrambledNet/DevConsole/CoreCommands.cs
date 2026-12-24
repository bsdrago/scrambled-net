// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Text;
using ScrambledNet.Core;

namespace ScrambledNet.DevConsole
{
    /// <summary>Console commands that show the game rules at work.</summary>
    public static class CoreCommands
    {
        const string RotateUsage =
            "Usage: rotate <cell 0-15> [turns 1-8, or negative for counterclockwise]";

        public static void Register(ConsoleCommands commands)
        {
            commands.Register("rotate", "Turns a cell. Example: rotate 12", Rotate);
        }

        static string Rotate(string[] arguments)
        {
            if (arguments.Length < 1 || arguments.Length > 2)
                return RotateUsage;

            if (!int.TryParse(arguments[0], out int bits) || bits < 0 || bits > 15)
                return RotateUsage;

            int turns = 1;
            if (arguments.Length == 2 && !int.TryParse(arguments[1], out turns))
                return RotateUsage;

            if (turns == 0 || turns < -8 || turns > 8)
                return RotateUsage;

            var d = (Direction)bits;
            var text = new StringBuilder(Describe(d));
            for (int i = 0; i < Math.Abs(turns); i++)
            {
                d = turns > 0 ? d.RotateClockwise() : d.RotateCounterclockwise();
                text.Append('\n').Append(Describe(d));
            }
            return text.ToString();
        }

        // Example: "1100 = 12: Right, Up".
        static string Describe(Direction d)
        {
            string binary = Convert.ToString((int)d, 2).PadLeft(4, '0');
            return $"{binary} = {(int)d}: {d}";
        }
    }
}
