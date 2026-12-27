// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from NetScramble.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using ScrambledNet.Core;
using Unity.Localization;
using Unity.SmartStrings.PersistentVariables;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    public enum ScreenId { None, Welcome, Menu, Paused, Rules, Victory, Records, Help, About, Themes, Colors, Keys, Languages, Daily, History, Join, Countries, Ranking, Report, Reminder, NewGame, Results, Options }

    /// <summary>
    /// The screens that open over the board, one at a time. They only show and ask:
    /// the GameController decides what happens to the game.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class GameScreens : MonoBehaviour
    {
        const string Table = "Game";
        const int HoldDelay = 400;       // Milliseconds until a held button starts to repeat.
        const int HoldInterval = 80;
        const string HiddenClass = "hidden";
        const string CurrentClass = "current";
        const string SourceCodeUrl = "https://github.com/bsdrago/scrambled-net";
        const string PublisherUrl = "https://www.xuti.net";
        const string PrivacyUrl = "https://xuti.net/privacy-policy/#games";    // Empty hides the button.
        const string PortuguesePrivacyUrl = "https://xuti.net/politica-de-privacidade/#games";
        const string GamesUrl = "https://xuti.itch.io/";
        const string PhoneGamesUrl = "https://play.google.com/store/apps/developer?id=XuTi+Game+Development";

        static readonly string[] StreakLabels = { "victory-streak", "daily-streak", "history-streak" };

        public event Action<SkillLevel> NewGameRequested;
        public event Action<SkillLevel> DailyRequested;
        public event Action DailyOpened;
        public event Action MyGameRequested;
        public event Action SolveRequested;
        public event Action StopRequested;
        public event Action<bool> AnimationChanged;
        public event Action<SoundMode> SoundChanged;
        public event Action<Theme> ThemeChanged;

        [Tooltip("The first one is used until the player chooses.")]
        [SerializeField] Theme[] themes;
        [SerializeField] InputActionAsset actions;
        [SerializeField] TextAsset countryNames;
        [SerializeField] TextAsset blockedWords;

        readonly LocalizedString victoryText = new LocalizedString();
        readonly LocalizedString sparesText = new LocalizedString();
        readonly LocalizedString recordText = new LocalizedString();
        readonly LocalizedString dailyResultText = new LocalizedString();
        readonly LocalizedString streakText = new LocalizedString();
        readonly LocalizedString eraseText = new LocalizedString();
        readonly LocalizedString columnsText = new LocalizedString();
        readonly LocalizedString rowsText = new LocalizedString();
        readonly StringVariable time = new StringVariable();
        readonly IntVariable clicks = new IntVariable();
        readonly IntVariable spares = new IntVariable();
        readonly StringVariable dailyTime = new StringVariable();
        readonly IntVariable dailyClicks = new IntVariable();
        readonly IntVariable streak = new IntVariable();
        readonly StringVariable bestTime = new StringVariable();
        readonly IntVariable bestClicks = new IntVariable();
        readonly StringVariable boardSize = new StringVariable();
        readonly IntVariable columns = new IntVariable();
        readonly IntVariable rows = new IntVariable();
        readonly IntVariable maxColumns = new IntVariable();
        readonly IntVariable maxRows = new IntVariable();

        PanelRenderer panel;
        VisualElement root;
        int uiVersion;
        int focusFrame = -1;     // When the main button takes the focus. Negative for never.
        bool isSolving;
        bool isSolved;
        bool isDaily;
        SkillLevel rulesLevel;
        bool hasRecord;
        bool hasDailyResult;
        bool isOutside;             // Its board did not come from the server.
        readonly LocalizedString dailyNotice = new();
        bool isNewRecord;
        ColorEditor colorEditor;
        KeyBindings keyBindings;
        KeyEditor keyEditor;
        RankingScreens rankingScreens;
        ReminderScreen reminderScreen;
        ScreenId afterThemes = ScreenId.Options;
        ScreenId afterLanguages = ScreenId.Options;
        ScreenId afterResult = ScreenId.Daily;     // Where the ranking and the history came from.
        SkillLevel chosenLevel;                    // For the next game, until it starts.
        SkillLevel currentLevel;
        bool isFirstTime;
        bool isErasing;
        Rect safeArea;
        Vector2Int sizeLimit = new Vector2Int(BoardSize.Maximum, BoardSize.Maximum);

        public ScreenId Current { get; private set; }
        public Settings Settings { get; private set; }
        public HighScores HighScores { get; set; }
        public DailyHistory DailyHistory { get; set; }
        public DailyRanking Ranking { get; set; }
        public ReminderScreen Reminder => reminderScreen;

        // The size for the next game, in columns and rows. Null means the size of the level.
        public Vector2Int? CustomSize => Settings.isSizeCustom ? LimitedSize : (Vector2Int?)null;

        Vector2Int LimitedSize => Vector2Int.Min(Settings.chosenSize, sizeLimit);

        public bool IsOpen => Current != ScreenId.None;

        // The next key is a choice of the player, and not an order to the game.
        public bool IsReadingKey => keyEditor.IsReading || rankingScreens.IsTyping;

        // A theme that no longer exists is the same as none.
        public Theme CurrentTheme => Settings.themeId == Theme.CustomId && colorEditor.HasCustom
            ? colorEditor.Theme
            : Array.Find(themes, theme => theme.Id == Settings.themeId) ?? themes[0];

        // After a victory the board stays in sight, with the data running.
        public bool CoversBoard => IsOpen && Current != ScreenId.Victory;

        void Awake()
        {
            Settings = SaveStore.ReadSettings();
            colorEditor = new ColorEditor(themes, Settings);
            colorEditor.Changed += OnColorsChanged;
            keyBindings = new KeyBindings(actions);
            keyBindings.Load(Settings.keys);
            keyEditor = new KeyEditor(keyBindings);
            keyEditor.Changed += OnKeysChanged;

            reminderScreen = new ReminderScreen(this);
            rankingScreens = new RankingScreens(this, countryNames.text, blockedWords.text);

            // The other texts are bound in the UXML. These ones need the numbers of the game.
            victoryText.LocalVariables.Add(time, "time");
            victoryText.LocalVariables.Add(clicks, "clicks");
            victoryText.SetReference(Table, "win.text");
            sparesText.LocalVariables.Add(spares, "spares");
            sparesText.SetReference(Table, "win.spares");
            recordText.LocalVariables.Add(bestTime, "time");
            recordText.LocalVariables.Add(bestClicks, "clicks");
            recordText.LocalVariables.Add(boardSize, "size");
            recordText.SetReference(Table, "win.best");
            dailyResultText.LocalVariables.Add(dailyTime, "time");
            dailyResultText.LocalVariables.Add(dailyClicks, "clicks");
            dailyResultText.SetReference(Table, "daily.result");
            streakText.LocalVariables.Add(streak, "days");
            streakText.SetReference(Table, "daily.streak");
            eraseText.SetReference(Table, "records.erase");
            columnsText.LocalVariables.Add(columns, "columns");
            columnsText.LocalVariables.Add(maxColumns, "max");
            columnsText.SetReference(Table, "menu.columns");
            rowsText.LocalVariables.Add(rows, "rows");
            rowsText.LocalVariables.Add(maxRows, "max");
            rowsText.SetReference(Table, "menu.rows");

            panel = GetComponent<PanelRenderer>();
            panel.RegisterUIReloadCallback(OnUIReload);
        }

        void Start()
        {
            ScreenRotation.SetLocked(Settings.isRotationLocked);
        }

        void OnDestroy()
        {
            panel.UnregisterUIReloadCallback(OnUIReload);
            colorEditor.Dispose();
            keyEditor.Dispose();
        }

        void OnUIReload(PanelRenderer panelRenderer, VisualElement newRoot, int version)
        {
            if (uiVersion == version)
                return;
            uiVersion = version;
            root = newRoot;
            safeArea = Rect.zero;

            SetUpTapToClose("welcome");
            SetUpTapToClose("paused");
            SetUpMenu();
            SetUpNewGame();
            SetUpResults();
            SetUpOptions();
            SetUpThemes();
            keyEditor.SetUp(root);
            rankingScreens.Ranking = Ranking;
            rankingScreens.SetUp(root);
            reminderScreen.SetUp(root);

            OnClick("rules-ok", Close);
            OnClick("victory-new", () => NewGameRequested?.Invoke(Settings.level));
            OnClick("victory-daily", ShowDaily);
            OnClick("victory-mine", () => MyGameRequested?.Invoke());
            OnClick("victory-continue", Close);
            OnClick("daily-back", () => Show(ScreenId.Menu));
            OnClick("daily-history", ShowHistory);
            OnClick("history-back", CloseResult);
            OnClick("victory-ranking", OpenRanking);
            dailyNotice.SetReference(Table, "ranking.out");
            root.Q<Label>("daily-notice").SetBinding("text", dailyNotice);
            OnClick("daily-ranking", OpenRanking);
            OnClick("about-games", () => Application.OpenURL(
                Application.platform == RuntimePlatform.Android ? PhoneGamesUrl : GamesUrl));
            OnClick("about-source", () => Application.OpenURL(SourceCodeUrl));
            OnClick("about-publisher", () => Application.OpenURL(PublisherUrl));
            OnClick("records-back", () => Show(ScreenId.Results));
            OnClick("records-erase", EraseRecords);
            root.Q<Button>("records-erase").SetBinding("text", eraseText);
            OnClick("help-back", () => Show(ScreenId.Menu));
            OnClick("about-privacy", () => Application.OpenURL(
                LocalizationSettings.SelectedLocale.Identifier.Code.StartsWith("pt") ? PortuguesePrivacyUrl : PrivacyUrl));
            SetVisible("about-privacy", PrivacyUrl.Length > 0);
            OnClick("about-back", () => Show(ScreenId.Menu));
            OnClick("keys-back", CloseKeys);
            SetUpLanguages();

            root.Q<Label>("victory-text").SetBinding("text", victoryText);
            root.Q<Label>("victory-spares").SetBinding("text", sparesText);
            root.Q<Label>("victory-record").SetBinding("text", recordText);
            root.Q<Label>("victory-daily-result").SetBinding("text", dailyResultText);
            foreach (string label in StreakLabels)
                root.Q<Label>(label).SetBinding("text", streakText);
            root.Q<Label>("size-columns").SetBinding("text", columnsText);
            root.Q<Label>("size-rows").SetBinding("text", rowsText);

            Refresh();
        }

        void SetUpTapToClose(string screenName)
        {
            root.Q(screenName).RegisterCallback<ClickEvent>(_ => Close());
            OnClick(screenName + "-close", Close);     // For the keyboard.
        }

        void SetUpMenu()
        {
            OnClick("menu-continue", Close);
            OnClick("menu-new", ShowNewGame);
            OnClick("menu-daily", ShowDaily);
            OnClick("menu-mine", () => MyGameRequested?.Invoke());
            OnClick("menu-solve", () => SolveRequested?.Invoke());
            OnClick("menu-stop", () => StopRequested?.Invoke());
            OnClick("menu-results", () => Show(ScreenId.Results));
            OnClick("menu-options", () => Show(ScreenId.Options));
            OnClick("menu-help", ShowHelp);
            OnClick("menu-about", () => Show(ScreenId.About));
            OnClick("menu-quit", Application.Quit);
        }

        // Touching a level only chooses it: the game in progress is lost when another one starts.
        void SetUpNewGame()
        {
            foreach (SkillLevel choice in Enum.GetValues(typeof(SkillLevel)))
            {
                BoardSize size = BoardSize.For(choice);
                var label = new Label($"{size.Minor} × {size.Major}") { pickingMode = PickingMode.Ignore };
                label.AddToClassList("level-size");
                root.Q(GetLevelButton(choice)).Add(label);
                OnClick(GetLevelButton(choice), () =>
                {
                    chosenLevel = choice;
                    Refresh();
                });
            }
            OnToggle("menu-size", Settings.isSizeCustom, value =>
            {
                Settings.isSizeCustom = value;
                if (Settings.chosenSize == Vector2Int.zero)
                    Settings.chosenSize = GetLevelSize();
                SaveStore.WriteSettings(Settings);
                Refresh();
            });
            OnHold("columns-less", () => ChangeSize(-1, 0));
            OnHold("columns-more", () => ChangeSize(1, 0));
            OnHold("rows-less", () => ChangeSize(0, -1));
            OnHold("rows-more", () => ChangeSize(0, 1));
            OnClick("newgame-back", () => Show(ScreenId.Menu));
            OnClick("newgame-start", () => NewGameRequested?.Invoke(chosenLevel));
        }

        void ShowNewGame()
        {
            chosenLevel = Settings.level;
            Show(ScreenId.NewGame);
        }

        void SetUpResults()
        {
            OnClick("results-records", ShowRecords);
            OnClick("results-history", ShowHistory);
            OnClick("results-ranking", OpenRanking);
            OnClick("results-back", () => Show(ScreenId.Menu));
        }

        void OpenRanking()
        {
            KeepOrigin();
            rankingScreens.Open(Settings.DailyLevel);
        }

        // The ranking and the history are reached from the challenge and from the results.
        void KeepOrigin()
        {
            afterResult = Current == ScreenId.Results ? ScreenId.Results : ScreenId.Daily;
        }

        public void CloseResult()
        {
            if (afterResult == ScreenId.Results)
                Show(ScreenId.Results);
            else
                ShowDaily();
        }

        void SetUpOptions()
        {
            foreach (SoundMode mode in Enum.GetValues(typeof(SoundMode)))
                OnClick(GetSoundButton(mode), () => ChangeSound(mode));

            OnToggle("menu-animation", Settings.isAnimated, value =>
            {
                Settings.isAnimated = value;
                SaveStore.WriteSettings(Settings);
                AnimationChanged?.Invoke(value);
            });
            OnToggle("menu-rotation", Settings.isRotationLocked, value =>
            {
                Settings.isRotationLocked = value;
                SaveStore.WriteSettings(Settings);
                ScreenRotation.SetLocked(value);
            });

            OnClick("menu-window", DisplayMode.UseWindow);
            OnClick("menu-fullscreen", DisplayMode.UseFullScreen);
            OnClick("menu-theme", ShowThemes);
            OnClick("menu-keys", ShowKeys);
            OnClick("options-back", () => Show(ScreenId.Menu));
        }

        void Update()
        {
            if (root?.panel != null)
                RefreshLayout();

            if (focusFrame >= 0 && Time.frameCount >= focusFrame)
                FocusMainButton();

            // Alt + Enter also changes the mode, so the options cannot just remember it.
            if (Current == ScreenId.Options && root != null)
                RefreshDisplayButtons();
        }

        // The usable area changes when the phone turns or the window gets another shape.
        void RefreshLayout()
        {
            Rect area = UnityEngine.Device.Screen.safeArea;
            if (safeArea == area || !(root.panel.visualTree.layout.width > 0f))
                return;
            safeArea = area;
            ScreenLayout.Apply(panel, root, ScreenLayout.IsPhone, area);
        }

        public void Close()
        {
            Show(ScreenId.None);
        }

        public void ShowRules(SkillLevel newLevel)
        {
            rulesLevel = newLevel;
            Show(ScreenId.Rules);
        }

        public void ShowVictory(GameSession session, NewRecord newRecord)
        {
            time.Value = FormatTime(session.ElapsedTime);
            clicks.Value = session.Clicks;
            spares.Value = NetworkTracer.CountUnusedCells(session.Board);
            victoryText.RefreshString();
            sparesText.RefreshString();
            ShowRecord(session, newRecord);
            ShowDailyResult(session);
            Show(ScreenId.Victory);
        }

        // Congratulates a new record, or tells the one to beat.
        void ShowRecord(GameSession session, NewRecord newRecord)
        {
            HighScore score = HighScores.Find(session.Level, session.Board.Width, session.Board.Height);
            hasRecord = score != null;
            isNewRecord = newRecord != NewRecord.None;
            if (!hasRecord)
                return;

            bestTime.Value = FormatTime(score.time);
            bestClicks.Value = score.clicks;
            boardSize.Value = FormatSize(score);
            recordText.SetReference(Table, GetRecordKey(newRecord));
            recordText.RefreshString();
        }

        static string GetRecordKey(NewRecord newRecord) => newRecord switch
        {
            NewRecord.Both => "win.record.both",
            NewRecord.Clicks => "win.record.clicks",
            NewRecord.Time => "win.record.time",
            _ => "win.best"
        };

        // Each language is written in itself, so that anyone finds their own.
        void SetUpLanguages()
        {
            var list = root.Q("languages-list");
            foreach (Locale locale in LocalizationSettings.Instance.AvailableLocales)
            {
                var button = new Button(() => ChooseLanguage(locale)) { text = locale.LocaleName, userData = locale };
                button.AddToClassList("button");
                button.AddToClassList("language-choice");
                list.Add(button);
            }

            OnClick("menu-language", ShowLanguages);
            OnClick("themes-language", ShowLanguages);
            OnClick("languages-back", CloseLanguages);
        }

        void ShowLanguages()
        {
            afterLanguages = Current;
            Show(ScreenId.Languages);

            // The list has no size until the screen is laid out, so wait before scrolling.
            var list = root.Q<ScrollView>("languages-list");
            list.schedule.Execute(() => ScrollToCurrentLanguage(list)).StartingIn(50);
        }

        static void ScrollToCurrentLanguage(ScrollView list)
        {
            VisualElement current = list.Query(null, "language-choice")
                .Where(button => button.userData as Locale == LocalizationSettings.SelectedLocale)
                .First();
            if (current != null)
                list.ScrollTo(current);
        }

        void ChooseLanguage(Locale locale)
        {
            LocalizationSettings.SelectedLocale = locale;
            CloseLanguages();
        }

        public void CloseJoin() => rankingScreens.CloseJoin();

        public void CloseReport() => rankingScreens.CloseReport();

        public void CloseCountries() => rankingScreens.CloseCountries();

        public void CloseLanguages()
        {
            Show(afterLanguages);
        }

        void RefreshLanguage()
        {
            Locale current = LocalizationSettings.SelectedLocale;
            root.Q<Button>("menu-language").text = current.LocaleName;
            root.Q<Button>("themes-language").text = current.LocaleName;
            root.Query<Button>(null, "language-choice").ForEach(
                button => button.EnableInClassList(CurrentClass, button.userData == current));
        }

        // One button for each theme, with a sample of the board.
        void SetUpThemes()
        {
            var list = root.Q("theme-list");
            foreach (Theme theme in themes)
                AddThemeButton(list, theme);
            if (colorEditor.HasCustom)
                AddThemeButton(list, colorEditor.Theme);

            OnClick("themes-ok", CloseThemes);
            OnClick("themes-colors", ShowColors);
            OnClick("colors-ok", CloseColors);
            colorEditor.SetUp(root);
            RefreshTheme();
        }

        // The custom theme is made again when it changes, so the button only knows the name.
        void AddThemeButton(VisualElement list, Theme theme)
        {
            string id = theme.Id;
            Button button = ThemePreview.CreateButton(theme, Table);
            button.clicked += () => ChangeTheme(id);
            list.Add(button);
        }

        // The first time the game opens, the player confirms the language of the device
        // and chooses the theme before anything else.
        public void ShowFirst(ScreenId screen)
        {
            if (Settings.themeId != "")
            {
                Show(screen);
                return;
            }
            afterThemes = screen;
            isFirstTime = true;
            Show(ScreenId.Themes);
        }

        void ShowThemes()
        {
            afterThemes = ScreenId.Options;
            Show(ScreenId.Themes);
        }

        public void CloseThemes()
        {
            Settings.themeId = CurrentTheme.Id;
            SaveStore.WriteSettings(Settings);
            isFirstTime = false;
            Show(afterThemes);
        }

        void ChangeTheme(string id)
        {
            Settings.themeId = id;
            SaveStore.WriteSettings(Settings);
            RefreshTheme();
            ThemeChanged?.Invoke(CurrentTheme);
        }

        void ShowColors()
        {
            colorEditor.Open(CurrentTheme);
            Show(ScreenId.Colors);
        }

        public void CloseColors()
        {
            SaveStore.WriteSettings(Settings);
            Show(ScreenId.Themes);
        }

        // The system may close the game while the player is still changing the colors.
        void OnApplicationPause(bool isPaused)
        {
            if (isPaused && Current == ScreenId.Colors)
                SaveStore.WriteSettings(Settings);
        }

        void OnApplicationQuit()
        {
            OnApplicationPause(true);
        }

        // A drag calls it many times, so the settings are written when the screen closes.
        void OnColorsChanged()
        {
            Settings.themeId = Theme.CustomId;
            var button = root.Q<Button>(ThemePreview.GetButtonName(colorEditor.Theme));
            if (button == null)
                AddThemeButton(root.Q("theme-list"), colorEditor.Theme);
            else
                ThemePreview.FillStrip(button.Q(null, "theme-strip"), colorEditor.Theme);
            RefreshTheme();
            ThemeChanged?.Invoke(CurrentTheme);
        }

        // The drawings of the instructions also follow the theme.
        void RefreshTheme()
        {
            root.Query<Button>(null, ThemePreview.ButtonClass).ForEach(
                button => button.EnableInClassList(CurrentClass, button.name == ThemePreview.GetButtonName(CurrentTheme)));
            root.Q("help").Query(null, ThemePreview.TileClass).ForEach(tile => ThemePreview.Fill(tile, CurrentTheme));
        }

        void ShowKeys()
        {
            keyEditor.Open();
            Show(ScreenId.Keys);
        }

        public void CloseKeys()
        {
            keyEditor.Stop();
            Show(ScreenId.Options);
        }

        void OnKeysChanged()
        {
            Settings.keys = keyBindings.Save();
            SaveStore.WriteSettings(Settings);
        }

        // Each device reads only about the controls that it has.
        void ShowHelp()
        {
            bool isTouch = UnityEngine.Device.Application.isMobilePlatform;
            root.Query(null, "help-touch").ForEach(row => row.EnableInClassList(HiddenClass, !isTouch));
            root.Query(null, "help-desktop").ForEach(row => row.EnableInClassList(HiddenClass, isTouch));
            root.Q<ScrollView>("help-list").scrollOffset = Vector2.zero;
            Show(ScreenId.Help);
        }

        void ShowRecords()
        {
            AskToErase(false);
            var list = root.Q("records-list");
            list.Clear();
            foreach (HighScore score in HighScores.GetSorted())
                list.Add(CreateRecordRow(score));
            root.Q("records-empty").EnableInClassList(HiddenClass, list.childCount > 0);
            root.Q("records-table").EnableInClassList(HiddenClass, list.childCount == 0);
            SetVisible("records-erase", list.childCount > 0);
            Show(ScreenId.Records);
        }

        // There is no way back, so the first press only asks.
        void EraseRecords()
        {
            if (!isErasing)
            {
                AskToErase(true);
                return;
            }
            HighScores.Clear();
            SaveStore.WriteHighScores(HighScores);
            ShowRecords();
        }

        void AskToErase(bool isAsking)
        {
            isErasing = isAsking;
            eraseText.SetReference(Table, isAsking ? "records.erase.confirm" : "records.erase");
        }

        static VisualElement CreateRecordRow(HighScore score)
        {
            var row = new VisualElement();
            row.AddToClassList("record-row");
            row.EnableInClassList("record-classic", score.IsLevelSize);

            Label level = AddRecordCell(row, "");
            var levelText = new LocalizedString();
            levelText.SetReference(Table, GetLevelKey(score.Level));
            level.SetBinding("text", levelText);
            AddRecordCell(row, FormatSize(score));
            AddRecordCell(row, score.clicks.ToString());
            AddRecordCell(row, FormatTime(score.time));
            return row;
        }

        static Label AddRecordCell(VisualElement row, string text)
        {
            var label = new Label(text);
            label.AddToClassList("record-cell");
            row.Add(label);
            return label;
        }

        static string FormatSize(HighScore score) => $"{score.shortSide} × {score.longSide}";

        public static string FormatTime(float elapsedTime)
        {
            int seconds = (int)elapsedTime;
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        void ChangeSound(SoundMode mode)
        {
            Settings.soundMode = mode;
            SaveStore.WriteSettings(Settings);
            Refresh();
            SoundChanged?.Invoke(mode);
        }

        // The menu offers to solve the board, or to stop.
        public void SetSolver(bool isNowSolving, bool isNowSolved)
        {
            if (isSolving == isNowSolving && isSolved == isNowSolved)
                return;
            isSolving = isNowSolving;
            isSolved = isNowSolved;
            if (root != null)
                RefreshSolverButtons();
        }

        void RefreshSolverButtons()
        {
            SetVisible("menu-solve", !isSolving && !isSolved && !isDaily);
            SetVisible("menu-stop", isSolving);
        }

        public void SetSizeLimit(Vector2Int limit)
        {
            if (sizeLimit == limit)
                return;
            sizeLimit = limit;
            RefreshSize();
        }

        // The size of the level, lying down or standing up like the window.
        Vector2Int GetLevelSize()
        {
            BoardSize size = BoardSize.For(chosenLevel);
            return Screen.height >= Screen.width
                ? new Vector2Int(size.Minor, size.Major)
                : new Vector2Int(size.Major, size.Minor);
        }

        void ChangeSize(int columnStep, int rowStep)
        {
            Vector2Int size = LimitedSize + new Vector2Int(columnStep, rowStep);
            size.Clamp(new Vector2Int(BoardSize.Minimum, BoardSize.Minimum), sizeLimit);
            Settings.chosenSize = size;
            SaveStore.WriteSettings(Settings);
            RefreshSize();
        }

        void RefreshSize()
        {
            columns.Value = LimitedSize.x;
            rows.Value = LimitedSize.y;
            maxColumns.Value = sizeLimit.x;
            maxRows.Value = sizeLimit.y;
            columnsText.RefreshString();
            rowsText.RefreshString();
        }

        // One row for each level: the button, the size, and the result that counts.
        // The result that counts, which is not the one of this game when it was played before.
        void ShowDailyResult(GameSession session)
        {
            int today = DailyChallenge.GetDay(DateTime.UtcNow);
            SavedGame result = session.IsDaily && session.Day == today
                ? SaveStore.ReadDailyResult(today, session.Level) : null;
            hasDailyResult = result != null;
            isOutside = hasDailyResult && Ranking.IsAvailable && Ranking.Profile.choice != RankingChoice.StayOut
                && !Ranking.CanEnter(result);
            if (!hasDailyResult)
                return;
            dailyClicks.Value = result.clicks;
            dailyTime.Value = FormatTime(result.elapsedTime);
            dailyResultText.RefreshString();
            CountStreak();
        }

        void CountStreak()
        {
            streak.Value = DailyHistory.GetStreak(DailyChallenge.GetDay(DateTime.UtcNow));
            streakText.RefreshString();
        }

        void ShowHistory()
        {
            KeepOrigin();
            CountStreak();
            var list = root.Q("history-list");
            list.Clear();
            int day = 0;
            foreach (DailyEntry entry in DailyHistory.GetSorted())
            {
                var row = new VisualElement();
                row.AddToClassList("record-row");
                row.EnableInClassList("history-day", entry.day != day);
                AddRecordCell(row, entry.day != day ? FormatDay(entry.day) : "").AddToClassList("history-date");
                var levelText = new LocalizedString();
                levelText.SetReference(Table, GetLevelKey(entry.Level));
                AddRecordCell(row, "").SetBinding("text", levelText);
                AddRecordCell(row, entry.clicks.ToString());
                AddRecordCell(row, FormatTime(entry.time));
                list.Add(row);
                day = entry.day;
            }
            Show(ScreenId.History);
        }

        static string FormatDay(int day) => $"{day / 10000}-{day / 100 % 100:00}-{day % 100:00}";

        public void ShowDaily()
        {
            CountStreak();
            int day = DailyChallenge.GetDay(DateTime.UtcNow);
            root.Q<Label>("daily-day").text = FormatDay(day);
            FillDailyList(day);
            SetVisible("daily-notice", false);
            Show(ScreenId.Daily);
            DailyOpened?.Invoke();
        }

        // After the answer about the seed of today.
        public void RefreshDaily(bool isSeedKnown)
        {
            if (Current != ScreenId.Daily || !Ranking.IsAvailable || Ranking.Profile.choice == RankingChoice.StayOut)
                return;

            int day = DailyChallenge.GetDay(DateTime.UtcNow);
            bool hasOutside = false;
            foreach (SkillLevel level in Enum.GetValues(typeof(SkillLevel)))
            {
                SavedGame begun = SaveStore.ReadDaily(day, level);
                hasOutside |= Ranking.IsOutside(SaveStore.ReadDailyResult(day, level))
                    || begun is { HasBegun: true } && Ranking.IsOutside(begun);
            }
            if (hasOutside)
                FillDailyList(day);
            SetVisible("daily-notice", hasOutside || !isSeedKnown);
            dailyNotice.SetReference(Table, isSeedKnown ? "ranking.out" : "ranking.unofficial");
        }

        void FillDailyList(int day)
        {
            var list = root.Q("daily-list");
            list.Clear();
            bool hasNext = false;
            foreach (SkillLevel level in Enum.GetValues(typeof(SkillLevel)))
            {
                SavedGame result = SaveStore.ReadDailyResult(day, level);
                bool hasBegun = SaveStore.ReadDaily(day, level) != null;
                bool isNext = (result == null || Ranking.IsOutside(result)) && !hasNext;
                hasNext |= isNext;
                list.Add(CreateDailyRow(level, result, hasBegun, isNext));
            }
            root.Q("daily-back").EnableInClassList("main", !hasNext);
        }

        VisualElement CreateDailyRow(SkillLevel level, SavedGame result, bool hasBegun, bool isNext)
        {
            var row = new VisualElement();
            row.AddToClassList("record-row");
            row.AddToClassList("daily-row");
            row.EnableInClassList("record-classic", result != null);

            var button = new Button(() => DailyRequested?.Invoke(level)) { name = "daily-" + (int)level };
            button.AddToClassList("button");
            button.AddToClassList("daily-level");
            button.EnableInClassList("main", isNext);
            button.EnableInClassList(CurrentClass, hasBegun);
            var levelText = new LocalizedString();
            levelText.SetReference(Table, GetLevelKey(level));
            button.SetBinding("text", levelText);
            row.Add(button);

            BoardSize size = BoardSize.For(level);
            AddRecordCell(row, $"{size.Minor} × {size.Major}");
            AddRecordCell(row, result == null ? "-" : result.clicks.ToString());
            AddRecordCell(row, result == null ? "-" : FormatTime(result.elapsedTime));
            return row;
        }

        // The challenge does not change the level that the player chose.
        public void SetGame(SkillLevel newLevel, bool isNowDaily)
        {
            isDaily = isNowDaily;
            currentLevel = newLevel;
            Settings.openDaily = isNowDaily ? (int)newLevel : Settings.NoDaily;
            if (!isNowDaily)
                Settings.level = newLevel;
            SaveStore.WriteSettings(Settings);
            Refresh();
        }

        public void Show(ScreenId screen)
        {
            Current = screen;
            Refresh();
        }

        // Makes the elements agree with the fields. It may be called at any moment.
        void Refresh()
        {
            if (root == null)
                return;     // The screens are not ready yet.

            foreach (ScreenId screen in Enum.GetValues(typeof(ScreenId)))
            {
                if (screen != ScreenId.None)
                    SetVisible(screen.ToString().ToLowerInvariant(), screen == Current);
            }

            foreach (SkillLevel choice in Enum.GetValues(typeof(SkillLevel)))
                root.Q(GetLevelButton(choice)).EnableInClassList(CurrentClass, choice == chosenLevel);

            // The other game waits while the player is in the challenge, and a new one replaces it.
            SavedGame waiting = SaveStore.ReadGame();
            SetVisible("newgame-replace", waiting is { HasBegun: true });
            SetVisible("newgame-keep", isDaily && !isSolved);
            SetVisible("menu-challenge", isDaily);
            var currentText = new LocalizedString();
            currentText.SetReference(Table, GetLevelKey(currentLevel));
            root.Q<Label>("menu-daily-level").SetBinding("text", currentText);
            SetVisible("menu-mine", isDaily && waiting != null);
            SetVisible("victory-new", !isDaily || waiting == null);
            root.Q("victory-new").EnableInClassList("main", !isDaily);
            SetVisible("victory-daily", isDaily);
            SetVisible("victory-mine", isDaily && waiting != null);
            bool isInviting = rankingScreens.IsInviting && !isOutside;
            SetVisible("victory-outside", hasDailyResult && isOutside);
            SetVisible("victory-invitation", hasDailyResult && isInviting);
            SetVisible("victory-ranking", hasDailyResult && rankingScreens.IsAvailable
                && (isInviting || Ranking.Profile.HasJoined));
            root.Q("victory-daily").EnableInClassList("main", !isInviting);
            SetVisible("daily-ranking", rankingScreens.IsAvailable);

            // One question at a time.
            bool isOffering = hasDailyResult && !isInviting && reminderScreen.IsInviting;
            SetVisible("victory-reminder-ask", isOffering);
            SetVisible("victory-reminder", isOffering);
            SetVisible("daily-reminder", reminderScreen.IsSupported);
            foreach (SoundMode mode in Enum.GetValues(typeof(SoundMode)))
                root.Q(GetSoundButton(mode)).EnableInClassList(CurrentClass, mode == Settings.soundMode);

            SetVisible("rules-master", rulesLevel == SkillLevel.Master);
            SetVisible("rules-insane", rulesLevel == SkillLevel.Insane);
            SetVisible("victory-spares", spares.Value > 0);
            SetVisible("victory-record", hasRecord);
            root.Q("victory-record").EnableInClassList("new-record", isNewRecord);
            SetVisible("victory-daily-result", isDaily && hasDailyResult);
            foreach (string label in StreakLabels)
                SetVisible(label, streak.Value > 0);
            SetVisible("victory-streak", isDaily && hasDailyResult && streak.Value > 1);
            bool hasHistory = DailyHistory != null && DailyHistory.entries.Count > 0;
            SetVisible("daily-history", hasHistory);
            SetVisible("results-history", hasHistory);
            SetVisible("results-ranking", rankingScreens.IsAvailable);
            SetVisible("results-daily", hasHistory || rankingScreens.IsAvailable);
            SetVisible("menu-quit", DisplayMode.IsSupported);
            SetVisible("menu-rotation", ScreenRotation.IsSupported);
            SetVisible("menu-keys", !UnityEngine.Device.Application.isMobilePlatform);
            SetVisible("first-language", isFirstTime);
            SetVisible("size-choice", Settings.isSizeCustom);
            RefreshLanguage();
            RefreshSize();
            RefreshSolverButtons();
            RefreshDisplayButtons();
            FocusMainButtonSoon();
        }

        void RefreshDisplayButtons()
        {
            SetVisible("menu-window", DisplayMode.IsSupported && Screen.fullScreen);
            SetVisible("menu-fullscreen", DisplayMode.IsSupported && !Screen.fullScreen);
        }

        // Enter activates the main button, so the keyboard is enough to play. It waits for the next
        // frame, or the key that opened the screen would also press the button.
        void FocusMainButtonSoon()
        {
            (root.panel?.focusController.focusedElement as VisualElement)?.Blur();
            focusFrame = IsOpen ? Time.frameCount + 1 : -1;
        }

        void FocusMainButton()
        {
            focusFrame = -1;
            root.Q(Current.ToString().ToLowerInvariant()).Query<Button>(null, "main")
                .Where(button => !button.ClassListContains(HiddenClass)).First().Focus();
        }

        void SetVisible(string elementName, bool isVisible)
        {
            root.Q(elementName).EnableInClassList(HiddenClass, !isVisible);
        }

        void OnClick(string buttonName, Action action)
        {
            root.Q<Button>(buttonName).clicked += action;
        }

        // Acts once, and keeps repeating while the button is held.
        void OnHold(string buttonName, Action action)
        {
            root.Q<Button>(buttonName).clickable = new Clickable(action, HoldDelay, HoldInterval);
        }

        void OnToggle(string toggleName, bool value, Action<bool> action)
        {
            var toggle = root.Q<Toggle>(toggleName);
            toggle.SetValueWithoutNotify(value);
            toggle.RegisterValueChangedCallback(change => action(change.newValue));
        }

        static string GetSoundButton(SoundMode mode)
        {
            return "sound-" + mode.ToString().ToLowerInvariant();
        }

        static string GetLevelKey(SkillLevel choice)
        {
            return "level." + choice.ToString().ToLowerInvariant();
        }

        static string GetLevelButton(SkillLevel choice)
        {
            return "level-" + choice.ToString().ToLowerInvariant();
        }
    }
}
