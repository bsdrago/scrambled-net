// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from NetScramble.java
// and BoardView.java:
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
    public enum GameState { Ready, Running, Paused }

    /// <summary>One game: the board, the clicks, the clock, the pause and the victory.</summary>
    public sealed class GameSession
    {
        public event Action ConnectionMade;
        public event Action Solved;

        Cell lastClickedCell;

        public Board Board { get; private set; }
        public Direction[,] Solution { get; private set; }
        public SkillLevel Level { get; private set; }
        public GameState State { get; private set; }
        public int Clicks { get; private set; }
        public float ElapsedTime { get; private set; }
        public bool IsSolved { get; private set; }
        public bool SolverUsed { get; set; }

        // Starts a game with the size of the level.
        public void StartGame(SkillLevel level, bool portrait, Random random)
        {
            BoardSize size = BoardSize.For(level);
            if (portrait)
                StartGame(level, size.Minor, size.Major, random);
            else
                StartGame(level, size.Major, size.Minor, random);
        }

        // Starts a game with any size. The level still decides the rules.
        public void StartGame(SkillLevel level, int width, int height, Random random)
        {
            LevelRules rules = LevelRules.For(level);
            Level = level;
            Board = new Board(width, height, rules.Wraps);
            var generator = new BoardGenerator(random);
            generator.Generate(Board, rules);
            Solution = CopyConnections(Board);     // Keep it before the scramble.
            generator.Scramble(Board, rules);
            NetworkTracer.UpdateConnections(Board);

            Clicks = 0;
            ElapsedTime = 0f;
            IsSolved = false;
            SolverUsed = false;
            lastClickedCell = null;
            State = GameState.Running;
        }

        public void Pause()
        {
            if (State == GameState.Running)
                State = GameState.Paused;
        }

        public void Resume()
        {
            if (State == GameState.Paused)
                State = GameState.Running;
        }

        // Returns false if the cell cannot turn: empty, locked or game not running.
        public bool TurnCell(Cell cell, int quarterTurn)
        {
            if (State != GameState.Running || cell.IsEmpty || cell.IsLocked)
                return false;

            cell.Turn(quarterTurn);
            NetworkTracer.UpdateConnections(Board);

            // Repeated taps on the same cell count as a single click.
            if (!IsSolved && cell != lastClickedCell)
            {
                Clicks++;
                lastClickedCell = cell;
            }
            return true;
        }

        // Locks or unlocks a cell. Returns false if it is empty or the game is not running.
        public bool ToggleLock(Cell cell)
        {
            if (State != GameState.Running || cell.IsEmpty)
                return false;

            cell.IsLocked = !cell.IsLocked;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (State != GameState.Running)
                return;
            if (!IsSolved)
                ElapsedTime += deltaTime;

            bool changed = false;
            foreach (Cell cell in Board.Cells)
                changed |= cell.Tick(deltaTime);
            if (!changed)
                return;

            if (NetworkTracer.UpdateConnections(Board))
                ConnectionMade?.Invoke();

            if (!IsSolved && NetworkTracer.IsSolved(Board))
            {
                IsSolved = true;
                foreach (Cell cell in Board.Cells)
                    cell.IsBlind = false;
                Solved?.Invoke();
            }
        }

        static Direction[,] CopyConnections(Board board)
        {
            var copy = new Direction[board.Width, board.Height];
            foreach (Cell cell in board.Cells)
                copy[cell.X, cell.Y] = cell.Connections;
            return copy;
        }
    }
}
