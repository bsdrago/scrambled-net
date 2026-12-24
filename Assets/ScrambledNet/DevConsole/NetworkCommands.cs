// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using ScrambledNet.Core;

namespace ScrambledNet.DevConsole
{
    /// <summary>Console commands that create a network and draw it with lines.</summary>
    public static class NetworkCommands
    {
        const string Arguments = "<novice|normal|expert|master|insane> [seed]";

        public static void Register(ConsoleCommands commands)
        {
            commands.Register("network", "Draws a solved network. Example: network novice 42",
                arguments => Show("network", arguments, false));
            commands.Register("scramble", "Draws the same network, scrambled. Example: scramble novice 42",
                arguments => Show("scramble", arguments, true));
        }

        static string Show(string command, string[] arguments, bool scramble)
        {
            if (!TryCreateBoard(arguments, scramble, out Board board, out string title))
                return $"Usage: {command} {Arguments}";

            int used = 0;
            foreach (Cell cell in board.Cells)
            {
                if (!cell.IsEmpty)
                    used++;
            }
            int total = board.Width * board.Height;
            return $"{title}: {used} of {total} cells. S is the server.\n{BoardDrawing.Draw(board)}";
        }

        // Reads "<level> [seed]" and creates that board.
        internal static bool TryCreateBoard(
            string[] arguments, bool scramble, out Board board, out string title)
        {
            board = null;
            title = null;
            if (arguments.Length < 1 || arguments.Length > 2)
                return false;
            if (!BoardCommands.TryReadLevel(arguments[0], out SkillLevel level))
                return false;

            // Without a seed, choose one and show it, so the board can be repeated.
            int seed = new Random().Next(1000);
            if (arguments.Length == 2 && !int.TryParse(arguments[1], out seed))
                return false;

            LevelRules rules = LevelRules.For(level);
            BoardSize size = BoardSize.For(level);
            board = new Board(size.Major, size.Minor, rules.Wraps);
            var generator = new BoardGenerator(new Random(seed));
            generator.Generate(board, rules);
            if (scramble)
            {
                generator.Scramble(board, rules);
                FinishTurns(board);
            }

            title = $"{level}, seed {seed}";
            return true;
        }

        internal static void FinishTurns(Board board)
        {
            foreach (Cell cell in board.Cells)
            {
                while (cell.IsTurning)
                    cell.Tick(Cell.DefaultTurnDuration);
            }
        }
    }
}
