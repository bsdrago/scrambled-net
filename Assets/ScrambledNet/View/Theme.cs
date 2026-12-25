// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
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

    /// <summary>
    /// A set of images and the colors that paint them. The SpriteRenderer multiplies the image by
    /// the color, so white images take any color and painted images stay the same with white.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrambled Net/Theme")]
    public sealed class Theme : ScriptableObject
    {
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

        public Color GetColor(ThemePart part) => part switch
        {
            ThemePart.Background => background,
            ThemePart.Tile => tile,
            ThemePart.TileEdge => tileEdge,
            ThemePart.LockedTile => lockedTile,
            ThemePart.EmptyTile => emptyTile,
            ThemePart.Padlock => padlock,
            ThemePart.Focus => focus,
            ThemePart.Shine => shine,
            ThemePart.CableOn => cableOn,
            ThemePart.CableOff => cableOff,
            ThemePart.Data => data,
            ThemePart.DataEdge => dataEdge,
            ThemePart.Spark => spark,
            ThemePart.Glow => glow,
            ThemePart.FrameOn => frameOn,
            ThemePart.FrameOff => frameOff,
            ThemePart.ScreenOn => screenOn,
            ThemePart.ScreenOff => screenOff,
            ThemePart.Bars => bars,
            ThemePart.ServerFrame => serverFrame,
            ThemePart.ServerRack => serverRack,
            ThemePart.LedOn => ledOn,
            ThemePart.LedWait => ledWait,
            _ => Color.white
        };
    }
}
