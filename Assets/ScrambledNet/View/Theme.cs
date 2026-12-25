// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>Each part of the board that a theme can paint.</summary>
    public enum ThemePart
    {
        Background, Tile, TileEdge, LockedTile, EmptyTile, Padlock, Focus, Shine,
        CableOn, CableOff, Data, DataEdge, Spark, Glow,
        FrameOn, FrameOff, ScreenOn, ScreenOff, Bars,
        ServerFrame, ServerRack, LedOn, LedWait
    }

    /// <summary>A color that the player changed, as text, so that it survives new parts and versions.</summary>
    [Serializable]
    public struct PartColor
    {
        public string part;
        public string color;

        public PartColor(ThemePart part, Color color)
        {
            this.part = part.ToString();
            this.color = "#" + ColorUtility.ToHtmlStringRGB(color);
        }

        public bool TryRead(out ThemePart themePart, out Color themeColor)
        {
            themeColor = default;
            return Enum.TryParse(part, out themePart) && Enum.IsDefined(typeof(ThemePart), themePart)
                && ColorUtility.TryParseHtmlString(color, out themeColor);
        }
    }

    /// <summary>
    /// A set of images and the colors that paint them. The SpriteRenderer multiplies the image by
    /// the color, so white images take any color and painted images stay the same with white.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrambled Net/Theme")]
    public sealed class Theme : ScriptableObject
    {
        public const string CustomId = "custom";

        [Tooltip("Saved with the choice of the player. The name on the screen is the text theme.<id>.")]
        [SerializeField] string id;
        [SerializeField] TileSprites sprites;

        [Header("Board")]
        public Color background = Color.black;
        public Color tile = Color.white;
        public Color tileEdge = Color.white;
        public Color lockedTile = Color.white;
        public Color emptyTile = Color.white;
        public Color padlock = Color.white;
        public Color focus = Color.white;
        public Color shine = Color.white;

        [Header("Cables and data")]
        public Color cableOn = Color.white;
        public Color cableOff = Color.white;
        public Color data = Color.white;
        public Color dataEdge = Color.white;
        public Color spark = Color.white;
        public Color glow = Color.white;

        [Header("Terminals")]
        public Color frameOn = Color.white;
        public Color frameOff = Color.white;
        public Color screenOn = Color.white;
        public Color screenOff = Color.white;
        public Color bars = Color.white;

        [Header("Server")]
        public Color serverFrame = Color.white;
        public Color serverRack = Color.white;
        public Color ledOn = Color.white;
        public Color ledWait = Color.white;

        public string Id => id;
        public TileSprites Sprites => sprites;

        /// <summary>Makes a theme with the images and colors of another one, ready to be changed.</summary>
        public static Theme CreateCustom(Theme start, PartColor[] changes)
        {
            Theme theme = Instantiate(start);
            theme.hideFlags = HideFlags.DontSave;
            theme.id = CustomId;
            foreach (PartColor change in changes)
            {
                if (change.TryRead(out ThemePart part, out Color color))
                    theme.SetColor(part, color);
            }
            return theme;
        }

        public Color GetColor(ThemePart part) => FindColor(part);

        public void SetColor(ThemePart part, Color color)
        {
            FindColor(part) = color;
        }

        ref Color FindColor(ThemePart part)
        {
            switch (part)
            {
                case ThemePart.Background: return ref background;
                case ThemePart.Tile: return ref tile;
                case ThemePart.TileEdge: return ref tileEdge;
                case ThemePart.LockedTile: return ref lockedTile;
                case ThemePart.EmptyTile: return ref emptyTile;
                case ThemePart.Padlock: return ref padlock;
                case ThemePart.Focus: return ref focus;
                case ThemePart.Shine: return ref shine;
                case ThemePart.CableOn: return ref cableOn;
                case ThemePart.CableOff: return ref cableOff;
                case ThemePart.Data: return ref data;
                case ThemePart.DataEdge: return ref dataEdge;
                case ThemePart.Spark: return ref spark;
                case ThemePart.Glow: return ref glow;
                case ThemePart.FrameOn: return ref frameOn;
                case ThemePart.FrameOff: return ref frameOff;
                case ThemePart.ScreenOn: return ref screenOn;
                case ThemePart.ScreenOff: return ref screenOff;
                case ThemePart.Bars: return ref bars;
                case ThemePart.ServerFrame: return ref serverFrame;
                case ThemePart.ServerRack: return ref serverRack;
                case ThemePart.LedOn: return ref ledOn;
                case ThemePart.LedWait: return ref ledWait;
                default: throw new ArgumentOutOfRangeException(nameof(part));
            }
        }
    }
}
