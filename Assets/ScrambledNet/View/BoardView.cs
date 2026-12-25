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
using ScrambledNet.Core;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>Creates one CellView for each cell and frames the board in the camera.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        const float Margin = 1f;   // Room for the status bar.

        [SerializeField] CellView cellPrefab;
        [SerializeField] TileSprites tiles;
        [SerializeField] Camera boardCamera;
        [SerializeField] SpriteRenderer focusFrame;

        readonly Dictionary<Cell, CellView> views = new Dictionary<Cell, CellView>();
        Board board;

        public Board Board => board;

        public void Build(Board newBoard)
        {
            foreach (CellView view in views.Values)
                Destroy(view.gameObject);
            views.Clear();

            board = newBoard;
            foreach (Cell cell in board.Cells)
            {
                CellView view = Instantiate(cellPrefab, transform);
                view.transform.localPosition = GridToWorld(cell.X, cell.Y);
                views.Add(cell, view);
            }
        }

        public void Render(bool isSolved)
        {
            // Every frame, because the window or the phone may change its shape during a game.
            FitCamera();

            foreach (KeyValuePair<Cell, CellView> pair in views)
                pair.Value.Render(pair.Key, tiles, isSolved);
        }

        public void Shine(Cell cell)
        {
            views[cell].Shine();
        }

        // Puts the red frame of the keyboard around a cell. Null hides it.
        public void ShowFocus(Cell cell)
        {
            focusFrame.enabled = cell != null;
            if (cell != null)
                focusFrame.transform.localPosition = GridToWorld(cell.X, cell.Y);
        }

        // Converts a point of the screen into the cell under it.
        public bool TryGetCell(Vector2 screenPosition, out Cell cell)
        {
            Vector3 world = boardCamera.ScreenToWorldPoint(screenPosition);
            int x = Mathf.RoundToInt(world.x + (board.Width - 1) * 0.5f);
            int y = Mathf.RoundToInt((board.Height - 1) * 0.5f - world.y);

            bool isInside = x >= 0 && x < board.Width && y >= 0 && y < board.Height;
            cell = isInside ? board[x, y] : null;
            return isInside;
        }

        // Centers the board on the origin and flips the y axis.
        public Vector3 GridToWorld(int x, int y)
        {
            return new Vector3(
                x - (board.Width - 1) * 0.5f,
                (board.Height - 1) * 0.5f - y,
                0f);
        }

        // Chooses the zoom in which the whole board fits the screen.
        void FitCamera()
        {
            float halfHeight = board.Height * 0.5f + Margin;
            float halfWidth = board.Width * 0.5f;
            boardCamera.orthographicSize = Mathf.Max(halfHeight, halfWidth / boardCamera.aspect);
        }
    }
}
