// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ScrambledNet.View;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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
            Assert.That(AllThemes().Count(), Is.EqualTo(10));
            Assert.That(AllThemes().Select(theme => theme.Id), Is.Unique);
        }

        // An empty place in the list stops the game when it opens.
        [Test]
        public void TheGame_OffersEveryTheme()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/ScrambledNet/Scenes/Game.unity");
            try
            {
                GameScreens screens = scene.GetRootGameObjects()
                    .Select(item => item.GetComponentInChildren<GameScreens>(true)).First(item => item != null);
                SerializedProperty list = new SerializedObject(screens).FindProperty("themes");
                var offered = Enumerable.Range(0, list.arraySize)
                    .Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue);
                Assert.That(offered, Is.EquivalentTo(AllThemes()));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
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

        [Test]
        public void EveryPart_HasItsOwnColorAndName([Values] ThemePart part)
        {
            Theme theme = Theme.CreateCustom(FindTheme("modern"), Array.Empty<PartColor>());
            var others = Enum.GetValues(typeof(ThemePart)).Cast<ThemePart>().Where(other => other != part)
                .ToDictionary(other => other, theme.GetColor);
            var color = new Color(0.25f, 0.5f, 0.75f);
            theme.SetColor(part, color);

            Assert.That(theme.GetColor(part), Is.EqualTo(color));
            foreach (KeyValuePair<ThemePart, Color> other in others)
                Assert.That(theme.GetColor(other.Key), Is.EqualTo(other.Value));
            UnityEngine.Object.DestroyImmediate(theme);

            var collection = AssetDatabase.LoadAssetAtPath<ResourceTableCollection>(
                "Assets/ScrambledNet/Localization/Game/Game.asset");
            string key = "part." + part.ToString().ToLowerInvariant();
            Assert.That(collection.SharedData.Entries.Any(entry => entry.Key == key));
        }

        [Test]
        public void CustomTheme_ChangesOnlyWhatThePlayerChose()
        {
            Theme start = FindTheme("amber");
            Color before = start.cableOn;
            Theme theme = Theme.CreateCustom(start, new[] { new PartColor(ThemePart.CableOn, Color.red) });

            Assert.That(theme.Id, Is.EqualTo(Theme.CustomId));
            Assert.That(theme.cableOn, Is.EqualTo(Color.red));
            Assert.That(theme.cableOff, Is.EqualTo(start.cableOff));
            Assert.That(theme.Sprites, Is.SameAs(start.Sprites));
            Assert.That(start.cableOn, Is.EqualTo(before));
            UnityEngine.Object.DestroyImmediate(theme);
        }

        [Test]
        public void CustomTheme_IgnoresDamagedColors()
        {
            Theme start = FindTheme("amber");
            Theme theme = Theme.CreateCustom(start, new[]
            {
                new PartColor { part = "Unknown", color = "#ff0000" },
                new PartColor { part = "999", color = "#ff0000" },
                new PartColor { part = "Data", color = "red?" },
                new PartColor()
            });
            foreach (ThemePart part in Enum.GetValues(typeof(ThemePart)))
                Assert.That(theme.GetColor(part), Is.EqualTo(start.GetColor(part)));
            UnityEngine.Object.DestroyImmediate(theme);
        }

        [Test]
        public void CustomColors_SurviveTheSettings()
        {
            var settings = new Settings
            {
                customStartId = "orange",
                customColors = new[] { new PartColor(ThemePart.Bars, Color.green) }
            };
            var copy = JsonUtility.FromJson<Settings>(JsonUtility.ToJson(settings));
            copy.Repair();
            Assert.That(copy.customStartId, Is.EqualTo("orange"));
            Assert.That(copy.customColors.Single().TryRead(out ThemePart part, out Color color));
            Assert.That(part, Is.EqualTo(ThemePart.Bars));
            Assert.That(color, Is.EqualTo(Color.green));
        }

        [Test]
        public void OnlyTheClassic_CannotBePainted()
        {
            foreach (Theme theme in AllThemes())
                Assert.That(theme.Sprites.isWhite, Is.EqualTo(theme.Id != "classic"));
        }

        static Theme FindTheme(string id) => AllThemes().Single(theme => theme.Id == id);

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
