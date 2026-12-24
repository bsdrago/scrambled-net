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
        const string Arguments = "<cell 0-15> [turns 1-8, or negative for counterclockwise]";

        // Four frames in each turn, so the angles are easy to follow.
        const float FrameTime = Cell.DefaultTurnDuration / 4f;

        public static void Register(ConsoleCommands commands)
        {
            commands.Register("rotate", "Turns a cell. Example: rotate 12", Rotate);
            commands.Register("turn", "Shows a turn frame by frame. Example: turn 12 2", Turn);
        }

        static string Rotate(string[] arguments)
        {
            if (!TryReadCell(arguments, out Direction d, out int turns))
                return "Usage: rotate " + Arguments;

            var text = new StringBuilder(Describe(d));
            for (int i = 0; i < Math.Abs(turns); i++)
            {
                d = turns > 0 ? d.RotateClockwise() : d.RotateCounterclockwise();
                text.Append('\n').Append(Describe(d));
            }
            return text.ToString();
        }

        static string Turn(string[] arguments)
        {
            if (!TryReadCell(arguments, out Direction d, out int turns))
                return "Usage: turn " + Arguments;

            var cell = new Cell(0, 0) { Connections = d };
            cell.Turn(turns);

            float time = 0f;
            var text = new StringBuilder(DescribeFrame(time, cell));
            while (cell.IsTurning)
            {
                cell.Tick(FrameTime);
                time += FrameTime;
                text.Append('\n').Append(DescribeFrame(time, cell));
            }
            return text.ToString();
        }

        // Reads "<cell> [turns]". Without the second argument, it is one turn.
        static bool TryReadCell(string[] arguments, out Direction d, out int turns)
        {
            d = Direction.None;
            turns = 1;

            if (arguments.Length < 1 || arguments.Length > 2)
                return false;
            if (!int.TryParse(arguments[0], out int bits) || bits < 0 || bits > 15)
                return false;
            if (arguments.Length == 2 && !int.TryParse(arguments[1], out turns))
                return false;

            d = (Direction)bits;
            return turns != 0 && turns >= -8 && turns <= 8;
        }

        static string DescribeFrame(float time, Cell cell)
        {
            string state = cell.IsTurning ? "turning, cables off" : "still, cables on";
            return FormattableString.Invariant(
                $"{time:0.000} s   {cell.Angle,5:0.0} deg   {Describe(cell.Connections)}   ({state})");
        }

        // Example: "1100 = 12: Right, Up".
        static string Describe(Direction d)
        {
            string binary = Convert.ToString((int)d, 2).PadLeft(4, '0');
            return $"{binary} = {(int)d}: {d}";
        }
    }
}
