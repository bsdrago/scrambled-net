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

using System.Collections.Generic;
using ScrambledNet.Core;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>
    /// Draws one cell. The rules stay in the Cell; only the shine, which is
    /// just a visual effect, is controlled here.
    /// </summary>
    public sealed class CellView : MonoBehaviour
    {
        const float ShineDuration = 0.2f;

        [SerializeField] SpriteRenderer tile;     // Order 0: background.
        [SerializeField] SpriteRenderer cable;    // Order 1: the only one that turns.
        [SerializeField] SpriteRenderer device;   // Order 4 and up: server or terminal, over the data.
        [SerializeField] SpriteRenderer shine;    // Order 10: passes over the device.

        // Most cells have no device and no padlock, so the renderers are created when needed.
        readonly List<SpriteRenderer> deviceLayers = new List<SpriteRenderer>();
        SpriteRenderer padlock;
        float shineTime = ShineDuration;

        // A band of light crosses the cell.
        public void Shine()
        {
            shineTime = 0f;
        }

        public void Render(Cell cell, Theme theme, bool isSolved)
        {
            // The whole board may be turned, but the screens stay upright. The tile corrects itself
            // in steps of 90 degrees, or there would be gaps between the cells during the turn.
            float boardAngle = transform.eulerAngles.z;
            tile.transform.localRotation = Quaternion.Euler(0f, 0f, -90f * Mathf.Round(boardAngle / 90f));
            device.transform.rotation = Quaternion.identity;
            shine.transform.rotation = Quaternion.identity;

            TileSprites sprites = theme.Sprites;
            RenderTile(cell, theme);

            // In Unity a positive angle is counterclockwise, hence the minus sign.
            cable.enabled = !cell.IsEmpty && !cell.IsBlind;
            cable.sprite = (cell.IsConnected
                ? sprites.connectedCables
                : sprites.disconnectedCables)[(int)cell.Connections];
            cable.color = cell.IsConnected ? theme.cableOn : theme.cableOff;
            cable.transform.localRotation = Quaternion.Euler(0f, 0f, -cell.Angle);

            RenderDevice(sprites.GetDevice(cell, isSolved), theme);
            RenderShine(theme);
        }

        void RenderTile(Cell cell, Theme theme)
        {
            TileSprites sprites = theme.Sprites;
            if (cell.IsEmpty)
                Paint(tile, sprites.emptyTile, theme.emptyTile);
            else if (cell.IsLocked)
                Paint(tile, sprites.lockedTile, theme.lockedTile);
            else
                Paint(tile, sprites.normalTile, theme.tile);

            bool hasPadlock = cell.IsLocked && sprites.padlock != null;
            if (hasPadlock && padlock == null)
                padlock = AddRenderer(tile, tile.sortingOrder + 1);
            if (padlock != null)
                padlock.enabled = hasPadlock;
            if (hasPadlock)
                Paint(padlock, sprites.padlock, theme.padlock);
        }

        void RenderDevice(TileLayer[] layers, Theme theme)
        {
            while (deviceLayers.Count < layers.Length)
                deviceLayers.Add(deviceLayers.Count == 0
                    ? device
                    : AddRenderer(device, device.sortingOrder + deviceLayers.Count));

            for (int i = 0; i < deviceLayers.Count; i++)
            {
                deviceLayers[i].enabled = i < layers.Length;
                if (i < layers.Length)
                    Paint(deviceLayers[i], layers[i].sprite, theme.GetColor(layers[i].part));
            }
        }

        void RenderShine(Theme theme)
        {
            shine.enabled = shineTime < ShineDuration;
            if (!shine.enabled)
                return;

            Sprite[] frames = theme.Sprites.shine;
            Paint(shine, frames[(int)(shineTime / ShineDuration * frames.Length)], theme.shine);
            shineTime += Time.deltaTime;
        }

        static void Paint(SpriteRenderer target, Sprite sprite, Color color)
        {
            target.sprite = sprite;
            target.color = color;
        }

        // A child, so that it turns together with the first image.
        static SpriteRenderer AddRenderer(SpriteRenderer first, int order)
        {
            var layer = new GameObject("Layer").AddComponent<SpriteRenderer>();
            layer.transform.SetParent(first.transform, false);
            layer.sharedMaterial = first.sharedMaterial;
            layer.sortingLayerID = first.sortingLayerID;
            layer.sortingOrder = order;
            return layer;
        }
    }
}
