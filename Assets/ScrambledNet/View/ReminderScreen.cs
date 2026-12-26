// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Linq;
using ScrambledNet.Core;
using Unity.Localization;
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    public enum ReminderChoice { NotAsked, On, Off }

    /// <summary>
    /// Asks if the player wants a reminder of the daily challenge, and when. Only for phones.
    /// </summary>
    public sealed class ReminderScreen
    {
        const string Table = "Game";
        const int HoursInDay = 24;

        readonly GameScreens screens;
        VisualElement root;
        ScreenId previous;
        int hour;

        public ReminderScreen(GameScreens screens) => this.screens = screens;

        public bool IsSupported { get; set; } = PhoneNotifications.IsSupported;

        // The game asks after a victory, until the player decides.
        public bool IsInviting => IsSupported && screens.Settings.reminder == ReminderChoice.NotAsked;

        public void SetUp(VisualElement newRoot)
        {
            root = newRoot;
            OnClick("victory-reminder", Open);
            OnClick("daily-reminder", Open);
            OnClick("reminder-earlier", () => ChangeHour(-1));
            OnClick("reminder-later", () => ChangeHour(1));
            OnClick("reminder-on", TurnOn);
            OnClick("reminder-off", () => Choose(ReminderChoice.Off));
            OnClick("reminder-back", Close);
        }

        void Open()
        {
            previous = screens.Current;
            hour = screens.Settings.reminderHour;
            ChangeHour(0);
            SetWarning(false);
            screens.Show(ScreenId.Reminder);
        }

        void ChangeHour(int step)
        {
            hour = (hour + step + HoursInDay) % HoursInDay;
            root.Q<Label>("reminder-hour").text = $"{hour:00}:00";
        }

        async void TurnOn()
        {
            // The system stops asking after some refusals, and then only its settings can help.
            bool isSecondTry = !root.Q("reminder-warning").ClassListContains("hidden");
            bool isAllowed = await PhoneNotifications.AskPermission();
            if (screens == null || screens.Current != ScreenId.Reminder)
                return;
            if (isAllowed)
                Choose(ReminderChoice.On);
            else if (isSecondTry)
                PhoneNotifications.OpenSettings();
            SetWarning(!isAllowed);
        }

        void SetWarning(bool isVisible) => root.Q("reminder-warning").EnableInClassList("hidden", !isVisible);

        void Choose(ReminderChoice choice)
        {
            screens.Settings.reminder = choice;
            screens.Settings.reminderHour = hour;
            SaveStore.WriteSettings(screens.Settings);
            Plan();
            Close();
        }

        public void Close()
        {
            if (previous == ScreenId.Victory)
                screens.Show(ScreenId.Victory);
            else
                screens.ShowDaily();
        }

        // Called when the game closes, because the result of today changes the plan.
        public void Plan()
        {
            if (!IsSupported || screens.Settings.reminder == ReminderChoice.NotAsked)
                return;
            var times = screens.Settings.reminder == ReminderChoice.On
                ? ReminderPlan.GetTimes(DateTime.Now, screens.Settings.reminderHour, time => time.ToUniversalTime(), HasPlayed)
                : Enumerable.Empty<DateTime>();
            PhoneNotifications.Schedule(times, GetText("reminder.title"), GetText("reminder.message"));
        }

        static bool HasPlayed(int day)
        {
            return Enum.GetValues(typeof(SkillLevel)).Cast<SkillLevel>()
                .Any(level => SaveStore.ReadDailyResult(day, level) != null);
        }

        // The phone repeats the same answer when the game comes back, so each one counts once.
        public bool TakeOpening()
        {
            string opening = PhoneNotifications.FindOpening();
            if (opening == "" || opening == screens.Settings.openedReminder)
                return false;
            screens.Settings.openedReminder = opening;
            SaveStore.WriteSettings(screens.Settings);
            return true;
        }

        static string GetText(string key)
        {
            var text = new LocalizedString();
            text.SetReference(Table, key);
            return text.GetLocalizedString();
        }

        void OnClick(string buttonName, Action action) => root.Q<Button>(buttonName).clicked += action;
    }
}
