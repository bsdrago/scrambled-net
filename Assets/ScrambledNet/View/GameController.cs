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
using UnityEngine.InputSystem;

namespace ScrambledNet.View
{
    /// <summary>Connects the rules to the screen: first the logic moves, then it is drawn.</summary>
    public sealed class GameController : MonoBehaviour
    {
        // Time to see the network light up before the victory screen.
        const float VictoryDelay = 1.2f;

        [SerializeField] BoardView boardView;
        [SerializeField] BoardInput boardInput;
        [SerializeField] SignalView signalView;
        [SerializeField] StatusBar statusBar;
        [SerializeField] GameScreens screens;
        [SerializeField] InputActionAsset actions;

        [Header("First game")]
        [SerializeField] SkillLevel level = SkillLevel.Novice;
        [Tooltip("Zero chooses a new board each time.")]
        [SerializeField] int seed;

        readonly GameSession session = new GameSession();
        InputActionMap keys;
        InputAction pauseKey;
        InputAction menuKey;
        Cell lastTurnedCell;
        bool isVictoryPending;
        float victoryTimer;

        void Awake()
        {
            keys = actions.FindActionMap("Game", true);
            pauseKey = keys.FindAction("Pause", true);
            menuKey = keys.FindAction("Menu", true);
        }

        void OnEnable()
        {
            boardInput.TurnRequested += OnTurnRequested;
            boardInput.LockRequested += OnLockRequested;
            session.Solved += OnSolved;
            statusBar.MenuRequested += ToggleMenu;
            screens.NewGameRequested += OnNewGameRequested;
            screens.AnimationChanged += OnAnimationChanged;
            keys.Enable();
        }

        void OnDisable()
        {
            boardInput.TurnRequested -= OnTurnRequested;
            boardInput.LockRequested -= OnLockRequested;
            session.Solved -= OnSolved;
            statusBar.MenuRequested -= ToggleMenu;
            screens.NewGameRequested -= OnNewGameRequested;
            screens.AnimationChanged -= OnAnimationChanged;
            keys.Disable();
        }

        void Start()
        {
            StartGame(level);
            screens.Show(ScreenId.Welcome);
        }

        public void StartGame(SkillLevel newLevel)
        {
            bool isPortrait = Screen.height >= Screen.width;
            var random = seed == 0 ? new System.Random() : new System.Random(seed);
            UpdateSizeLimit();
            if (screens.CustomSize is Vector2Int size)
                session.StartGame(newLevel, size.x, size.y, random);
            else
                session.StartGame(newLevel, isPortrait, random);
            boardView.Build(session.Board);
            signalView.Build(boardView);
            lastTurnedCell = null;
            isVictoryPending = false;
            screens.SetLevel(newLevel);
            screens.Close();
        }

        void Update()
        {
            ReadKeys();
            UpdateSizeLimit();

            // One rule for every screen: while the board is covered, the game is paused.
            if (screens.CoversBoard)
                session.Pause();
            else
                session.Resume();
            boardInput.enabled = !screens.IsOpen;

            session.Tick(Time.deltaTime);
            UpdateVictory();
            boardView.Render(session.IsSolved);
            statusBar.Render(session);
            signalView.Render(session.State == GameState.Running ? Time.deltaTime : 0f);
        }

        // The window may change at any moment, and with it the largest board that fits.
        void UpdateSizeLimit()
        {
            boardView.BarShare = statusBar.ScreenShare;
            screens.SetSizeLimit(boardView.GetLargestSize());
        }

        void ReadKeys()
        {
            if (menuKey.WasPressedThisFrame())
                ToggleMenu();
            else if (pauseKey.WasPressedThisFrame() && !screens.IsOpen)
                screens.Show(ScreenId.Paused);
            else if (pauseKey.WasPressedThisFrame() && screens.Current == ScreenId.Paused)
                screens.Close();
        }

        // The Menu button and Esc open the menu, or leave the screen that is open.
        void ToggleMenu()
        {
            if (!screens.IsOpen || screens.Current == ScreenId.About)
                screens.Show(ScreenId.Menu);
            else
                screens.Close();
        }

        void UpdateVictory()
        {
            if (!isVictoryPending || screens.IsOpen)
                return;

            victoryTimer -= Time.deltaTime;
            if (victoryTimer <= 0f)
            {
                isVictoryPending = false;
                screens.ShowVictory(session);
            }
        }

        // The player went to another window. In the editor this would only get in the way.
        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !Application.isEditor)
                PauseIfPlaying();
        }

        void OnApplicationPause(bool isPaused)
        {
            if (isPaused && !Application.isEditor)
                PauseIfPlaying();
        }

        void PauseIfPlaying()
        {
            if (session.State == GameState.Running && !session.IsSolved && !screens.IsOpen)
                screens.Show(ScreenId.Paused);
        }

        void OnNewGameRequested(SkillLevel newLevel)
        {
            SkillLevel oldLevel = session.Level;
            StartGame(newLevel);

            // The rules change at Master, and again at Insane.
            if (newLevel > oldLevel && newLevel >= SkillLevel.Master)
                screens.ShowRules(newLevel);
        }

        void OnAnimationChanged(bool isAnimated)
        {
            signalView.enabled = isAnimated;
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

            isVictoryPending = !session.SolverUsed;
            victoryTimer = VictoryDelay;
        }
    }
}
