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
using ScrambledNet.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    /// <summary>
    /// Translates the finger, the mouse and the keyboard into the same two requests:
    /// turn a cell or lock it. It does not know the rules.
    /// </summary>
    public sealed class BoardInput : MonoBehaviour
    {
        const float LongPressTime = 0.65f;

        [SerializeField] BoardView boardView;
        [SerializeField] InputActionAsset actions;
        [SerializeField] PanelRenderer screens;

        public event Action<Cell, int> TurnRequested;
        public event Action<Cell> LockRequested;

        InputActionMap keys;
        InputAction focusUp;
        InputAction focusDown;
        InputAction focusLeft;
        InputAction focusRight;
        InputAction turnClockwise;
        InputAction turnCounterclockwise;
        InputAction toggleLock;

        VisualElement screensRoot;
        Board board;
        Cell pressedCell;
        Cell focusedCell;
        float pressedTime;

        void Awake()
        {
            // The keys are in the asset, and not here, so they can be changed without code.
            keys = actions.FindActionMap("Board", true);
            focusUp = keys.FindAction("FocusUp", true);
            focusDown = keys.FindAction("FocusDown", true);
            focusLeft = keys.FindAction("FocusLeft", true);
            focusRight = keys.FindAction("FocusRight", true);
            turnClockwise = keys.FindAction("TurnClockwise", true);
            turnCounterclockwise = keys.FindAction("TurnCounterclockwise", true);
            toggleLock = keys.FindAction("ToggleLock", true);

            screens.RegisterUIReloadCallback(OnScreensReload);
        }

        void OnDestroy()
        {
            if (screens != null)
                screens.UnregisterUIReloadCallback(OnScreensReload);
        }

        void OnScreensReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            screensRoot = root;
        }

        void OnEnable()
        {
            keys.Enable();
        }

        void OnDisable()
        {
            keys.Disable();
            pressedCell = null;
        }

        void Update()
        {
            if (board != boardView.Board)
                ForgetOldBoard();
            if (board == null)
                return;

            // Pointer is the mouse on a computer and the finger on a phone.
            if (Pointer.current != null)
                ReadPointer(Pointer.current);
            ReadKeys();
        }

        void ForgetOldBoard()
        {
            board = boardView.Board;
            pressedCell = null;
            focusedCell = null;
            boardView.ShowFocus(null);
        }

        void ReadPointer(Pointer pointer)
        {
            // A shortcut for whoever has a mouse. Holding also locks, there and on a phone.
            if (pointer is Mouse mouse
                && mouse.rightButton.wasPressedThisFrame
                && TryPress(mouse, out Cell lockedCell))
            {
                pressedCell = null;     // With both buttons down, the left one no longer turns.
                LockRequested?.Invoke(lockedCell);
                return;
            }

            if (pointer.press.wasPressedThisFrame && TryPress(pointer, out Cell cell))
            {
                pressedCell = cell;
                pressedTime = 0f;
            }

            if (pressedCell == null)
                return;

            pressedTime += Time.unscaledDeltaTime;
            if (pointer.press.wasReleasedThisFrame)
            {
                TurnRequested?.Invoke(pressedCell, 1);
                pressedCell = null;
            }
            else if (!pointer.press.isPressed)
            {
                pressedCell = null;     // The release was lost, as when the window loses the focus.
            }
            else if (pressedTime >= LongPressTime)
            {
                LockRequested?.Invoke(pressedCell);
                pressedCell = null;     // Lifting the finger no longer counts as a tap.
            }
        }

        bool TryPress(Pointer pointer, out Cell cell)
        {
            Vector2 position = pointer.position.ReadValue();
            if (IsOverScreens(position))
            {
                cell = null;
                return false;
            }
            if (!boardView.TryGetCell(position, out cell))
                return false;

            // The frame is only for the keyboard, but it continues from the last touch.
            focusedCell = cell;
            boardView.ShowFocus(null);
            return true;
        }

        // Without this, choosing an item of a menu would also turn the cell behind it.
        bool IsOverScreens(Vector2 screenPosition)
        {
            IPanel panel = screensRoot?.panel;
            if (panel == null)
                return false;

            // The y axis of UI Toolkit grows downward.
            screenPosition.y = Screen.height - screenPosition.y;
            return panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, screenPosition)) != null;
        }

        void ReadKeys()
        {
            if (focusUp.WasPressedThisFrame())
                MoveFocus(0, -1);
            else if (focusDown.WasPressedThisFrame())
                MoveFocus(0, 1);
            else if (focusLeft.WasPressedThisFrame())
                MoveFocus(-1, 0);
            else if (focusRight.WasPressedThisFrame())
                MoveFocus(1, 0);
            else if (turnClockwise.WasPressedThisFrame())
                TurnRequested?.Invoke(ShowFocusedCell(), 1);
            else if (turnCounterclockwise.WasPressedThisFrame())
                TurnRequested?.Invoke(ShowFocusedCell(), -1);
            else if (toggleLock.WasPressedThisFrame())
                LockRequested?.Invoke(ShowFocusedCell());
        }

        // Leaving by one side enters by the other, at every level.
        void MoveFocus(int dx, int dy)
        {
            Cell from = ShowFocusedCell();
            Vector2Int step = boardView.ScreenToGridStep(new Vector2Int(dx, dy));
            focusedCell = board[
                (from.X + step.x + board.Width) % board.Width,
                (from.Y + step.y + board.Height) % board.Height];
            ShowFocusedCell();
        }

        // The keyboard starts at the server.
        Cell ShowFocusedCell()
        {
            focusedCell ??= board.Server;
            boardView.ShowFocus(focusedCell);
            return focusedCell;
        }
    }
}
