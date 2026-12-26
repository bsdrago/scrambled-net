// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Localization;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace ScrambledNet.Tests
{
    /// <summary>Checks the tables of every language, so a new one cannot be left incomplete.</summary>
    public class TranslationTests
    {
        static IEnumerable<TestCaseData> AllTexts()
        {
            foreach (ResourceTableCollection collection in FindCollections())
            {
                foreach (Locale locale in LocalizationEditorSettings.ActiveSettings.AvailableLocales)
                {
                    foreach (var entry in collection.SharedData.Entries)
                        yield return new TestCaseData(collection, locale, entry.Key)
                            .SetName($"Text {collection.TableCollectionName} {locale.Code} {entry.Key}");
                }
            }
        }

        [TestCaseSource(nameof(AllTexts))]
        public void Text_IsTranslatedWithTheSameVariables(
            ResourceTableCollection collection, Locale locale, string key)
        {
            string text = GetText(collection, locale, key);
            Assert.That(text, Is.Not.Null.And.Not.Empty, "Missing translation");

            string original = GetText(collection, LocalizationEditorSettings.ActiveSettings.ProjectLocale, key);
            Assert.That(GetVariables(text), Is.EquivalentTo(GetVariables(original)));
        }

        // The small fonts only have the letters of the texts. If this fails after a text changes,
        // run ArtSource/make_fonts.py again.
        [Test]
        public void Fonts_HaveEveryLetterOfTheTexts()
        {
            const string folder = "Assets/ScrambledNet/View/UI/Fonts/";
            foreach (Locale locale in LocalizationEditorSettings.ActiveSettings.AvailableLocales)
            {
                var fonts = new List<Font> { AssetDatabase.LoadAssetAtPath<Font>(folder + "LiberationSans.ttf") };
                var other = AssetDatabase.LoadAssetAtPath<Font>($"{folder}NotoSans-{locale.Code}.ttf");
                if (other != null)
                    fonts.Add(other);

                List<FontAsset> assets = fonts.Select(FontAsset.CreateFontAsset).ToList();
                string letters = string.Concat(FindCollections()
                    .SelectMany(collection => collection.SharedData.Entries,
                        (collection, entry) => GetText(collection, locale, entry.Key))
                    .Append(locale.LocaleName));
                string missing = string.Concat(letters.Distinct().Where(letter => !char.IsControl(letter)
                    && !assets.Any(asset => asset.TryGetGlyphIndex(letter, out _))));
                assets.ForEach(UnityEngine.Object.DestroyImmediate);
                Assert.That(missing, Is.Empty, locale.Code);
            }
        }

        // A key mistyped in a screen would only appear as an empty text during the game.
        [Test]
        public void Screens_OnlyUseKeysThatExist()
        {
            string folder = "Assets/ScrambledNet/View/UI";
            foreach (string guid in AssetDatabase.FindAssets("t:VisualTreeAsset", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Match match in Regex.Matches(File.ReadAllText(path), "table=\"(\\w+)\" entry=\"([^\"]+)\""))
                {
                    ResourceTableCollection collection = FindCollections()
                        .FirstOrDefault(item => item.TableCollectionName == match.Groups[1].Value);
                    Assert.That(collection, Is.Not.Null, $"{path}: table {match.Groups[1].Value}");
                    Assert.That(collection.SharedData.Entries.Any(entry => entry.Key == match.Groups[2].Value),
                        $"{path}: key {match.Groups[2].Value}");
                }
            }
        }

        // The game looks for the tables in a list of the settings, not in the files. If the editor
        // empties it, every text disappears. Do not save the project then: import the settings again.
        [Test]
        public void EveryTable_IsFoundByTheGame()
        {
            foreach (ResourceTableCollection collection in FindCollections())
                foreach (Locale locale in LocalizationSettings.Instance.AvailableLocales)
                    Assert.That(LocalizationSettings.ResourceDatabase.GetTable(collection.TableCollectionName, locale),
                        Is.Not.Null, $"{collection.TableCollectionName} {locale.Identifier.Code}");
        }

        // From the files: the list kept by the editor may be empty after a compilation error,
        // and then these tests would disappear instead of failing.
        static IEnumerable<ResourceTableCollection> FindCollections()
        {
            return AssetDatabase.FindAssets("t:ResourceTableCollection")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<ResourceTableCollection>);
        }

        static string GetText(ResourceTableCollection collection, Locale locale, string key)
        {
            ResourceTable table = collection.GetTable(locale.Identifier);
            Assert.That(table, Is.Not.Null, "Missing table");
            return table.GetEntry<StringEntry>(key)?.Value;
        }

        // The {clicks} of "{clicks:plural:{} click|{} clicks}".
        static IEnumerable<string> GetVariables(string text)
        {
            return Regex.Matches(text, @"\{(\w+)").Select(match => match.Groups[1].Value).Distinct();
        }
    }
}
