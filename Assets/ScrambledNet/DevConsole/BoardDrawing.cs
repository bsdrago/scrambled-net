// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Text;
using ScrambledNet.Core;

namespace ScrambledNet.DevConsole
{
    /// <summary>Draws a board with text lines.</summary>
    public static class BoardDrawing
    {
        // One symbol for each number from 0 to 15. Terminals have a double line.
        const string Symbols = "\u00B7\u2562\u2564\u2510\u255F\u2500\u250C\u252C"
                             + "\u2567\u2518\u2502\u2524\u2514\u2534\u251C\u253C";

        const string ConnectedColor = "#6EE682";
        const string DisconnectedColor = "#6B7588";
        const string LockedMark = "<mark=#FFD24D40>";

        // Each cell takes three characters, so the cables meet between cells.
        public static string Draw(Board board)
        {
            var text = new StringBuilder();
            for (int y = 0; y < board.Height; y++)
            {
                if (y > 0)
                    text.Append('\n');
                for (int x = 0; x < board.Width; x++)
                    AppendCell(text, board[x, y]);
            }
            return text.ToString();
        }

        // The same drawing, with coordinates. Connected cells are green and locked ones are marked.
        public static string DrawGame(Board board)
        {
            var text = new StringBuilder("   ");
            for (int x = 0; x < board.Width; x++)
                text.Append($"{x,2} ");

            for (int y = 0; y < board.Height; y++)
            {
                text.Append($"\n{y,2} ");
                for (int x = 0; x < board.Width; x++)
                {
                    Cell cell = board[x, y];
                    text.Append("<color=").Append(cell.IsConnected ? ConnectedColor : DisconnectedColor).Append('>');
                    if (cell.IsLocked)
                        text.Append(LockedMark);
                    AppendCell(text, cell);
                    if (cell.IsLocked)
                        text.Append("</mark>");
                    text.Append("</color>");
                }
            }
            return text.ToString();
        }

        static void AppendCell(StringBuilder text, Cell cell)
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
