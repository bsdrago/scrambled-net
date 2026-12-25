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

        [Header("For testing, until the menu exists")]
        [SerializeField] SkillLevel level = SkillLevel.Novice;
        [Tooltip("Zero chooses a new board each time.")]
        [SerializeField] int seed;

        readonly GameSession session = new GameSession();

        void OnEnable()
        {
            boardInput.TurnRequested += OnTurnRequested;
            boardInput.LockRequested += OnLockRequested;
        }

        void OnDisable()
        {
            boardInput.TurnRequested -= OnTurnRequested;
            boardInput.LockRequested -= OnLockRequested;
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
        }

        void Update()
        {
            session.Tick(Time.deltaTime);
            boardView.Render(session.IsSolved);
        }

        void OnTurnRequested(Cell cell, int quarterTurn)
        {
            session.TurnCell(cell, quarterTurn);
        }

        void OnLockRequested(Cell cell)
        {
            session.ToggleLock(cell);
        }
    }
}
