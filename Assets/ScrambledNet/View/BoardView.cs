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
        const float Margin = 1f;   // In cells, above and below the board.
        const float SmallestCellForMouse = 0.4f;    // In inches, about 10 mm.
        const float SmallestCellForFinger = 0.28f;  // About 7 mm: phones are held closer.
        const float DefaultDpi = 96f;
        const float TurnDuration = 0.3f;
        const float ClearGain = 0.95f;

        [SerializeField] CellView cellPrefab;
        [SerializeField] Camera boardCamera;
        [SerializeField] SpriteRenderer focusFrame;
        [SerializeField] SpriteRenderer edge;     // Behind the cells: it appears between them.

        readonly Dictionary<Cell, CellView> views = new Dictionary<Cell, CellView>();
        Board board;
        Theme theme;
        bool wasWindowWide;
        bool isTurned;
        float turnProgress;

        public Board Board => board;
        public bool MadeForWideWindow => wasWindowWide;

        // The part of the screen height that the status bar covers, from 0 to 1.
        public float BarShare { get; set; }

        // The part of the screen width that the camera of a phone may cover, on each side.
        public float SideShare { get; set; }

        public void SetTheme(Theme newTheme)
        {
            theme = newTheme;
            boardCamera.backgroundColor = theme.background;
            focusFrame.sprite = theme.Sprites.focus;
            focusFrame.color = theme.focus;
            edge.color = theme.tileEdge;
        }

        // A saved board may have been made for a window of the other shape. If so, it turns.
        public void Build(Board newBoard, bool? madeForWideWindow = null)
        {
            foreach (CellView view in views.Values)
                Destroy(view.gameObject);
            views.Clear();

            board = newBoard;
            wasWindowWide = madeForWideWindow ?? IsWindowWide;
            isTurned = false;     // A new board already has the shape that the player wants.
            turnProgress = 0f;
            edge.transform.localScale = new Vector3(board.Width, board.Height, 1f);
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
                pair.Value.Render(pair.Key, theme, isSolved);
        }

        public void Shine(Cell cell)
        {
            views[cell].Shine();
        }

        // Puts the frame of the keyboard around a cell. Null hides it.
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

            // The player may choose a tall board in a wide window. It stays as chosen until
            // the window itself changes its shape.
            bool hasNewShape = IsWindowWide != wasWindowWide;

            // It only changes for a clear gain, or an almost square window would make it hesitate.
            if (isTurned)
                isTurned = hasNewShape && straightSize > turnedSize * ClearGain;
            else
                isTurned = hasNewShape && turnedSize < straightSize * ClearGain;

            turnProgress = Mathf.MoveTowards(
                turnProgress, isTurned ? 1f : 0f, Time.deltaTime / TurnDuration);
            transform.localRotation = Quaternion.Euler(0f, 0f, TurnedAngle * turnProgress);
            boardCamera.orthographicSize = Mathf.Lerp(straightSize, turnedSize, turnProgress);
        }

        bool IsWindowWide => boardCamera.aspect > 1f;

        // In these directions, a phone turned to the left keeps each cell where it was.
        float TurnedAngle => board.Width > board.Height ? -90f : 90f;

        // The zoom in which a board of this size fits the screen.
        float GetCameraSize(int width, int height)
        {
            float halfHeight = height * 0.5f;
            float besideMargin = halfHeight + Margin;
            float belowBar = halfHeight / (1f - 2f * BarShare);   // The bar may be taller than a cell.
            float besideEdges = width * 0.5f / (boardCamera.aspect * (1f - 2f * SideShare));
            return Mathf.Max(besideMargin, belowBar, besideEdges);
        }

        // The largest board, in columns and rows, whose cells are still easy to hit now.
        public Vector2Int GetLargestSize()
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi : DefaultDpi;
            float cell = dpi * (Application.isMobilePlatform ? SmallestCellForFinger : SmallestCellForMouse);
            float margin = Mathf.Max(cell * Margin, boardCamera.pixelHeight * BarShare);

            int columns = (int)(boardCamera.pixelWidth * (1f - 2f * SideShare) / cell);
            int rows = (int)((boardCamera.pixelHeight - 2f * margin) / cell);
            return new Vector2Int(
                Mathf.Clamp(columns, BoardSize.Minimum, BoardSize.Maximum),
                Mathf.Clamp(rows, BoardSize.Minimum, BoardSize.Maximum));
        }
    }
}
