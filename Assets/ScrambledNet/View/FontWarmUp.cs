// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Text;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace ScrambledNet.View
{
    /// <summary>
    /// Creates the font of the game with all its letters before the first screen appears.
    /// Unity would draw them together with the texts, and in 7.0 beta 2 the game sometimes
    /// opened with empty or broken texts.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class FontWarmUp : MonoBehaviour
    {
        const string Symbols = "−–—‘’“”•…€™←↑→↓";
        const int LetterSize = 64;
        const int Padding = 7;
        const int TextureSize = 2048;

        [SerializeField] Font source;

        PanelRenderer panel;
        FontAsset font;     // Only in memory: no file of the project changes.

        void Awake()
        {
            var letters = new StringBuilder(Symbols);
            AddRange(letters, 0x20, 0x7E);      // English.
            AddRange(letters, 0xA0, 0x17F);     // The other languages with Latin letters.

            font = FontAsset.CreateFontAsset(source, LetterSize, Padding, GlyphRenderMode.SDFAA,
                TextureSize, TextureSize, AtlasPopulationMode.Dynamic, true);
            font.TryAddCharacters(letters.ToString());

            panel = GetComponent<PanelRenderer>();
            panel.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDestroy()
        {
            panel.UnregisterUIReloadCallback(OnUIReload);
            Destroy(font);
        }

        // Every screen, and the open lists, inherit the font from the top of the panel.
        void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            root.panel.visualTree.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
        }

        static void AddRange(StringBuilder letters, int first, int last)
        {
            for (int code = first; code <= last; code++)
                letters.Append((char)code);
        }
    }
}
