// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using Unity.Localization;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine;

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
        // The font of a language that the main one cannot write.
        [Serializable]
        struct LanguageFont
        {
            public string language;
            public Font source;
        }

        const string Symbols = "−–—‘’“”•…€™←↑→↓";
        const int LetterSize = 64;
        const int Padding = 7;
        const int TextureSize = 2048;
        const int FirstOtherLetter = 0x180;     // After the Latin letters.
        const int LastOtherLetter = 0xFFEF;

        [SerializeField] Font source;
        [SerializeField] LanguageFont[] languageFonts;

        readonly Dictionary<string, FontAsset> others = new Dictionary<string, FontAsset>();
        readonly HashSet<string> warm = new HashSet<string>();

        PanelRenderer panel;
        VisualElement top;
        FontAsset font;     // Only in memory: no file of the project changes.

        void Awake()
        {
            foreach (LanguageFont item in languageFonts)
                others.Add(item.language, CreateFont(item.source));
            foreach (Locale locale in LocalizationSettings.Instance.AvailableLocales)
            {
                if (others.TryGetValue(locale.Code, out FontAsset other))
                    other.TryAddCharacters(locale.LocaleName);
            }
            CreateMainFont(LocalizationSettings.SelectedLocale);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

            panel = GetComponent<PanelRenderer>();
            panel.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDestroy()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            panel.UnregisterUIReloadCallback(OnUIReload);
            Destroy(font);
            foreach (FontAsset other in others.Values)
                Destroy(other);
        }

        // Every screen, and the open lists, inherit the font from the top of the panel.
        void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            top = root.panel.visualTree;
            top.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
        }

        void OnLocaleChanged(Locale locale)
        {
            FontAsset previous = font;
            CreateMainFont(locale);
            if (top != null)
                top.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
            Destroy(previous);
        }

        // Latin letters, and then the other fonts. The one of the language comes first, because
        // Chinese, Japanese and Korean draw many of the same characters in different ways.
        // The others stay in the chain for the names in the list of languages.
        void CreateMainFont(Locale locale)
        {
            var letters = new StringBuilder(Symbols);
            AddRange(letters, 0x20, 0x7E);      // English.
            AddRange(letters, 0xA0, 0x17F);     // The other languages with Latin letters.

            font = CreateFont(source);
            font.TryAddCharacters(letters.ToString());

            string language = locale?.Code ?? "";
            font.fallbackFontAssetTable = others
                .OrderByDescending(item => item.Key == language)
                .Select(item => item.Value)
                .ToList();

            if (others.TryGetValue(language, out FontAsset other) && warm.Add(language))
                AddEveryLetter(other);
        }

        static FontAsset CreateFont(Font source)
        {
            return FontAsset.CreateFontAsset(source, LetterSize, Padding, GlyphRenderMode.SDFAA,
                TextureSize, TextureSize, AtlasPopulationMode.Dynamic, true);
        }

        // These fonts only have the letters that the texts of the game use.
        static void AddEveryLetter(FontAsset other)
        {
            var letters = new StringBuilder();
            for (int code = FirstOtherLetter; code <= LastOtherLetter; code++)
            {
                if (!char.IsSurrogate((char)code) && other.TryGetGlyphIndex((uint)code, out _))
                    letters.Append((char)code);
            }
            other.TryAddCharacters(letters.ToString());
        }

        static void AddRange(StringBuilder letters, int first, int last)
        {
            for (int code = first; code <= last; code++)
                letters.Append((char)code);
        }
    }
}
