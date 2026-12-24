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
            if (!TryReadGame(arguments, out SkillLevel level, out int seed))
                return $"Usage: {command} {Arguments}";

            // The seed is shown, so the board can be repeated.
            Board board = CreateBoard(level, seed, scramble);
            int used = 0;
            foreach (Cell cell in board.Cells)
            {
                if (!cell.IsEmpty)
                    used++;
            }
            int total = board.Width * board.Height;
            return $"{level}, seed {seed}: {used} of {total} cells. S is the server.\n{BoardDrawing.Draw(board)}";
        }

        // Reads "<level> [seed]". Without a seed, chooses one.
        internal static bool TryReadGame(string[] arguments, out SkillLevel level, out int seed)
        {
            level = SkillLevel.Novice;
            seed = new Random().Next(1000);
            if (arguments.Length < 1 || arguments.Length > 2)
                return false;
            if (!BoardCommands.TryReadLevel(arguments[0], out level))
                return false;
            return arguments.Length == 1 || int.TryParse(arguments[1], out seed);
        }

        static Board CreateBoard(SkillLevel level, int seed, bool scramble)
        {
            LevelRules rules = LevelRules.For(level);
            BoardSize size = BoardSize.For(level);
            var board = new Board(size.Major, size.Minor, rules.Wraps);
            var generator = new BoardGenerator(new Random(seed));
            generator.Generate(board, rules);
            if (scramble)
            {
                generator.Scramble(board, rules);
                FinishTurns(board);
            }

            return board;
        }

        static void FinishTurns(Board board)
        {
            foreach (Cell cell in board.Cells)
            {
                while (cell.IsTurning)
                    cell.Tick(Cell.DefaultTurnDuration);
            }
        }
    }
}
