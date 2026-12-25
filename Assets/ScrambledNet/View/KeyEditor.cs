// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System;
using System.Collections.Generic;
using Unity.Localization;
using Unity.SmartStrings.PersistentVariables;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    /// <summary>
    /// The screen where the player chooses the keys: click a place and press the new key.
    /// </summary>
    public sealed class KeyEditor
    {
        const string Table = "Game";
        const string CurrentClass = "current";
        const string ClearKey = "<Keyboard>/delete";

        public event Action Changed;

        readonly KeyBindings bindings;
        readonly Dictionary<(InputAction action, int slot), Button> buttons =
            new Dictionary<(InputAction action, int slot), Button>();
        readonly LocalizedString messageText = new LocalizedString();
        readonly LocalizedString resetText = new LocalizedString();
        readonly LocalizedString helpText = new LocalizedString();
        readonly LocalizedString spaceText = new LocalizedString();
        readonly StringVariable movedKey = new StringVariable();
        readonly LocalizedString loserName = new LocalizedString();
        readonly StringVariable move = new StringVariable();
        readonly StringVariable turn = new StringVariable();
        readonly StringVariable back = new StringVariable();
        readonly StringVariable locks = new StringVariable();
        readonly StringVariable pause = new StringVariable();
        readonly StringVariable menu = new StringVariable();

        Button resetAll;
        InputActionRebindingExtensions.RebindingOperation operation;
        (InputAction action, int slot) waiting;
        string pressedPath;
        int finishedFrame = -1;
        bool isConfirming;

        public KeyEditor(KeyBindings bindings)
        {
            this.bindings = bindings;
            loserName.SetReference(Table, GetNameKey(bindings.Actions[0]));
            messageText.LocalVariables.Add(movedKey, "key");
            messageText.LocalVariables.Add(loserName, "action");
            messageText.SetReference(Table, "keys.hint");
            resetText.SetReference(Table, "keys.reset");
            helpText.LocalVariables.Add(move, "move");
            helpText.LocalVariables.Add(turn, "turn");
            helpText.LocalVariables.Add(back, "back");
            helpText.LocalVariables.Add(locks, "lock");
            helpText.LocalVariables.Add(pause, "pause");
            helpText.LocalVariables.Add(menu, "menu");
            helpText.SetReference(Table, "help.keys");
            spaceText.SetReference(Table, "key.space");
            spaceText.StringChanged += OnSpaceNameChanged;
        }

        // Also true in the frame of the choice, or the new key would already act on the game.
        public bool IsReading => operation != null || finishedFrame == Time.frameCount;

        public void Dispose()
        {
            Stop();
            spaceText.StringChanged -= OnSpaceNameChanged;
        }

        public void SetUp(VisualElement root)
        {
            Stop();
            buttons.Clear();
            var list = root.Q("keys-list");
            foreach (InputAction action in bindings.Actions)
                list.Add(CreateRow(action));

            root.Q<Label>("keys-message").SetBinding("text", messageText);
            root.Q<Label>("help-keys").SetBinding("text", helpText);
            resetAll = root.Q<Button>("keys-reset");
            resetAll.SetBinding("text", resetText);
            resetAll.clicked += ResetAll;
            Refresh();
        }

        public void Open()
        {
            isConfirming = false;
            messageText.SetReference(Table, "keys.hint");
            Refresh();
        }

        // Leaving the screen gives up the choice in progress.
        public void Stop()
        {
            operation?.Cancel();
        }

        VisualElement CreateRow(InputAction action)
        {
            var row = new VisualElement();
            row.AddToClassList("key-row");

            var label = new Label();
            label.AddToClassList("key-action");
            var text = new LocalizedString();
            text.SetReference(Table, GetNameKey(action));
            label.SetBinding("text", text);
            row.Add(label);

            for (int i = 0; i < KeyBindings.SlotCount; i++)
            {
                int slot = i;
                var button = new Button(() => Listen(action, slot)) { name = GetButtonName(action, slot) };
                button.AddToClassList("button");
                button.AddToClassList("key");
                button.SetEnabled(!bindings.IsFixed(action, slot));
                buttons[(action, slot)] = button;
                row.Add(button);
            }
            return row;
        }

        void Listen(InputAction action, int slot)
        {
            bool isSamePlace = operation != null && waiting == (action, slot);
            Stop();
            if (isSamePlace)
                return;

            waiting = (action, slot);
            pressedPath = null;
            isConfirming = false;
            messageText.SetReference(Table, "keys.wait");

            // The keys of the system stay with the system. The pressed key does not reach the game.
            operation = new InputActionRebindingExtensions.RebindingOperation()
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding("<Keyboard>/leftMeta")
                .WithControlsExcluding("<Keyboard>/rightMeta")
                .WithControlsExcluding("<Keyboard>/contextMenu")
                .WithControlsExcluding("<Keyboard>/printScreen")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithMatchingEventsBeingSuppressed()
                .WithActionEventNotificationsBeingSuppressed()
                .OnApplyBinding((_, path) => pressedPath = path)
                .OnComplete(_ => Finish())
                .OnCancel(_ => Finish())
                .Start();
            Refresh();
        }

        void Finish()
        {
            operation.Dispose();
            operation = null;
            finishedFrame = Time.frameCount;
            messageText.SetReference(Table, "keys.hint");

            if (pressedPath != null)
                Change(pressedPath);
            pressedPath = null;
            Refresh();
        }

        void Change(string path)
        {
            if (path == ClearKey)
            {
                bindings.Clear(waiting.action, waiting.slot);
            }
            else
            {
                InputAction loser = bindings.Assign(waiting.action, waiting.slot, path);
                if (loser != null)
                {
                    movedKey.Value = bindings.GetName(waiting.action, waiting.slot);
                    loserName.SetReference(Table, GetNameKey(loser));
                    messageText.SetReference(Table, "keys.moved");
                }
            }
            Changed?.Invoke();
        }

        // It throws the work of the player away, so it asks for a second click.
        void ResetAll()
        {
            Stop();
            messageText.SetReference(Table, "keys.hint");
            isConfirming = !isConfirming;
            if (!isConfirming)
            {
                bindings.Reset();
                Changed?.Invoke();
            }
            Refresh();
        }

        void OnSpaceNameChanged(string name)
        {
            bindings.SpaceName = name;
            Refresh();
        }

        void Refresh()
        {
            foreach (KeyValuePair<(InputAction action, int slot), Button> pair in buttons)
            {
                bool isWaiting = operation != null && waiting == pair.Key;
                pair.Value.text = isWaiting ? "\u2026" : bindings.GetName(pair.Key.action, pair.Key.slot);
                pair.Value.EnableInClassList(CurrentClass, isWaiting);
            }

            resetText.SetReference(Table, isConfirming ? "keys.reset.confirm" : "keys.reset");
            resetAll?.SetEnabled(bindings.IsChanged);

            move.Value = bindings.GetDirectionNames();
            turn.Value = bindings.GetNames("TurnClockwise");
            back.Value = bindings.GetNames("TurnCounterclockwise");
            locks.Value = bindings.GetNames("ToggleLock");
            pause.Value = bindings.GetNames("Pause");
            menu.Value = bindings.GetNames("Menu");
            helpText.RefreshString();
        }

        static string GetNameKey(InputAction action) => "key." + action.name.ToLowerInvariant();

        public static string GetButtonName(InputAction action, int slot) =>
            $"key-{action.name.ToLowerInvariant()}-{slot}";
    }
}
