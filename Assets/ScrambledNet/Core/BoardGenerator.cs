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
    /// <summary>Creates a solved network at random and then scrambles it.</summary>
    public sealed class BoardGenerator
    {
        const float MinimumFill = 0.85f;
        const int MaximumTries = 10;

        readonly Random random;

        // The same seed in Random always creates the same board.
        public BoardGenerator(Random random)
        {
            this.random = random;
        }

        // Rebuilds the network until it fills 85% of the board, up to 10 tries.
        public void Generate(Board board, LevelRules rules)
        {
            int minimumCells = (int)(board.Width * board.Height * MinimumFill);
            int used = 0;
            for (int tries = 0; used < minimumCells && tries < MaximumTries; tries++)
                used = CreateNetwork(board, rules);
        }

        // Turns each cell at random: -180, -90, 0 or +90 degrees.
        public void Scramble(Board board, LevelRules rules)
        {
            foreach (Cell cell in board.Cells)
            {
                cell.Turn(random.Next(4) - 2);
                cell.IsBlind = cell.Connections.CountConnections() >= rules.BlindFrom;
            }
        }

        int CreateNetwork(Board board, LevelRules rules)
        {
            foreach (Cell cell in board.Cells)
            {
                cell.Connections = Direction.None;
                cell.IsServer = false;
            }

            // The server is the root: the whole network grows from it.
            Cell server = board[random.Next(board.Width), random.Next(board.Height)];
            server.IsServer = true;
            board.Server = server;

            var pending = new Queue<Cell>();
            pending.Enqueue(server);
            int used = 1;
            if (CoinFlip() && TryGrow(board, server, pending)) used++;

            while (pending.Count > 0)
            {
                Cell cell = pending.Dequeue();
                if (CoinFlip())
                {
                    // Half of the time, the cell goes back to the end of the queue.
                    // This prevents very long and straight branches.
                    pending.Enqueue(cell);
                    continue;
                }

                if (TryGrow(board, cell, pending)) used++;
                if (CoinFlip() && TryGrow(board, cell, pending)) used++;
                if (rules.AllowsThirdBranch && random.Next(3) == 0
                    && TryGrow(board, cell, pending)) used++;
            }
            return used;
        }

        // Connects the cell to an empty neighbor, chosen at random.
        bool TryGrow(Board board, Cell cell, Queue<Cell> pending)
        {
            var freeSides = new List<Direction>();
            foreach (Direction side in Board.Sides)
            {
                Cell candidate = board.GetNeighbor(cell, side);
                if (candidate != null && candidate.IsEmpty && candidate != board.Server)
                    freeSides.Add(side);
            }
            if (freeSides.Count == 0)
                return false;

            Direction chosen = freeSides[random.Next(freeSides.Count)];
            Cell neighbor = board.GetNeighbor(cell, chosen);

            // The cable exists on both cells: there and back.
            cell.Connections |= chosen;
            neighbor.Connections |= chosen.Opposite();
            pending.Enqueue(neighbor);
            return true;
        }

        bool CoinFlip() => random.Next(2) == 0;
    }
}
