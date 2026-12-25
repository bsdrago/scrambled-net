// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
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
    /// <summary>The bar at the top: clicks, level, time and the menu button.</summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class StatusBar : MonoBehaviour
    {
        const string Table = "Game";

        public event Action MenuRequested;
        public event Action StopRequested;

        readonly LocalizedString clicksText = new LocalizedString();
        readonly LocalizedString levelText = new LocalizedString();
        readonly IntVariable clicks = new IntVariable();

        PanelRenderer panel;
        VisualElement bar;
        Label clicksLabel;
        Label levelLabel;
        Label timeLabel;
        VisualElement menuButton;
        VisualElement stopButton;
        SkillLevel? shownLevel;
        int shownSeconds;
        int uiVersion;

        // The part of the screen height that the bar covers. Zero until the first layout.
        public float ScreenShare
        {
            get
            {
                if (bar?.panel == null)
                    return 0f;
                float share = bar.layout.height / bar.panel.visualTree.layout.height;
                return share > 0f && share < 0.5f ? share : 0f;     // It may still be NaN.
            }
        }

        void Awake()
        {
            // The variable is the {clicks} of the text in the table.
            clicksText.LocalVariables.Add(clicks, "clicks");
            clicksText.SetReference(Table, "status.clicks");

            panel = GetComponent<PanelRenderer>();
            panel.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDestroy()
        {
            panel.UnregisterUIReloadCallback(OnUIReload);
            clicksText.StringChanged -= OnClicksTextChanged;
            levelText.StringChanged -= OnLevelTextChanged;
        }

        // Called when the screen is ready, and again if its UXML is edited during Play.
        void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            // Same version: the elements are still the ones we already know.
            if (uiVersion == version)
                return;
            uiVersion = version;

            bar = root.Q(null, "status-bar");
            clicksLabel = root.Q<Label>("clicks");
            levelLabel = root.Q<Label>("level");
            timeLabel = root.Q<Label>("time");
            menuButton = root.Q("menu-button");
            stopButton = root.Q("stop-button");
            root.Q<Button>("menu-button").clicked += () => MenuRequested?.Invoke();
            root.Q<Button>("stop-button").clicked += () => StopRequested?.Invoke();
            shownSeconds = -1;

            // Called now and again whenever the language changes.
            clicksText.StringChanged -= OnClicksTextChanged;
            levelText.StringChanged -= OnLevelTextChanged;
            clicksText.StringChanged += OnClicksTextChanged;
            levelText.StringChanged += OnLevelTextChanged;
        }

        // Called every frame, but creates a text only when its value changes.
        public void Render(GameSession session)
        {
            if (timeLabel == null)
                return;     // The screen is not ready yet.

            if (clicks.Value != session.Clicks)
            {
                clicks.Value = session.Clicks;
                clicksText.RefreshString();
            }

            if (shownLevel != session.Level)
            {
                shownLevel = session.Level;
                levelText.SetReference(Table, GetLevelKey(session.Level));
            }

            // While the solver works, the same place stops it. Esc still opens the menu.
            menuButton.EnableInClassList("hidden", session.IsSolving);
            stopButton.EnableInClassList("hidden", !session.IsSolving);

            int seconds = (int)session.ElapsedTime;
            if (shownSeconds != seconds)
            {
                shownSeconds = seconds;
                timeLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
        }

        void OnClicksTextChanged(string text)
        {
            clicksLabel.text = text;
        }

        void OnLevelTextChanged(string text)
        {
            levelLabel.text = text;
        }

        static string GetLevelKey(SkillLevel level)
        {
            switch (level)
            {
                case SkillLevel.Novice: return "level.novice";
                case SkillLevel.Normal: return "level.normal";
                case SkillLevel.Expert: return "level.expert";
                case SkillLevel.Master: return "level.master";
                default: return "level.insane";
            }
        }
    }
}
