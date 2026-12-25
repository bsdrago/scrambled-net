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
    /// <summary>
    /// Console commands to play in text, in real time. The game is kept in this object,
    /// and not in a static field, so each Play session starts without a game.
    /// </summary>
    public sealed class GameCommands
    {
        const string PlayUsage = "Usage: play <novice|normal|expert|master|insane> [seed]";
        const string TapUsage = "Usage: tap <column> <row> [turns 1-3]";
        const string LockUsage = "Usage: lock <column> <row>";
        const string NoGame = "There is no game. Example: play novice 42";

        readonly GameSession session = new GameSession();
        readonly Action<string> print;

        // The board is drawn only when the cells stop turning.
        bool isDrawingPending;

        public GameCommands(Action<string> print)
        {
            this.print = print;
            session.ConnectionMade += () => print("Event: ConnectionMade");
            session.Solved += () => print("Event: Solved");
        }

        public void Register(ConsoleCommands commands)
        {
            commands.Register("play", "Starts a game in text. Example: play novice 42", Play);
            commands.Register("tap", "Turns a cell of the game. Example: tap 3 2", Tap);
            commands.Register("lock", "Locks or unlocks a cell. Example: lock 3 2", Lock);
            commands.Register("pause", "Pauses the game or continues it.", _ => Pause());
            commands.Register("solve", "The game solves itself. Type it again to stop.", _ => Solve());
            commands.Register("status", "Shows the board, the clicks and the time.", _ => Status());
        }

        public void Tick(float deltaTime)
        {
            session.Tick(deltaTime);
            if (isDrawingPending && !session.IsSolving && !IsAnyCellTurning())
            {
                isDrawingPending = false;
                print(DescribeGame());
            }
        }

        string Play(string[] arguments)
        {
            if (!NetworkCommands.TryReadGame(arguments, out SkillLevel level, out int seed))
                return PlayUsage;

            session.StartGame(level, false, new Random(seed));
            isDrawingPending = true;
            return $"{level}, seed {seed}. Green cells receive the signal.";
        }

        string Tap(string[] arguments)
        {
            if (session.State == GameState.Ready)
                return NoGame;
            if (arguments.Length < 2 || arguments.Length > 3)
                return TapUsage;
            if (!TryReadCell(arguments, out Cell cell, out string error))
                return error ?? TapUsage;

            int turns = 1;
            if (arguments.Length == 3 && (!int.TryParse(arguments[2], out turns) || turns < 1 || turns > 3))
                return TapUsage;

            // Each turn is a tap, as in the real game.
            for (int i = 0; i < turns; i++)
            {
                if (!session.TurnCell(cell, 1))
                    return ExplainRefusal(cell);
            }
            isDrawingPending = true;
            return "";
        }

        string Lock(string[] arguments)
        {
            if (session.State == GameState.Ready)
                return NoGame;
            if (arguments.Length != 2)
                return LockUsage;
            if (!TryReadCell(arguments, out Cell cell, out string error))
                return error ?? LockUsage;
            if (!session.ToggleLock(cell))
                return ExplainRefusal(cell);

            return cell.IsLocked ? "The cell is locked." : "The cell is unlocked.";
        }

        string Pause()
        {
            if (session.State == GameState.Ready)
                return NoGame;
            if (session.State == GameState.Paused)
            {
                session.Resume();
                return "The game continues.";
            }
            session.Pause();
            return "The game is paused. Type pause again to continue.";
        }

        string Solve()
        {
            if (session.State == GameState.Ready)
                return NoGame;
            if (session.State == GameState.Paused)
                return "The game is paused.";
            isDrawingPending = true;
            if (session.IsSolving)
            {
                session.StopSolver();
                return "The solver stopped.";
            }
            session.StartSolver();
            return "Solving. The board appears at the end.";
        }

        string Status()
        {
            return session.State == GameState.Ready ? NoGame : DescribeGame();
        }

        // Reads the first two arguments. The error is null if they are not numbers.
        bool TryReadCell(string[] arguments, out Cell cell, out string error)
        {
            cell = null;
            error = null;
            if (!int.TryParse(arguments[0], out int x) || !int.TryParse(arguments[1], out int y))
                return false;

            Board board = session.Board;
            if (x < 0 || x >= board.Width || y < 0 || y >= board.Height)
            {
                error = $"The cell must be from 0 0 to {board.Width - 1} {board.Height - 1}.";
                return false;
            }
            cell = board[x, y];
            return true;
        }

        string ExplainRefusal(Cell cell)
        {
            if (session.State == GameState.Paused)
                return "The game is paused.";
            if (session.IsSolving)
                return "The solver is working.";
            return cell.IsLocked ? "The cell is locked." : "The cell is empty.";
        }

        bool IsAnyCellTurning()
        {
            foreach (Cell cell in session.Board.Cells)
            {
                if (cell.IsTurning)
                    return true;
            }
            return false;
        }

        string DescribeGame()
        {
            int terminals = 0;
            int connected = 0;
            foreach (Cell cell in session.Board.Cells)
            {
                if (!cell.IsTerminal)
                    continue;
                terminals++;
                if (cell.IsConnected)
                    connected++;
            }

            int seconds = (int)session.ElapsedTime;
            string status = $"Terminals: {connected} of {terminals}   Clicks: {session.Clicks}   "
                + $"Time: {seconds / 60}:{seconds % 60:00}";
            if (session.State == GameState.Paused)
                status += "   PAUSED";
            if (session.IsSolved)
                status += $"   SOLVED! Unused cells: {NetworkTracer.CountUnusedCells(session.Board)}";
            return BoardDrawing.DrawGame(session.Board) + "\n" + status;
        }
    }
}
