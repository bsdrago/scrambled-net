// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using ScrambledNet.Core;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>Connects the rules to the screen: first the logic moves, then it is drawn.</summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] BoardView boardView;
        [SerializeField] BoardInput boardInput;
        [SerializeField] SignalView signalView;
        [SerializeField] StatusBar statusBar;

        [Header("For testing, until the menu exists")]
        [SerializeField] SkillLevel level = SkillLevel.Novice;
        [Tooltip("Zero chooses a new board each time.")]
        [SerializeField] int seed;

        readonly GameSession session = new GameSession();
        Cell lastTurnedCell;

        void OnEnable()
        {
            boardInput.TurnRequested += OnTurnRequested;
            boardInput.LockRequested += OnLockRequested;
            session.Solved += OnSolved;
        }

        void OnDisable()
        {
            boardInput.TurnRequested -= OnTurnRequested;
            boardInput.LockRequested -= OnLockRequested;
            session.Solved -= OnSolved;
        }

        void Start()
        {
            StartGame(level);
        }

        public void StartGame(SkillLevel newLevel)
        {
            bool isPortrait = Screen.height >= Screen.width;
            var random = seed == 0 ? new System.Random() : new System.Random(seed);
            session.StartGame(newLevel, isPortrait, random);
            boardView.Build(session.Board);
            signalView.Build(boardView);
            lastTurnedCell = null;
        }

        void Update()
        {
            session.Tick(Time.deltaTime);
            boardView.Render(session.IsSolved);
            statusBar.Render(session);
            signalView.Render(session.State == GameState.Running ? Time.deltaTime : 0f);
        }

        void OnTurnRequested(Cell cell, int quarterTurn)
        {
            if (!session.TurnCell(cell, quarterTurn))
            {
                boardView.Shine(cell);     // Locked or empty.
                return;
            }
            lastTurnedCell = cell;
            signalView.Clear(cell);
        }

        void OnLockRequested(Cell cell)
        {
            if (!session.ToggleLock(cell))
                boardView.Shine(cell);
        }

        // Shows the cell that completed the network. It may have been the scramble itself.
        void OnSolved()
        {
            if (lastTurnedCell != null)
                boardView.Shine(lastTurnedCell);
        }
    }
}
