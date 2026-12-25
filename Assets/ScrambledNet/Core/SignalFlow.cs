// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from Cell.java:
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
    /// <summary>
    /// The pulses of data that run along the cables. They only decorate: no rule uses them.
    /// Each bit is a pulse on that side of the cell.
    /// </summary>
    public sealed class SignalFlow
    {
        const int StepsBetweenPulses = 6;

        readonly Board board;
        Direction[,] incoming;            // From the border to the center.
        Direction[,] arriving;            // The next incoming, while a step is calculated.
        readonly Direction[,] outgoing;   // From the center to the border.
        int stepCount;

        public SignalFlow(Board board)
        {
            this.board = board;
            incoming = new Direction[board.Width, board.Height];
            arriving = new Direction[board.Width, board.Height];
            outgoing = new Direction[board.Width, board.Height];
        }

        public Direction GetIncoming(Cell cell)
        {
            return incoming[cell.X, cell.Y];
        }

        public Direction GetOutgoing(Cell cell)
        {
            return outgoing[cell.X, cell.Y];
        }

        // A cell that turns loses its pulses.
        public void Clear(Cell cell)
        {
            incoming[cell.X, cell.Y] = Direction.None;
            outgoing[cell.X, cell.Y] = Direction.None;
        }

        // Moves every pulse half a cell.
        public void Step()
        {
            // The new positions go to another array. Otherwise a pulse could cross
            // several cells in a single step, depending on the order of the loop.
            Array.Clear(arriving, 0, arriving.Length);
            bool isEmitting = stepCount % StepsBetweenPulses == 0;
            stepCount++;

            foreach (Cell cell in board.Cells)
            {
                Direction leaving = outgoing[cell.X, cell.Y];
                Direction arrived = incoming[cell.X, cell.Y];
                Direction next = Direction.None;

                foreach (Direction side in Board.Sides)
                {
                    if (!cell.HasConnection(side))
                        continue;

                    if (leaving.Has(side))
                        MoveToNeighbor(cell, side);

                    // What reached the center leaves by all the other sides.
                    if (arrived != Direction.None && !arrived.Has(side))
                        next |= side;

                    if (cell.IsServer && isEmitting)
                        next |= side;
                }
                outgoing[cell.X, cell.Y] = next;
            }

            (incoming, arriving) = (arriving, incoming);
        }

        void MoveToNeighbor(Cell cell, Direction side)
        {
            Cell neighbor = board.GetNeighbor(cell, side);
            if (neighbor != null && neighbor.HasConnection(side.Opposite()))
                arriving[neighbor.X, neighbor.Y] |= side.Opposite();
        }
    }
}
