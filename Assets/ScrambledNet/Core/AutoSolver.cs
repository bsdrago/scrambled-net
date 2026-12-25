// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from BoardView.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Collections.Generic;

namespace ScrambledNet.Core
{
    /// <summary>
    /// Finishes the board for the player. It does not think: it turns each cell back
    /// to the solution, from the server outwards, so that the signal is seen to spread.
    /// </summary>
    public sealed class AutoSolver
    {
        const float LongestStep = 0.8f;         // Seconds from one turn to the next.
        const float LongestTurn = 0.35f;
        const float LongestSolution = 90f;      // A huge board goes faster to respect it.

        readonly struct Move
        {
            public readonly Cell Cell;
            public readonly int QuarterTurn;

            public Move(Cell cell, int quarterTurn)
            {
                Cell = cell;
                QuarterTurn = quarterTurn;
            }
        }

        readonly Queue<Move> moves = new Queue<Move>();
        readonly float stepTime;
        float timer;
        Cell lastCell;

        public AutoSolver(Board board, Direction[,] solution)
        {
            FindMoves(board, solution);
            stepTime = Math.Min(LongestStep, LongestSolution / Math.Max(1, moves.Count));
        }

        public int MovesLeft => moves.Count;
        public bool IsFinished => moves.Count == 0 && (lastCell == null || !lastCell.IsTurning);

        // Starts the next turn when its time comes, and returns that cell. Otherwise, null.
        public Cell Tick(float deltaTime)
        {
            timer -= deltaTime;
            if (timer > 0f || moves.Count == 0)
                return null;

            timer = Math.Max(0f, timer + stepTime);     // Keeps the pace at any frame rate.
            Move move = moves.Dequeue();
            lastCell = move.Cell;
            lastCell.IsLocked = false;
            lastCell.IsBlind = false;
            lastCell.Turn(move.QuarterTurn, Math.Min(LongestTurn, stepTime));
            return lastCell;
        }

        // Breadth-first search over the solved network.
        void FindMoves(Board board, Direction[,] solution)
        {
            var visited = new HashSet<Cell> { board.Server };
            var pending = new Queue<Cell>();
            pending.Enqueue(board.Server);

            while (pending.Count > 0)
            {
                Cell cell = pending.Dequeue();
                Direction target = solution[cell.X, cell.Y];
                AddMoves(cell, target);

                foreach (Direction side in Board.Sides)
                {
                    if (!target.Has(side))
                        continue;
                    Cell neighbor = board.GetNeighbor(cell, side);
                    if (neighbor != null && visited.Add(neighbor))
                        pending.Enqueue(neighbor);
                }
            }
        }

        // The shortest way: one turn to either side, or two.
        void AddMoves(Cell cell, Direction target)
        {
            Direction current = GetFinalConnections(cell);
            if (current == target)
                return;

            if (current.RotateCounterclockwise() == target)
            {
                moves.Enqueue(new Move(cell, -1));
                return;
            }
            while (current != target)
            {
                moves.Enqueue(new Move(cell, 1));
                current = current.RotateClockwise();
            }
        }

        // The cell may still be turning. What counts is where it will stop.
        static Direction GetFinalConnections(Cell cell)
        {
            Direction final = cell.Connections;
            for (int i = 0; i < Math.Abs(cell.PendingTurns); i++)
                final = cell.PendingTurns > 0 ? final.RotateClockwise() : final.RotateCounterclockwise();
            return final;
        }
    }
}
