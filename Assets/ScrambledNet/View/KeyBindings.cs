// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace ScrambledNet.View
{
    /// <summary>
    /// The keys of the player. The asset has the default ones and never changes:
    /// the choices are overrides, kept only in memory and in the settings.
    /// </summary>
    public sealed class KeyBindings
    {
        public const int SlotCount = 3;     // Every action has this many bindings in the asset.

        // It leaves any screen and cancels a choice, so it cannot be used for anything else.
        const string FixedKey = "<Keyboard>/escape";

        readonly InputActionAsset asset;

        public KeyBindings(InputActionAsset asset)
        {
            this.asset = asset;
            Actions = asset.FindActionMap("Board", true).actions
                .Concat(asset.FindActionMap("Game", true).actions).ToArray();
        }

        public IReadOnlyList<InputAction> Actions { get; }

        public string SpaceName { get; set; } = "Space";

        public bool IsChanged => Actions.Any(action => action.bindings.Any(binding => binding.overridePath != null));

        public InputAction Find(string actionName) => Actions.First(action => action.name == actionName);

        // Empty when no key is in this place.
        public string GetPath(InputAction action, int slot) => action.bindings[slot].effectivePath ?? "";

        public bool IsFixed(InputAction action, int slot) => action.bindings[slot].path == FixedKey;

        /// <summary>
        /// A key does only one thing. If it had another use, it leaves it: returns the action that lost it.
        /// </summary>
        public InputAction Assign(InputAction action, int slot, string path)
        {
            InputAction loser = null;
            foreach (InputAction other in Actions)
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    if (GetPath(other, i) != path || (other == action && i == slot))
                        continue;
                    Clear(other, i);
                    if (other != action)
                        loser = other;
                }
            }
            Override(action, slot, path);
            return loser;
        }

        public void Clear(InputAction action, int slot)
        {
            Override(action, slot, "");
        }

        public void Reset()
        {
            asset.RemoveAllBindingOverrides();
        }

        // Going back to the default key leaves nothing to save.
        static void Override(InputAction action, int slot, string path)
        {
            if ((action.bindings[slot].path ?? "") == path)
                action.RemoveBindingOverride(slot);
            else
                action.ApplyBindingOverride(slot, path);
        }

        // Empty when nothing changed.
        public string Save() => asset.SaveBindingOverridesAsJson();

        // The text may come from another version of the game, or be damaged.
        public void Load(string json)
        {
            try
            {
                asset.LoadBindingOverridesFromJson(json);
            }
            catch (ArgumentException)
            {
                Reset();
            }

            foreach (InputAction action in Actions)
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    if (IsFixed(action, i))
                        action.RemoveBindingOverride(i);
                }
            }
        }

        /// <summary>The name that the player reads, in the layout of the keyboard in use.</summary>
        public string GetName(InputAction action, int slot)
        {
            string path = GetPath(action, slot);
            switch (path)
            {
                case "": return "";
                case FixedKey: return "Esc";
                case "<Keyboard>/upArrow": return "\u2191";
                case "<Keyboard>/downArrow": return "\u2193";
                case "<Keyboard>/leftArrow": return "\u2190";
                case "<Keyboard>/rightArrow": return "\u2192";
                case "<Keyboard>/space": return SpaceName;
            }

            // Only letters and signs change with the layout. The other names would come in capitals
            // and in the language of the system, and not in the one of the game.
            string printed = InputSystem.FindControl(path)?.displayName;
            return printed?.Length == 1
                ? printed.ToUpperInvariant()
                : InputControlPath.ToHumanReadableString(path,
                    InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        // All the keys of an action, as in "Z / N".
        public string GetNames(string actionName)
        {
            InputAction action = Find(actionName);
            return Join(Enumerable.Range(0, SlotCount).Select(slot => GetName(action, slot)));
        }

        // The four directions together, as in "\u2191 \u2190 \u2193 \u2192 / W A S D".
        public string GetDirectionNames()
        {
            InputAction[] directions = { Find("FocusUp"), Find("FocusLeft"), Find("FocusDown"), Find("FocusRight") };
            return Join(Enumerable.Range(0, SlotCount).Select(slot =>
                string.Join(" ", directions.Select(action => GetName(action, slot)).Where(name => name != ""))));
        }

        static string Join(IEnumerable<string> names)
        {
            string text = string.Join(" / ", names.Where(name => name != ""));
            return text == "" ? "\u2013" : text;
        }
    }
}
