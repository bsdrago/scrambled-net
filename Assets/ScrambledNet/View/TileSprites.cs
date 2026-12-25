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
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>One image of a drawing made of several, each with its own color.</summary>
    [Serializable]
    public struct TileLayer
    {
        public Sprite sprite;
        public ThemePart part;

        public TileLayer(Sprite sprite, ThemePart part)
        {
            this.sprite = sprite;
            this.part = part;
        }
    }

    /// <summary>The images of the board. Several themes may share them, with other colors.</summary>
    [CreateAssetMenu(menuName = "Scrambled Net/Tile Sprites")]
    public sealed class TileSprites : ScriptableObject
    {
        [Tooltip("White images take any color. Painted ones do not, so the player cannot change them.")]
        public bool isWhite;

        [Header("Index = direction bits (0 to 15)")]
        public Sprite[] connectedCables = new Sprite[16];
        public Sprite[] disconnectedCables = new Sprite[16];

        [Header("Background of the cell")]
        public Sprite normalTile;
        public Sprite lockedTile;
        public Sprite emptyTile;
        [Tooltip("Optional: drawn over a locked cell.")]
        public Sprite padlock;
        public Sprite focus;

        [Header("Devices, from the back to the front")]
        public TileLayer[] terminalOff;
        public TileLayer[] terminalOn;
        public TileLayer[] server;
        public TileLayer[] serverSolved;

        [Header("Data in the cables, from the back to the front")]
        public TileLayer[] pulse;
        public TileLayer[] pulseGrey;
        public Sprite glow;

        [Header("Shine of a refused cell, frame by frame")]
        public Sprite[] shine = new Sprite[8];

        public TileLayer[] GetDevice(Cell cell, bool isSolved)
        {
            if (cell.IsServer)
                return isSolved ? serverSolved : server;
            if (cell.IsTerminal)
                return cell.IsConnected ? terminalOn : terminalOff;
            return Array.Empty<TileLayer>();
        }
    }
}
