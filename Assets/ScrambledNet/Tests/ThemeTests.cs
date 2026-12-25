// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ScrambledNet.View;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEngine;

namespace ScrambledNet.Tests
{
    /// <summary>Checks every theme, so a new one cannot be left incomplete or hard to read.</summary>
    public class ThemeTests
    {
        // The difference of brightness that WCAG asks of graphics is 3. The cables without
        // signal are quiet on purpose, so they only need to be seen.
        const float ConnectedContrast = 3f;
        const float QuietContrast = 1.7f;
        const float HighContrast = 4.5f;

        static IEnumerable<Theme> AllThemes()
        {
            return AssetDatabase.FindAssets("t:Theme", new[] { "Assets/ScrambledNet" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Theme>);
        }

        // The colors of the classic theme are in its images.
        static IEnumerable<Theme> PaintedThemes() => AllThemes().Where(theme => theme.Id != "classic");

        [Test]
        public void Ids_AreUnique()
        {
            Assert.That(AllThemes().Count(), Is.EqualTo(9));
            Assert.That(AllThemes().Select(theme => theme.Id), Is.Unique);
        }

        [TestCaseSource(nameof(AllThemes))]
        public void Theme_HasImagesAndName(Theme theme)
        {
            TileSprites sprites = theme.Sprites;
            Assert.That(sprites.connectedCables.Skip(1), Has.None.Null);
            Assert.That(sprites.disconnectedCables.Skip(1), Has.None.Null);
            Assert.That(sprites.shine, Has.None.Null);
            Assert.That(new[] { sprites.normalTile, sprites.lockedTile, sprites.emptyTile, sprites.focus, sprites.glow },
                Has.None.Null);
            foreach (TileLayer[] layers in new[] { sprites.terminalOff, sprites.terminalOn, sprites.server,
                sprites.serverSolved, sprites.pulse, sprites.pulseGrey })
            {
                Assert.That(layers, Is.Not.Empty);
                Assert.That(layers.Select(layer => layer.sprite), Has.None.Null);
            }

            var collection = AssetDatabase.LoadAssetAtPath<ResourceTableCollection>(
                "Assets/ScrambledNet/Localization/Game/Game.asset");
            Assert.That(collection.SharedData.Entries.Any(entry => entry.Key == "theme." + theme.Id));
        }

        [TestCaseSource(nameof(PaintedThemes))]
        public void Cables_AreEasyToTellApart(Theme theme)
        {
            bool isHighContrast = theme.Id.StartsWith("contrast");
            Assert.That(GetContrast(theme.cableOn, theme.tile),
                Is.GreaterThan(isHighContrast ? HighContrast : ConnectedContrast));
            Assert.That(GetContrast(theme.cableOn, theme.lockedTile), Is.GreaterThan(2f));
            Assert.That(GetContrast(theme.cableOff, theme.tile),
                Is.GreaterThan(isHighContrast ? HighContrast : QuietContrast));
            Assert.That(GetContrast(theme.cableOn, theme.cableOff), Is.GreaterThan(1.4f));
            Assert.That(GetContrast(theme.shine, theme.tile), Is.GreaterThan(ConnectedContrast));
        }

        static float GetContrast(Color a, Color b)
        {
            float first = GetLuminance(a);
            float second = GetLuminance(b);
            return (Mathf.Max(first, second) + 0.05f) / (Mathf.Min(first, second) + 0.05f);
        }

        static float GetLuminance(Color color)
        {
            Color linear = color.linear;
            return 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
        }
    }
}
