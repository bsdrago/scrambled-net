// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using ScrambledNet.Core;

namespace ScrambledNet.DevConsole
{
    /// <summary>
    /// Console commands to play in text. The board is kept in this object, and not
    /// in a static field, so each Play session starts without a game.
    /// </summary>
    public sealed class GameCommands
    {
        const string PlayUsage = "Usage: play <novice|normal|expert|master|insane> [seed]";
        const string TapUsage = "Usage: tap <column> <row> [turns 1-3]";

        Board board;

        public void Register(ConsoleCommands commands)
        {
            commands.Register("play", "Starts a game in text. Example: play novice 42", Play);
            commands.Register("tap", "Turns a cell of the game. Example: tap 3 2", Tap);
        }

        string Play(string[] arguments)
        {
            if (!NetworkCommands.TryCreateBoard(arguments, true, out Board newBoard, out string title))
                return PlayUsage;

            board = newBoard;
            NetworkTracer.UpdateConnections(board);
            return title + ". Green cells receive the signal.\n" + DescribeGame();
        }

        string Tap(string[] arguments)
        {
            if (board == null)
                return "There is no game. Example: play novice 42";
            if (arguments.Length < 2 || arguments.Length > 3)
                return TapUsage;
            if (!int.TryParse(arguments[0], out int x) || !int.TryParse(arguments[1], out int y))
                return TapUsage;
            if (x < 0 || x >= board.Width || y < 0 || y >= board.Height)
                return $"The cell must be from 0 0 to {board.Width - 1} {board.Height - 1}.";

            int turns = 1;
            if (arguments.Length == 3 && (!int.TryParse(arguments[2], out turns) || turns < 1 || turns > 3))
                return TapUsage;

            board[x, y].Turn(turns);
            NetworkCommands.FinishTurns(board);
            NetworkTracer.UpdateConnections(board);
            return DescribeGame();
        }

        string DescribeGame()
        {
            int terminals = 0;
            int connected = 0;
            foreach (Cell cell in board.Cells)
            {
                if (!cell.IsTerminal)
                    continue;
                terminals++;
                if (cell.IsConnected)
                    connected++;
            }

            string status = $"Connected terminals: {connected} of {terminals}.";
            if (NetworkTracer.IsSolved(board))
                status += $" SOLVED! Unused cells: {NetworkTracer.CountUnusedCells(board)}.";
            return BoardDrawing.DrawGame(board) + "\n" + status;
        }
    }
}
