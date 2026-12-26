// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using NUnit.Framework;
using ScrambledNet.Core;
using UnityEditor;
using UnityEngine;

namespace ScrambledNet.Tests
{
    public class NicknameFilterTests
    {
        static readonly NicknameFilter Filter = new NicknameFilter(
            AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/ScrambledNet/View/BlockedWords.txt").text);

        [TestCase("fuck")]
        [TestCase("FuCk you")]
        [TestCase("f.u.c.k")]
        [TestCase("f u c k")]
        [TestCase("fuuuuuck")]
        [TestCase("xXfuckXx")]
        [TestCase("sh1t")]
        [TestCase("Cuzão")]
        [TestCase("Caralho2")]
        [TestCase("Puta")]
        [TestCase("Scheiße")]
        [TestCase("ХУЙ")]
        [TestCase("1488")]
        [TestCase("Μαλάκας")]
        [TestCase("死ね")]
        [TestCase("मादरचोद")]
        public void Offensive(string name) => Assert.That(Filter.IsOffensive(name), Is.True);

        [TestCase("")]
        [TestCase(null)]
        [TestCase("Bruno")]
        [TestCase("Jogador 1")]
        [TestCase("Scunthorpe")]
        [TestCase("Niger")]
        [TestCase("Nigeria")]
        [TestCase("Computador")]
        [TestCase("Reputação")]
        [TestCase("Monique")]
        [TestCase("Yoshito")]
        [TestCase("Cassandra")]
        [TestCase("Hancock")]
        [TestCase("Analia")]
        [TestCase("Ana Lisa")]
        [TestCase("Therapist")]
        [TestCase("Nazira")]
        [TestCase("Porras")]
        [TestCase("Cuba")]
        [TestCase("Мария")]
        [TestCase("さくら")]
        [TestCase("हिन्दी")]
        [TestCase("Aaaaaa")]
        [TestCase("12345")]
        public void Innocent(string name) => Assert.That(Filter.IsOffensive(name), Is.False);
    }
}
