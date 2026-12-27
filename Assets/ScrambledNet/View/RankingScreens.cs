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
using System.Threading.Tasks;
using ScrambledNet.Core;
using Unity.Localization;
using Unity.SmartStrings.PersistentVariables;
using UnityEngine;
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    /// <summary>
    /// The three screens of the ranking: the invitation, the list of countries and the leaderboard.
    /// </summary>
    public sealed class RankingScreens
    {
        const string Table = "Game";
        const string CurrentClass = "current";
        const float CheckInterval = 20f;     // Seconds. The server looks at the queue once a minute.
        const int CheckLimit = 6;

        readonly string countryFile;
        readonly NicknameFilter filter;
        readonly GameScreens screens;
        readonly LocalizedString statusText = new LocalizedString();
        readonly StringVariable place = new StringVariable();
        readonly IntVariable total = new IntVariable();

        VisualElement root;
        CountryNames countries;
        string countriesLanguage;
        string chosenCountry = "";
        ScreenId afterJoin;
        SkillLevel level;
        bool isByTime;
        OnlineLeaderboard board;
        int boardDay;
        string reported;
        bool isErasing;
        int visit;                           // Changes when the answer on its way is no longer wanted.

        public RankingScreens(GameScreens screens, string countryFile, string blockedWords)
        {
            filter = new NicknameFilter(blockedWords);
            this.screens = screens;
            this.countryFile = countryFile;
            statusText.LocalVariables.Add(place, "place");
            statusText.LocalVariables.Add(total, "total");
            statusText.SetReference(Table, "ranking.checking");
        }

        public DailyRanking Ranking { get; set; }

        public bool IsAvailable => Ranking != null && Ranking.IsAvailable;

        // The game asks after a victory, until the player decides.
        public bool IsInviting => IsAvailable && Ranking.Profile.choice == RankingChoice.NotAsked;

        public bool IsTyping => screens.Current == ScreenId.Join
            && root?.panel?.focusController?.focusedElement is TextField;

        static int Today => DailyChallenge.GetDay(DateTime.UtcNow);

        public void SetUp(VisualElement newRoot)
        {
            root = newRoot;
            var nickname = root.Q<TextField>("join-nickname");
            nickname.maxLength = Nickname.Length;
            nickname.RegisterCallback<FocusOutEvent>(_ => nickname.value = Nickname.Clean(nickname.value));

            OnClick("join-country", ShowCountries);
            OnClick("join-yes", Join);
            OnClick("join-no", Leave);
            OnClick("report-send", SendReport);
            OnClick("report-back", CloseReport);
            OnClick("join-back", CloseJoin);
            OnClick("countries-back", CloseCountries);
            OnClick("ranking-profile", ShowJoin);
            OnClick("ranking-back", screens.CloseResult);
            OnClick("ranking-clicks", () => ChooseOrder(false));
            OnClick("ranking-time", () => ChooseOrder(true));
            foreach (SkillLevel choice in Enum.GetValues(typeof(SkillLevel)))
                OnClick(GetLevelButton(choice), () => ShowLeaderboard(choice));
            root.Q<Label>("ranking-status").SetBinding("text", statusText);
        }

        // The leaderboard, or first the invitation for who is not in the ranking.
        public void Open(SkillLevel newLevel)
        {
            level = newLevel;
            if (Ranking.Profile.HasJoined)
                ShowLeaderboard(newLevel);
            else
                ShowJoin();
        }

        void ShowJoin()
        {
            if (screens.Current != ScreenId.Countries)
                afterJoin = screens.Current;
            RankingProfile profile = Ranking.Profile;
            RefreshCountries();
            chosenCountry = profile.country;
            if (profile.choice == RankingChoice.NotAsked && countries.Contains(DeviceRegion.Find()))
                chosenCountry = DeviceRegion.Find();
            root.Q<TextField>("join-nickname").SetValueWithoutNotify(profile.nickname);
            SetWarning(false);
            AskToErase(false);
            RefreshJoin();
            screens.Show(ScreenId.Join);
        }

        void RefreshJoin()
        {
            bool hasJoined = Ranking.Profile.HasJoined;
            SetText(root.Q<Button>("join-yes"), hasJoined ? "ranking.save" : "ranking.join");
            var country = root.Q<Button>("join-country");
            if (chosenCountry == "")
            {
                SetText(country, "ranking.hidden");
                return;
            }
            country.ClearBinding("text");
            country.text = countries.Find(chosenCountry);
        }

        void Join()
        {
            string nickname = Nickname.Clean(root.Q<TextField>("join-nickname").value);
            SetWarning(filter.IsOffensive(nickname));
            if (filter.IsOffensive(nickname))
                return;

            RankingProfile profile = Ranking.Profile;
            profile.choice = RankingChoice.Join;
            profile.nickname = nickname;
            profile.country = chosenCountry;
            SaveStore.WriteRankingProfile(profile);
            ShowLeaderboard(level);
        }

        void SetWarning(bool isVisible) => root.Q("join-warning").EnableInClassList("hidden", !isVisible);

        // For who is in the ranking there is no way back, so the first press only asks.
        void Leave()
        {
            if (Ranking.Profile.HasJoined && !isErasing)
            {
                AskToErase(true);
                return;
            }
            Ranking.Leave();
            CloseJoin();
        }

        void AskToErase(bool isAsking)
        {
            isErasing = isAsking;
            SetText(root.Q<Button>("join-no"), !Ranking.Profile.HasJoined ? "ranking.leave"
                : isAsking ? "ranking.erase.confirm" : "ranking.erase");
        }

        void ShowReport(OnlineEntry entry)
        {
            reported = entry.player;
            root.Q<Label>("report-name").text = Nickname.Clean(entry.nickname);
            screens.Show(ScreenId.Report);
        }

        void SendReport()
        {
            Ranking.Report(reported, boardDay, level);
            CloseReport();
        }

        public void CloseReport() => ShowLeaderboard(level);

        public void CloseJoin()
        {
            if (afterJoin == ScreenId.Ranking && Ranking.Profile.HasJoined)
                ShowLeaderboard(level);
            else if (afterJoin == ScreenId.Victory)
                screens.Show(ScreenId.Victory);
            else
                screens.CloseResult();
        }

        // Rebuilt only when the language changes.
        void RefreshCountries()
        {
            string language = LocalizationSettings.SelectedLocale.Identifier.Code;
            var list = root.Q<ScrollView>("countries-list");
            if (countries != null && countriesLanguage == language && list.childCount > 0)
                return;
            countries = new CountryNames(countryFile, language);
            countriesLanguage = language;
            list.Clear();
            SetText(AddCountry(list, ""), "ranking.hidden");
            foreach (string code in countries.SortedCodes)
                AddCountry(list, code).text = countries.Find(code);
        }

        Button AddCountry(ScrollView list, string code)
        {
            var button = new Button(() => ChooseCountry(code)) { userData = code };
            button.AddToClassList("button");
            button.AddToClassList("language-choice");
            list.Add(button);
            return button;
        }

        void ShowCountries()
        {
            var list = root.Q<ScrollView>("countries-list");
            VisualElement current = null;
            list.Query<Button>(null, "language-choice").ForEach(button =>
            {
                bool isCurrent = (string)button.userData == chosenCountry;
                button.EnableInClassList(CurrentClass, isCurrent);
                if (isCurrent)
                    current = button;
            });
            screens.Show(ScreenId.Countries);

            // The list has no size until the screen is laid out, so wait before scrolling.
            if (current != null)
                list.schedule.Execute(() => list.ScrollTo(current)).StartingIn(50);
        }

        void ChooseCountry(string code)
        {
            chosenCountry = code;
            RefreshJoin();
            CloseCountries();
        }

        // Keeps what the player has already written.
        public void CloseCountries() => screens.Show(ScreenId.Join);

        void ChooseOrder(bool isNowByTime)
        {
            isByTime = isNowByTime;
            RefreshLeaderboard();
        }

        void ShowLeaderboard(SkillLevel newLevel)
        {
            level = newLevel;
            board = null;
            RefreshCountries();
            RefreshLeaderboard();
            root.Q<Label>("ranking-status").visible = false;
            screens.Show(ScreenId.Ranking);
            _ = Load(++visit);
        }

        // Asks again while the server has not looked at the result of the player.
        async Task Load(int thisVisit)
        {
            for (int i = 0; i < CheckLimit; i++)
            {
                int day = Today;
                await Ranking.FindSeed(day);
                await Ranking.SendResults();
                OnlineLeaderboard answer = await Ranking.ReadLeaderboard(day, level);
                if (!IsWanted(thisVisit))
                    return;
                board = answer;
                boardDay = day;
                root.Q<Label>("ranking-status").visible = true;
                if (!RefreshLeaderboard())
                    return;

                float end = Time.realtimeSinceStartup + CheckInterval;
                while (Time.realtimeSinceStartup < end)
                {
                    await Awaitable.NextFrameAsync();
                    if (!IsWanted(thisVisit))
                        return;
                }
            }
        }

        bool IsWanted(int thisVisit)
        {
            return thisVisit == visit && screens != null && screens.Current == ScreenId.Ranking;
        }

        // True if the result of the player is still on its way.
        bool RefreshLeaderboard()
        {
            foreach (SkillLevel choice in Enum.GetValues(typeof(SkillLevel)))
                root.Q(GetLevelButton(choice)).EnableInClassList(CurrentClass, choice == level);
            root.Q("ranking-clicks").EnableInClassList(CurrentClass, !isByTime);
            root.Q("ranking-time").EnableInClassList(CurrentClass, isByTime);

            var list = root.Q<ScrollView>("ranking-list");
            list.Clear();
            OnlineEntry[] entries = board == null ? Array.Empty<OnlineEntry>()
                : isByTime ? board.shortestTime : board.fewestClicks;
            VisualElement mine = null;
            for (int i = 0; i < entries.Length; i++)
            {
                VisualElement row = CreateRow(i + 1, entries[i]);
                list.Add(row);
                if (entries[i].player == Ranking.Profile.player)
                    mine = row;
            }
            if (list.Q(null, "ranking-other") != null)
            {
                var hint = new Label();
                hint.AddToClassList("ranking-hint");
                var text = new LocalizedString();
                text.SetReference(Table, "report.hint");
                hint.SetBinding("text", text);
                list.Add(hint);
            }
            if (mine != null)
            {
                // The list may be built again before this runs, and then the row is gone.
                list.schedule.Execute(() =>
                {
                    if (list.Contains(mine))
                        list.ScrollTo(mine);
                }).StartingIn(50);
            }

            int index = Array.FindIndex(entries, entry => entry.player == Ranking.Profile.player);
            return ShowStatus(index);
        }

        bool ShowStatus(int index)
        {
            SavedGame result = SaveStore.ReadDailyResult(Today, level);
            string status = "ranking.checking";
            if (board == null)
                status = "ranking.offline";
            else if (index >= 0)
                status = SetPlace((index + 1).ToString());
            else if (result != null && !Ranking.CanEnter(result))
                status = "ranking.out";
            else if (result != null && board.clickPlaces.Contains(result.clicks))
                status = SetPlace("≈ " + GetPlace(result));
            else if (result == null)
                status = board.fewestClicks.Length == 0 ? "ranking.empty" : null;

            root.Q("ranking-status").EnableInClassList("hidden", status == null);
            if (status != null)
                statusText.SetReference(Table, status);
            return status == "ranking.checking";
        }

        string SetPlace(string text)
        {
            place.Value = text;
            total.Value = board.clickPlaces.Total;
            return "ranking.place";
        }

        // Outside the first hundred only the counts are known.
        int GetPlace(SavedGame result)
        {
            return isByTime ? board.timePlaces.GetPlace(PlaceCounts.GetTimeStep(result.elapsedTime))
                : board.clickPlaces.GetPlace(result.clicks);
        }

        VisualElement CreateRow(int number, OnlineEntry entry)
        {
            var row = new VisualElement();
            row.AddToClassList("record-row");
            row.EnableInClassList("ranking-mine", entry.player == Ranking.Profile.player);
            AddLabel(row, number.ToString(), "record-cell").AddToClassList("ranking-place");

            var person = new VisualElement();
            person.AddToClassList("ranking-person");
            string name = Nickname.Clean(entry.nickname);
            bool hasName = CanShow(name) && !Ranking.Profile.hiddenPlayers.Contains(entry.player);
            AddLabel(person, hasName ? name : GetPlayerName(entry.player), "ranking-name");
            if (hasName && entry.player != Ranking.Profile.player)
            {
                row.AddToClassList("ranking-other");
                row.AddManipulator(new Clickable(() => ShowReport(entry)));
            }
            string country = countries.Find(entry.country);
            if (country != "")
                AddLabel(person, country, "ranking-country");
            row.Add(person);

            AddLabel(row, entry.clicks.ToString(), "record-cell");
            AddLabel(row, GameScreens.FormatTime(entry.time), "record-cell");
            return row;
        }

        static Label AddLabel(VisualElement parent, string text, string className)
        {
            // The text comes from other people, so it must not be read as formatting.
            var label = new Label(text) { enableRichText = false, parseEscapeSequences = false };
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        // The fonts of the system write the names that ours cannot, but Unity draws nothing for
        // the Arabic ones, and a browser lends no fonts.
        public static bool CanShow(string name)
        {
            const char afterCyrillic = '\u0530';
            bool hasSystemFonts = Application.platform != RuntimePlatform.WebGLPlayer;
            return name != "" && name.All(letter => letter < afterCyrillic || hasSystemFonts && !IsArabic(letter));
        }

        static bool IsArabic(char letter)
        {
            return letter is >= '\u0600' and <= '\u08FF' and not (>= '\u0780' and <= '\u089F')
                or >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFE';
        }

        static string GetPlayerName(string player)
        {
            var name = new LocalizedString();
            name.SetReference(Table, "ranking.player");
            return $"{name.GetLocalizedString()} #{RankingProfile.GetNumber(player)}";
        }

        static void SetText(Button button, string key)
        {
            var text = new LocalizedString();
            text.SetReference(Table, key);
            button.SetBinding("text", text);
        }

        static string GetLevelButton(SkillLevel choice) => "ranking-level-" + (int)choice;

        void OnClick(string buttonName, Action action) => root.Q<Button>(buttonName).clicked += action;
    }
}
