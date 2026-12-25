// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>The images of a theme. Another theme is just another asset of this type.</summary>
    [CreateAssetMenu(menuName = "Scrambled Net/Tile Sprites")]
    public sealed class TileSprites : ScriptableObject
    {
        [Header("Index = direction bits (0 to 15)")]
        public Sprite[] connectedCables = new Sprite[16];
        public Sprite[] disconnectedCables = new Sprite[16];

        [Header("Background of the cell")]
        public Sprite normalTile;
        public Sprite lockedTile;
        public Sprite emptyTile;

        [Header("Devices")]
        public Sprite terminalOff;
        public Sprite terminalOn;
        public Sprite server;
        public Sprite serverSolved;

        [Header("Data in the cables")]
        public Sprite pulse;
        public Sprite pulseGrey;
        public Sprite glow;

        [Header("Shine of a refused cell, frame by frame")]
        public Sprite[] shine = new Sprite[8];
    }
}
