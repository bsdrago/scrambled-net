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
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Localization;
using Unity.Localization.Editor;

namespace ScrambledNet.Tests
{
    /// <summary>Checks the tables of every language, so a new one cannot be left incomplete.</summary>
    public class TranslationTests
    {
        static IEnumerable<TestCaseData> AllTexts()
        {
            foreach (ResourceTableCollection collection in LocalizationEditorSettings.GetCollections())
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
