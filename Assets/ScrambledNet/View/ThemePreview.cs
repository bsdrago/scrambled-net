// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System.Collections.Generic;
using Unity.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    /// <summary>
    /// Draws cells of the board in the screens, with the images and colors of a theme.
    /// The classes of the element tell what the cell has, as in "tile cable-right server".
    /// </summary>
    public static class ThemePreview
    {
        public const string TileClass = "tile";
        public const string ButtonClass = "theme";

        // The class, the direction bits of the cable, and whether it has signal.
        static readonly (string name, int bits, bool isOn)[] Cables =
        {
            ("cable-right", 0b0100, true),
            ("cable-left", 0b0001, true),
            ("cable-horizontal", 0b0101, true),
            ("cable-corner", 0b1100, true),
            ("grey-vertical", 0b1010, false),
            ("grey-left", 0b0001, false),
            ("grey-tee", 0b0111, false)
        };

        // Everything that must be told apart: server, data, terminals with and without signal.
        static readonly string[][] Sample =
        {
            new[] { "cable-right", "server" },
            new[] { "cable-horizontal", "data" },
            new[] { "cable-left", "terminal-on" },
            new[] { "grey-vertical" },
            new[] { "grey-left", "terminal-off" }
        };

        public static string GetButtonName(Theme theme) => "theme-" + theme.Id;

        public static Button CreateButton(Theme theme, string table)
        {
            var button = new Button { name = GetButtonName(theme) };
            button.AddToClassList("button");
            button.AddToClassList(ButtonClass);

            var strip = new VisualElement();
            strip.AddToClassList("theme-strip");
            foreach (string[] contents in Sample)
            {
                var tile = new VisualElement();
                tile.AddToClassList(TileClass);
                foreach (string content in contents)
                    tile.AddToClassList(content);
                strip.Add(tile);
            }
            FillStrip(strip, theme);
            button.Add(strip);

            var label = new Label();
            label.AddToClassList("theme-name");
            var text = new LocalizedString();
            text.SetReference(table, "theme." + theme.Id);
            label.SetBinding("text", text);
            button.Add(label);
            return button;
        }

        /// <summary>Paints a group of cells and what is behind them.</summary>
        public static void FillStrip(VisualElement strip, Theme theme)
        {
            strip.style.backgroundColor = theme.background;
            strip.Query(null, TileClass).ForEach(tile => Fill(tile, theme));
        }

        public static void Fill(VisualElement tile, Theme theme)
        {
            TileSprites sprites = theme.Sprites;
            tile.Clear();
            tile.style.backgroundColor = theme.tileEdge;

            if (tile.ClassListContains("tile-empty"))
                Add(tile, sprites.emptyTile, theme.emptyTile);
            else if (tile.ClassListContains("tile-locked"))
                Add(tile, sprites.lockedTile, theme.lockedTile);
            else
                Add(tile, sprites.normalTile, theme.tile);
            if (tile.ClassListContains("tile-locked") && sprites.padlock != null)
                Add(tile, sprites.padlock, theme.padlock);

            foreach ((string name, int bits, bool isOn) in Cables)
            {
                if (tile.ClassListContains(name))
                    Add(tile, (isOn ? sprites.connectedCables : sprites.disconnectedCables)[bits],
                        isOn ? theme.cableOn : theme.cableOff);
            }

            if (tile.ClassListContains("spark"))
                Add(tile, sprites.glow, theme.spark);
            if (tile.ClassListContains("data"))
                Add(tile, sprites.pulse, theme);
            if (tile.ClassListContains("server"))
                Add(tile, sprites.server, theme);
            if (tile.ClassListContains("terminal-on"))
                Add(tile, sprites.terminalOn, theme);
            if (tile.ClassListContains("terminal-off"))
                Add(tile, sprites.terminalOff, theme);
            if (tile.ClassListContains("glow"))
                Add(tile, sprites.glow, theme.glow);
            if (tile.ClassListContains("shine"))
                Add(tile, sprites.shine[sprites.shine.Length / 2], theme.shine);
            if (tile.ClassListContains("tile-focus"))
                Add(tile, sprites.focus, theme.focus);
        }

        static void Add(VisualElement tile, IEnumerable<TileLayer> layers, Theme theme)
        {
            foreach (TileLayer layer in layers)
                Add(tile, layer.sprite, theme.GetColor(layer.part));
        }

        static void Add(VisualElement tile, Sprite sprite, Color color)
        {
            var image = new VisualElement { pickingMode = PickingMode.Ignore };
            image.AddToClassList("tile-part");
            image.style.backgroundImage = Background.FromSprite(sprite);
            image.style.unityBackgroundImageTintColor = color;
            tile.Add(image);
        }
    }
}
