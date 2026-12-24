// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from Cell.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using ScrambledNet.Core;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>Draws one cell. It keeps no state: it only shows what the Cell says.</summary>
    public sealed class CellView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer tile;     // Order 0: background.
        [SerializeField] SpriteRenderer cable;    // Order 1: the only one that turns.
        [SerializeField] SpriteRenderer device;   // Order 2: server or terminal.

        public void Render(Cell cell, TileSprites tiles, bool isSolved)
        {
            tile.sprite = cell.IsEmpty ? tiles.emptyTile
                : cell.IsLocked ? tiles.lockedTile
                : tiles.normalTile;

            Sprite[] cables = cell.IsConnected
                ? tiles.connectedCables
                : tiles.disconnectedCables;
            cable.enabled = !cell.IsEmpty && !cell.IsBlind;
            cable.sprite = cables[(int)cell.Connections];

            // In Unity a positive angle is counterclockwise, hence the minus sign.
            cable.transform.localRotation = Quaternion.Euler(0f, 0f, -cell.Angle);

            device.sprite = GetDeviceSprite(cell, tiles, isSolved);
        }

        static Sprite GetDeviceSprite(Cell cell, TileSprites tiles, bool isSolved)
        {
            if (cell.IsServer)
                return isSolved ? tiles.serverSolved : tiles.server;
            if (cell.IsTerminal)
                return cell.IsConnected ? tiles.terminalOn : tiles.terminalOff;
            return null;
        }
    }
}
