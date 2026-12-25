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
        const float TurnDuration = 0.3f;
        const float ClearGain = 0.95f;

        [SerializeField] CellView cellPrefab;
        [SerializeField] TileSprites tiles;
        [SerializeField] Camera boardCamera;
        [SerializeField] SpriteRenderer focusFrame;

        readonly Dictionary<Cell, CellView> views = new Dictionary<Cell, CellView>();
        Board board;
        bool isTurned;
        float turnProgress;

        public Board Board => board;

        public void Build(Board newBoard)
        {
            foreach (CellView view in views.Values)
                Destroy(view.gameObject);
            views.Clear();

            board = newBoard;
            isTurned = false;     // A new board is already made for the shape of the window.
            turnProgress = 0f;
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
            FollowWindow();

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
            Vector3 point = transform.InverseTransformPoint(boardCamera.ScreenToWorldPoint(screenPosition));
            int x = Mathf.RoundToInt(point.x + (board.Width - 1) * 0.5f);
            int y = Mathf.RoundToInt((board.Height - 1) * 0.5f - point.y);

            bool isInside = x >= 0 && x < board.Width && y >= 0 && y < board.Height;
            cell = isInside ? board[x, y] : null;
            return isInside;
        }

        // Converts a step on the screen into a step on the board, which may be turned.
        public Vector2Int ScreenToGridStep(Vector2Int step)
        {
            Vector3 direction = Quaternion.Euler(0f, 0f, isTurned ? -TurnedAngle : 0f) * new Vector3(step.x, -step.y);
            return new Vector2Int(Mathf.RoundToInt(direction.x), -Mathf.RoundToInt(direction.y));
        }

        // Centers the board on the origin and flips the y axis.
        public Vector3 GridToWorld(int x, int y)
        {
            return new Vector3(
                x - (board.Width - 1) * 0.5f,
                (board.Height - 1) * 0.5f - y,
                0f);
        }

        // The game is the same, but it lies down or stands up to follow the window.
        // Turning, and not mirroring, keeps the clockwise turns of the cells clockwise.
        void FollowWindow()
        {
            float straightSize = GetCameraSize(board.Width, board.Height);
            float turnedSize = GetCameraSize(board.Height, board.Width);

            // It only changes for a clear gain, or an almost square window would make it hesitate.
            if (isTurned)
                isTurned = straightSize > turnedSize * ClearGain;
            else
                isTurned = turnedSize < straightSize * ClearGain;

            turnProgress = Mathf.MoveTowards(
                turnProgress, isTurned ? 1f : 0f, Time.deltaTime / TurnDuration);
            transform.localRotation = Quaternion.Euler(0f, 0f, TurnedAngle * turnProgress);
            boardCamera.orthographicSize = Mathf.Lerp(straightSize, turnedSize, turnProgress);
        }

        // In these directions, a phone turned to the left keeps each cell where it was.
        float TurnedAngle => board.Width > board.Height ? -90f : 90f;

        // The zoom in which a board of this size fits the screen.
        float GetCameraSize(int width, int height)
        {
            return Mathf.Max(height * 0.5f + Margin, width * 0.5f / boardCamera.aspect);
        }
    }
}
