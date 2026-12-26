// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Linq;
using NUnit.Framework;
using ScrambledNet.View;
using Unity.Localization;
using UnityEditor;
using UnityEngine;

namespace ScrambledNet.Tests
{
    public class CountryNamesTests
    {
        static string File =>
            AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/ScrambledNet/View/Countries.txt").text;

        [Test]
        public void EveryLanguage_NamesEveryCountry()
        {
            string[] lines = File.Trim('\n').Split('\n');
            foreach (Locale locale in LocalizationSettings.Instance.AvailableLocales)
            {
                string line = lines.Single(text => text.StartsWith(locale.Identifier.Code + "\t"));
                string[] names = line.TrimEnd('\r').Split('\t');
                Assert.That(names.Length, Is.EqualTo(lines[0].Split('\t').Length), locale.Identifier.Code);
                Assert.That(names, Has.None.Empty);
            }
        }

        [TestCase("pt", "BR", "Brasil")]
        [TestCase("ja", "BR", "ブラジル")]
        [TestCase("pt", "US", "Estados Unidos")]
        [TestCase("xx", "BR", "Brazil")]
        [TestCase("pt", "QQ", "")]
        [TestCase("pt", null, "")]
        public void Find(string language, string code, string expected)
        {
            Assert.That(new CountryNames(File, language).Find(code), Is.EqualTo(expected));
        }

        [Test]
        public void Order_FollowsTheLanguage()
        {
            string[] codes = new CountryNames(File, "pt").SortedCodes.ToArray();
            Assert.That(codes[0], Is.EqualTo("AF"));

            // África do Sul comes with the letter A, and not after Z.
            Assert.That(System.Array.IndexOf(codes, "ZA"), Is.LessThan(System.Array.IndexOf(codes, "BR")));
        }

        [TestCase("Bruno", true)]
        [TestCase("Мария", true)]
        [TestCase("王小明", true)]
        [TestCase("שלום", true)]
        [TestCase("محمد", false)]
        [TestCase("", false)]
        public void NameThatCannotBeDrawn_IsNotShown(string name, bool expected)
        {
            Assert.That(RankingScreens.CanShow(name), Is.EqualTo(expected));
        }
    }
}
