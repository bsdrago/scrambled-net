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
    /// <summary>Console commands that show the board and the levels.</summary>
    public static class BoardCommands
    {
        const string Usage = "Usage: board <novice|normal|expert|master|insane> [x y]";

        public static void Register(ConsoleCommands commands)
        {
            commands.Register("levels", "Shows the rules and size of each level.", _ => ShowLevels());
            commands.Register("board", "Draws a board and the neighbors of a cell. Example: board master 0 0",
                ShowBoard);
        }

        static string ShowLevels()
        {
            var text = new StringBuilder("Level    Size     Wraps  3rd branch  Blind from");
            foreach (SkillLevel level in Enum.GetValues(typeof(SkillLevel)))
            {
                BoardSize size = BoardSize.For(level);
                LevelRules rules = LevelRules.For(level);
                string wraps = rules.Wraps ? "yes" : "no";
                string third = rules.AllowsThirdBranch ? "yes" : "no";
                string blind = rules.BlindFrom <= 4 ? rules.BlindFrom + " cables" : "never";
                text.Append($"\n{level,-8} {size.Major,2} x {size.Minor,-2}  {wraps,-5}  {third,-10}  {blind}");
            }
            return text.ToString();
        }

        static string ShowBoard(string[] arguments)
        {
            if (arguments.Length != 1 && arguments.Length != 3)
                return Usage;

            if (!TryReadLevel(arguments[0], out SkillLevel level))
                return Usage;

            BoardSize size = BoardSize.For(level);
            var board = new Board(size.Major, size.Minor, LevelRules.For(level).Wraps);
            if (arguments.Length == 1)
                return Draw(board, null);

            if (!int.TryParse(arguments[1], out int x) || !int.TryParse(arguments[2], out int y))
                return Usage;
            if (x < 0 || x >= board.Width || y < 0 || y >= board.Height)
                return $"The cell must be from 0 0 to {board.Width - 1} {board.Height - 1}.";

            return Draw(board, board[x, y]);
        }

        // TryParse also accepts numbers, so IsDefined refuses the ones that are not a level.
        internal static bool TryReadLevel(string text, out SkillLevel level)
        {
            return Enum.TryParse(text, true, out level) && Enum.IsDefined(typeof(SkillLevel), level);
        }

        // "O" is the chosen cell. L, D, R and U are its neighbors.
        static string Draw(Board board, Cell chosen)
        {
            var text = new StringBuilder("    ");
            for (int x = 0; x < board.Width; x++)
                text.Append($"{x,3}");

            for (int y = 0; y < board.Height; y++)
            {
                text.Append($"\n{y,3} ");
                for (int x = 0; x < board.Width; x++)
                    text.Append("  ").Append(SymbolFor(board, board[x, y], chosen));
            }
            return text.ToString();
        }

        static char SymbolFor(Board board, Cell cell, Cell chosen)
        {
            if (chosen == null)
                return '\u00B7';
            if (cell == chosen)
                return 'O';

            foreach (Direction side in Board.Sides)
            {
                if (board.GetNeighbor(chosen, side) == cell)
                    return side.ToString()[0];
            }
            return '\u00B7';
        }
    }
}
