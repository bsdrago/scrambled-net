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

        // The browser may close the page without warning, so leaving is not the only moment to save.
        const float SaveInterval = 5f;
        const float SaveDelayAfterMove = 0.5f;

        // Phones would stay at 30 frames per second. The other platforms follow the screen.
        public const int PhoneFrameRate = 60;

        [SerializeField] BoardView boardView;
        [SerializeField] BoardInput boardInput;
        [SerializeField] SignalView signalView;
        [SerializeField] StatusBar statusBar;
        [SerializeField] GameScreens screens;
        [SerializeField] SoundPlayer sounds;
        [SerializeField] InputActionAsset actions;

        [Header("First game, before there is a saved one")]
        [SerializeField] SkillLevel level = SkillLevel.Novice;
        [Tooltip("Zero continues the saved game, or chooses a new board. "
            + "Another number always starts this level with this board.")]
        [SerializeField] int seed;

        readonly GameSession session = new GameSession();
        InputActionMap keys;
        InputAction pauseKey;
        InputAction menuKey;
        HighScores highScores;
        NewRecord newRecord;
        Cell lastTurnedCell;
        DailyRanking ranking;
        bool isDailyStarting;
        bool isStartPending;
        bool isVictoryPending;
        bool wasSolving;
        float victoryTimer;
        float saveTimer;

        void Awake()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = PhoneFrameRate;

            keys = actions.FindActionMap("Game", true);
            pauseKey = keys.FindAction("Pause", true);
            menuKey = keys.FindAction("Menu", true);
            highScores = SaveStore.ReadHighScores();
            screens.HighScores = highScores;
            screens.DailyHistory = SaveStore.ReadDailyHistory();
            ranking = new DailyRanking(RankingService.Load());
            screens.Ranking = ranking;
        }

        void OnEnable()
        {
            boardInput.TurnRequested += OnTurnRequested;
            boardInput.LockRequested += OnLockRequested;
            session.ConnectionMade += OnConnectionMade;
            session.Solved += OnSolved;
            session.SolverTurned += OnSolverTurned;
            statusBar.MenuRequested += ToggleMenu;
            statusBar.StopRequested += session.StopSolver;
            screens.SolveRequested += OnSolveRequested;
            screens.StopRequested += OnStopRequested;
            screens.NewGameRequested += OnNewGameRequested;
            screens.DailyRequested += OnDailyRequested;
            screens.DailyOpened += OnDailyOpened;
            screens.MyGameRequested += OnMyGameRequested;
            screens.AnimationChanged += OnAnimationChanged;
            screens.SoundChanged += OnSoundChanged;
            screens.ThemeChanged += OnThemeChanged;
            keys.Enable();
        }

        void OnDisable()
        {
            boardInput.TurnRequested -= OnTurnRequested;
            boardInput.LockRequested -= OnLockRequested;
            session.ConnectionMade -= OnConnectionMade;
            session.Solved -= OnSolved;
            session.SolverTurned -= OnSolverTurned;
            statusBar.MenuRequested -= ToggleMenu;
            statusBar.StopRequested -= session.StopSolver;
            screens.SolveRequested -= OnSolveRequested;
            screens.StopRequested -= OnStopRequested;
            screens.NewGameRequested -= OnNewGameRequested;
            screens.DailyRequested -= OnDailyRequested;
            screens.DailyOpened -= OnDailyOpened;
            screens.MyGameRequested -= OnMyGameRequested;
            screens.AnimationChanged -= OnAnimationChanged;
            screens.SoundChanged -= OnSoundChanged;
            screens.ThemeChanged -= OnThemeChanged;
            keys.Disable();
        }

        void Start()
        {
            Settings settings = screens.Settings;
            sounds.SetMode(settings.soundMode);
            signalView.enabled = settings.isAnimated;
            OnThemeChanged(screens.CurrentTheme);

            if (seed == 0 && (settings.openDaily != Settings.NoDaily
                    && ContinueGame(SaveStore.ReadDaily(Today, (SkillLevel)settings.openDaily))
                || ContinueGame(SaveStore.ReadGame())))
            {
                screens.ShowFirst(ScreenId.Paused);
                OpenFromReminder();
                return;
            }
            StartGame(seed == 0 && SaveStore.HasSettings ? settings.level : level);
            screens.ShowFirst(ScreenId.Welcome);
            OpenFromReminder();
        }

        static int Today => DailyChallenge.GetDay(System.DateTime.UtcNow);

        bool ContinueGame(SavedGame saved)
        {
            if (!session.Restore(saved))
                return false;

            ShowGame(saved.wideWindow);
            return true;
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
            ShowGame(null);
            isStartPending = true;
            screens.Close();
        }

        void ShowGame(bool? madeForWideWindow)
        {
            boardView.Build(session.Board, madeForWideWindow);
            signalView.Build(boardView);
            lastTurnedCell = null;
            isStartPending = false;
            isVictoryPending = false;
            saveTimer = 0f;
            screens.SetGame(session.Level, session.IsDaily);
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
            boardInput.enabled = !screens.IsOpen && !session.IsSolving;
            screens.SetSolver(session.IsSolving, session.IsSolved);

            PlayStart();
            session.Tick(Time.deltaTime);
            UpdateSolverFrame();
            UpdateVictory();
            UpdateSave();
            boardView.Render(session.IsSolved);
            statusBar.Render(session);
            signalView.Render(session.State == GameState.Running ? Time.deltaTime : 0f);
        }

        // The window may change at any moment, and with it the largest board that fits.
        void UpdateSizeLimit()
        {
            boardView.BarShare = statusBar.ScreenShare;
            boardView.SideShare = ScreenLayout.SideShare;
            screens.SetSizeLimit(boardView.GetLargestSize());
        }

        void ReadKeys()
        {
            if (screens.IsReadingKey)
                return;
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
            if (screens.Current == ScreenId.Themes)
                screens.CloseThemes();
            else if (screens.Current == ScreenId.Colors)
                screens.CloseColors();
            else if (screens.Current == ScreenId.Keys)
                screens.CloseKeys();
            else if (screens.Current == ScreenId.Languages)
                screens.CloseLanguages();
            else if (screens.Current == ScreenId.Join)
                screens.CloseJoin();
            else if (screens.Current == ScreenId.Countries)
                screens.CloseCountries();
            else if (screens.Current == ScreenId.Reminder)
                screens.Reminder.Close();
            else if (screens.Current == ScreenId.Report)
                screens.CloseReport();
            else if (screens.Current is ScreenId.History or ScreenId.Ranking)
                screens.CloseResult();
            else if (screens.Current == ScreenId.Records)
                screens.Show(ScreenId.Results);
            else if (!screens.IsOpen || screens.Current == ScreenId.About
                || screens.Current == ScreenId.Help
                || screens.Current == ScreenId.Daily
                || screens.Current is ScreenId.NewGame or ScreenId.Results or ScreenId.Options)
                screens.Show(ScreenId.Menu);
            else
                screens.Close();
        }

        // The welcome or the rules may still cover a new game. It begins when they close.
        void PlayStart()
        {
            if (!isStartPending || session.State != GameState.Running)
                return;

            isStartPending = false;
            sounds.Play(sounds.start);
        }

        // The frame of the keyboard shows where the solver is. It leaves with the solver.
        void UpdateSolverFrame()
        {
            if (wasSolving && !session.IsSolving)
                boardView.ShowFocus(null);
            wasSolving = session.IsSolving;
        }

        void UpdateVictory()
        {
            if (!isVictoryPending || screens.IsOpen)
                return;

            victoryTimer -= Time.deltaTime;
            if (victoryTimer <= 0f)
            {
                isVictoryPending = false;
                screens.ShowVictory(session, newRecord);
            }
        }

        void UpdateSave()
        {
            if (session.State != GameState.Running || session.IsSolved)
                return;

            saveTimer -= Time.unscaledDeltaTime;
            if (saveTimer <= 0f)
                SaveGame();
        }

        void SaveSoon()
        {
            saveTimer = Mathf.Min(saveTimer, SaveDelayAfterMove);
        }

        // A solved game has nothing to continue: the next opening begins another one.
        void SaveGame()
        {
            saveTimer = SaveInterval;
            if (session.IsSolved)
            {
                SaveStore.DeleteGame(session);
                return;
            }
            SavedGame saved = session.Save();
            saved.wideWindow = boardView.MadeForWideWindow;
            SaveStore.WriteGame(saved);
        }

        void OnApplicationQuit()
        {
            SaveGame();
        }

        // The player went to another window. In the editor this would only get in the way.
        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus || session.Board == null)
                return;
            SaveGame();
            if (!Application.isEditor)
                PauseIfPlaying();
        }

        void OnApplicationPause(bool isPaused)
        {
            if (session.Board == null)
                return;
            if (!isPaused)
            {
                OpenFromReminder();
                return;
            }
            screens.Reminder.Plan();
            SaveGame();
            if (!Application.isEditor)
                PauseIfPlaying();
        }

        void OpenFromReminder()
        {
            if (screens.Reminder.TakeOpening())
                screens.ShowDaily();
        }

        void PauseIfPlaying()
        {
            if (session.State == GameState.Running && !session.IsSolved && !screens.IsOpen)
                screens.Show(ScreenId.Paused);
        }

        void OnNewGameRequested(SkillLevel newLevel)
        {
            // The challenge waits in its own place, and does not count as a level already known.
            SkillLevel oldLevel = screens.Settings.level;
            if (session.IsDaily)
                SaveGame();
            StartGame(newLevel);

            // The rules change at Master, and again at Insane.
            if (newLevel > oldLevel && newLevel >= SkillLevel.Master)
                screens.ShowRules(newLevel);
        }

        async void OnDailyOpened()
        {
            bool isKnown = await ranking.FindSeed(Today);
            if (this == null)
                return;
            screens.RefreshDaily(isKnown);
            await ranking.SendResults();
        }

        // Continues a challenge of today, or begins it. The other games wait in their own places.
        async void OnDailyRequested(SkillLevel newLevel)
        {
            if (isDailyStarting)
                return;
            SaveGame();
            if (ContinueDaily(SaveStore.ReadDaily(Today, newLevel), false))
                return;

            isDailyStarting = true;
            int day = Today;
            long dailySeed = await ranking.GetSeed(day);
            isDailyStarting = false;

            // The player may have left the list meanwhile.
            if (this == null || screens.Current != ScreenId.Daily)
                return;
            SaveGame();
            if (ContinueDaily(SaveStore.ReadDaily(day, newLevel), true))
                return;
            screens.Close();
            session.StartDaily(day, newLevel, dailySeed);
            ShowGame(false);
            isStartPending = true;
            if (newLevel > screens.Settings.level && newLevel >= SkillLevel.Master)
                screens.ShowRules(newLevel);
        }

        // A board that was only opened gives its place to the real one, so it waits for the seed.
        bool ContinueDaily(SavedGame saved, bool hasAsked)
        {
            if (saved == null || !saved.HasBegun && (!hasAsked || ranking.IsOutside(saved)))
                return false;

            bool isOpen = session.Day == saved.day && session.Level == (SkillLevel)saved.level && !session.IsSolved;
            if (!isOpen && !ContinueGame(saved))
                return false;
            screens.Close();
            return true;
        }

        void OnMyGameRequested()
        {
            SaveGame();
            if (ContinueGame(SaveStore.ReadGame()))
                screens.Close();
            else
                StartGame(screens.Settings.level);
        }

        // Later games on the same board are only for fun, because the player already knows it.
        void SaveDailyResult()
        {
            if (!session.IsDaily)
                return;
            SavedGame result = session.Save();
            if (!ranking.CanKeep(result, SaveStore.ReadDailyResult(session.Day, session.Level)))
                return;

            SaveStore.WriteDailyResult(result);
            screens.DailyHistory.Replace(session.Day, session.Level, session.Clicks, session.ElapsedTime);
            SaveStore.WriteDailyHistory(screens.DailyHistory);
            _ = ranking.SendResults();
            screens.Reminder.Plan();
        }

        void OnAnimationChanged(bool isAnimated)
        {
            signalView.enabled = isAnimated;
        }

        void OnThemeChanged(Theme theme)
        {
            boardView.SetTheme(theme);
            signalView.SetTheme(theme);
        }

        // The sample lets the player hear the new volume.
        void OnSoundChanged(SoundMode mode)
        {
            sounds.SetMode(mode);
            sounds.Play(sounds.pop);
        }

        void OnSolveRequested()
        {
            session.StartSolver();
            screens.Close();
        }

        void OnStopRequested()
        {
            session.StopSolver();
            screens.Close();
        }

        void OnSolverTurned(Cell cell)
        {
            boardView.ShowFocus(cell);
            signalView.Clear(cell);
            lastTurnedCell = cell;
        }

        void OnTurnRequested(Cell cell, int quarterTurn)
        {
            if (!session.TurnCell(cell, quarterTurn))
            {
                boardView.Shine(cell);     // Locked or empty.
                sounds.Play(sounds.click);
                return;
            }
            sounds.Play(sounds.turn);
            SaveSoon();
            lastTurnedCell = cell;
            signalView.Clear(cell);
        }

        void OnLockRequested(Cell cell)
        {
            if (session.ToggleLock(cell))
            {
                sounds.Play(sounds.pop);
                SaveSoon();
                return;
            }
            boardView.Shine(cell);     // Empty.
            sounds.Play(sounds.click);
        }

        // The scramble at the start also makes connections, but not by the player.
        void OnConnectionMade()
        {
            if (lastTurnedCell != null)
                sounds.Play(sounds.connect);
        }

        void SaveRecord()
        {
            newRecord = highScores.Add(session);
            if (newRecord != NewRecord.None)
                SaveStore.WriteHighScores(highScores);
        }

        // Shows the cell that completed the network. It may have been the scramble itself.
        void OnSolved()
        {
            if (lastTurnedCell != null)
                boardView.Shine(lastTurnedCell);

            sounds.Play(sounds.win);
            SaveGame();
            SaveRecord();
            SaveDailyResult();
            isVictoryPending = !session.SolverUsed;
            victoryTimer = VictoryDelay;
        }
    }
}
