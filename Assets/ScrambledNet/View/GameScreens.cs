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
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    public enum ScreenId { None, Welcome, Menu, Paused, Rules, Victory, About }

    /// <summary>
    /// The screens that open over the board, one at a time. They only show and ask:
    /// the GameController decides what happens to the game.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class GameScreens : MonoBehaviour
    {
        const string Table = "Game";
        const string HiddenClass = "hidden";
        const string CurrentLevelClass = "level-current";
        const string SourceCodeUrl = "https://github.com/bsdrago/scrambled-net";
        const string PublisherUrl = "https://www.xuti.net";

        public event Action<SkillLevel> NewGameRequested;
        public event Action<bool> AnimationChanged;

        readonly LocalizedString victoryText = new LocalizedString();
        readonly LocalizedString sparesText = new LocalizedString();
        readonly StringVariable time = new StringVariable();
        readonly IntVariable clicks = new IntVariable();
        readonly IntVariable spares = new IntVariable();

        PanelRenderer panel;
        VisualElement root;
        int uiVersion;
        SkillLevel level;
        bool isAnimated = true;
        bool isRotationLocked = true;

        public ScreenId Current { get; private set; }

        public bool IsOpen => Current != ScreenId.None;

        // After a victory the board stays in sight, with the data running.
        public bool CoversBoard => IsOpen && Current != ScreenId.Victory;

        void Awake()
        {
            // The other texts are bound in the UXML. These ones need the numbers of the game.
            victoryText.LocalVariables.Add(time, "time");
            victoryText.LocalVariables.Add(clicks, "clicks");
            victoryText.SetReference(Table, "win.text");
            sparesText.LocalVariables.Add(spares, "spares");
            sparesText.SetReference(Table, "win.spares");

            panel = GetComponent<PanelRenderer>();
            panel.RegisterUIReloadCallback(OnUIReload);
        }

        void Start()
        {
            ScreenRotation.SetLocked(isRotationLocked);
        }

        void OnDestroy()
        {
            panel.UnregisterUIReloadCallback(OnUIReload);
        }

        void OnUIReload(PanelRenderer panelRenderer, VisualElement newRoot, int version)
        {
            if (uiVersion == version)
                return;
            uiVersion = version;
            root = newRoot;

            SetUpTapToClose("welcome");
            SetUpTapToClose("paused");
            SetUpMenu();

            OnClick("rules-ok", Close);
            OnClick("victory-new", () => NewGameRequested?.Invoke(level));
            OnClick("victory-continue", Close);
            OnClick("about-source", () => Application.OpenURL(SourceCodeUrl));
            OnClick("about-publisher", () => Application.OpenURL(PublisherUrl));
            OnClick("about-back", () => Show(ScreenId.Menu));

            root.Q<Label>("victory-text").SetBinding("text", victoryText);
            root.Q<Label>("victory-spares").SetBinding("text", sparesText);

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
            OnClick("menu-new", () => NewGameRequested?.Invoke(level));
            foreach (SkillLevel choice in Enum.GetValues(typeof(SkillLevel)))
                OnClick(GetLevelButton(choice), () => NewGameRequested?.Invoke(choice));

            OnToggle("menu-animation", isAnimated, value =>
            {
                isAnimated = value;
                AnimationChanged?.Invoke(value);
            });
            OnToggle("menu-rotation", isRotationLocked, value =>
            {
                isRotationLocked = value;
                ScreenRotation.SetLocked(value);
            });

            OnClick("menu-window", DisplayMode.UseWindow);
            OnClick("menu-fullscreen", DisplayMode.UseFullScreen);
            OnClick("menu-about", () => Show(ScreenId.About));
            OnClick("menu-quit", Application.Quit);
        }

        void Update()
        {
            // Alt + Enter also changes the mode, so the menu cannot just remember it.
            if (Current == ScreenId.Menu && root != null)
                RefreshDisplayButtons();
        }

        public void Close()
        {
            Show(ScreenId.None);
        }

        public void ShowRules(SkillLevel newLevel)
        {
            level = newLevel;
            Show(ScreenId.Rules);
        }

        public void ShowVictory(GameSession session)
        {
            int seconds = (int)session.ElapsedTime;
            time.Value = $"{seconds / 60}:{seconds % 60:00}";
            clicks.Value = session.Clicks;
            spares.Value = NetworkTracer.CountUnusedCells(session.Board);
            victoryText.RefreshString();
            sparesText.RefreshString();
            Show(ScreenId.Victory);
        }

        public void SetLevel(SkillLevel newLevel)
        {
            level = newLevel;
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
                root.Q(GetLevelButton(choice)).EnableInClassList(CurrentLevelClass, choice == level);

            SetVisible("rules-master", level == SkillLevel.Master);
            SetVisible("rules-insane", level == SkillLevel.Insane);
            SetVisible("victory-spares", spares.Value > 0);
            SetVisible("menu-quit", DisplayMode.IsSupported);
            SetVisible("menu-rotation", ScreenRotation.IsSupported);
            RefreshDisplayButtons();
            FocusMainButton();
        }

        void RefreshDisplayButtons()
        {
            SetVisible("menu-window", DisplayMode.IsSupported && Screen.fullScreen);
            SetVisible("menu-fullscreen", DisplayMode.IsSupported && !Screen.fullScreen);
        }

        // Enter activates the main button, so the keyboard is enough to play.
        void FocusMainButton()
        {
            (root.panel?.focusController.focusedElement as VisualElement)?.Blur();
            if (IsOpen)
                root.Q(Current.ToString().ToLowerInvariant()).Q<Button>(null, "main").Focus();
        }

        void SetVisible(string elementName, bool isVisible)
        {
            root.Q(elementName).EnableInClassList(HiddenClass, !isVisible);
        }

        void OnClick(string buttonName, Action action)
        {
            root.Q<Button>(buttonName).clicked += action;
        }

        void OnToggle(string toggleName, bool value, Action<bool> action)
        {
            var toggle = root.Q<Toggle>(toggleName);
            toggle.SetValueWithoutNotify(value);
            toggle.RegisterValueChangedCallback(change => action(change.newValue));
        }

        static string GetLevelButton(SkillLevel choice)
        {
            return "level-" + choice.ToString().ToLowerInvariant();
        }
    }
}
