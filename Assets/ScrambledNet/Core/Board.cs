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
    /// <summary>The grid of cells. It accepts any size.</summary>
    public sealed class Board
    {
        public static readonly Direction[] Sides =
            { Direction.Left, Direction.Down, Direction.Right, Direction.Up };

        readonly Cell[,] cells;

        public Board(int width, int height, bool wraps)
        {
            Width = width;
            Height = height;
            Wraps = wraps;
            cells = new Cell[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    cells[x, y] = new Cell(x, y);
            Server = cells[0, 0];
        }

        public int Width { get; }
        public int Height { get; }
        public bool Wraps { get; }
        public Cell Server { get; set; }

        public Cell this[int x, int y] => cells[x, y];

        public IEnumerable<Cell> Cells
        {
            get { foreach (Cell cell in cells) yield return cell; }
        }

        // Returns the neighbor cell, or null past the edge of the board.
        public Cell GetNeighbor(Cell cell, Direction side)
        {
            int x = cell.X;
            int y = cell.Y;
            switch (side)
            {
                case Direction.Left:  x--; break;
                case Direction.Right: x++; break;
                case Direction.Up:    y--; break;   // y grows downwards, as in Java.
                case Direction.Down:  y++; break;
            }

            if (Wraps)
            {
                x = (x + Width) % Width;
                y = (y + Height) % Height;
            }
            else if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                return null;
            }
            return cells[x, y];
        }
    }
}
