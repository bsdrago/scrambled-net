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
    /// <summary>Console commands that create a network and draw it with lines.</summary>
    public static class NetworkCommands
    {
        const string Arguments = "<novice|normal|expert|master|insane> [seed]";

        // One symbol for each number from 0 to 15. Terminals have a double line.
        const string Symbols = "\u00B7\u2562\u2564\u2510\u255F\u2500\u250C\u252C"
                             + "\u2567\u2518\u2502\u2524\u2514\u2534\u251C\u253C";

        public static void Register(ConsoleCommands commands)
        {
            commands.Register("network", "Draws a solved network. Example: network novice 42",
                arguments => Show("network", arguments, false));
            commands.Register("scramble", "Draws the same network, scrambled. Example: scramble novice 42",
                arguments => Show("scramble", arguments, true));
        }

        static string Show(string command, string[] arguments, bool scramble)
        {
            string usage = $"Usage: {command} {Arguments}";
            if (arguments.Length < 1 || arguments.Length > 2)
                return usage;
            if (!BoardCommands.TryReadLevel(arguments[0], out SkillLevel level))
                return usage;

            // Without a seed, choose one and show it, so the board can be repeated.
            int seed = new Random().Next(1000);
            if (arguments.Length == 2 && !int.TryParse(arguments[1], out seed))
                return usage;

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

            int used = 0;
            foreach (Cell cell in board.Cells)
            {
                if (!cell.IsEmpty)
                    used++;
            }
            int total = board.Width * board.Height;
            return $"{level}, seed {seed}: {used} of {total} cells. S is the server.\n{Draw(board)}";
        }

        static void FinishTurns(Board board)
        {
            foreach (Cell cell in board.Cells)
            {
                while (cell.IsTurning)
                    cell.Tick(Cell.DefaultTurnDuration);
            }
        }

        // Each cell takes three characters, so the cables meet between cells.
        static string Draw(Board board)
        {
            var text = new StringBuilder();
            for (int y = 0; y < board.Height; y++)
            {
                if (y > 0)
                    text.Append('\n');
                for (int x = 0; x < board.Width; x++)
                    Append(text, board[x, y]);
            }
            return text.ToString();
        }

        static void Append(StringBuilder text, Cell cell)
        {
            if (cell.IsBlind)
            {
                text.Append(cell.IsServer ? " S " : " ? ");
                return;
            }

            text.Append(cell.Connections.Has(Direction.Left) ? '\u2500' : ' ');
            text.Append(cell.IsServer ? 'S' : Symbols[(int)cell.Connections]);
            text.Append(cell.Connections.Has(Direction.Right) ? '\u2500' : ' ');
        }
    }
}
