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

using System.Collections.Generic;

namespace ScrambledNet.Core
{
    /// <summary>Finds the cells that receive the signal and tells if the game is won.</summary>
    public static class NetworkTracer
    {
        // Marks the cells connected to the server. Returns true if any of them is new.
        public static bool UpdateConnections(Board board)
        {
            var reached = new HashSet<Cell>();
            var pending = new Queue<Cell>();

            if (!board.Server.IsTurning)
            {
                reached.Add(board.Server);
                pending.Enqueue(board.Server);
            }

            while (pending.Count > 0)
            {
                Cell cell = pending.Dequeue();
                foreach (Direction side in Board.Sides)
                {
                    Cell neighbor = board.GetNeighbor(cell, side);
                    if (neighbor == null || reached.Contains(neighbor))
                        continue;

                    // The two cables must meet.
                    if (cell.HasConnection(side)
                        && neighbor.HasConnection(side.Opposite()))
                    {
                        reached.Add(neighbor);
                        pending.Enqueue(neighbor);
                    }
                }
            }

            bool hasNewConnection = false;
            foreach (Cell cell in board.Cells)
            {
                bool isReached = reached.Contains(cell);
                if (isReached && !cell.IsConnected)
                    hasNewConnection = true;
                cell.IsConnected = isReached;
            }
            return hasNewConnection;
        }

        // Victory: no terminal was left out. Call UpdateConnections first.
        public static bool IsSolved(Board board)
        {
            foreach (Cell cell in board.Cells)
            {
                if (cell.Connections.CountConnections() == 1 && !cell.IsConnected)
                    return false;
            }
            return true;
        }

        // Cells that were left over. It can be more than zero even after a victory.
        public static int CountUnusedCells(Board board)
        {
            int unused = 0;
            foreach (Cell cell in board.Cells)
            {
                if (!cell.IsEmpty && !cell.IsConnected)
                    unused++;
            }
            return unused;
        }
    }
}
