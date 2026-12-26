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

namespace ScrambledNet.Tests
{
    public class NicknameTests
    {
        [TestCase("Bruno", "Bruno")]
        [TestCase("  Zé   da  Rede ", "Zé da Rede")]
        [TestCase("हिन्दी", "हिन्दी")]
        [TestCase("さくら-7_x.", "さくら-7_x.")]
        [TestCase("<b>A\"\n\u202E", "bA")]
        [TestCase("abcdefghijklmnopqrst", "abcdefghijklmnop")]
        [TestCase("abcdefghijklmno pq", "abcdefghijklmno")]
        [TestCase("\"\"", "")]
        [TestCase(null, "")]
        public void Clean(string name, string expected)
        {
            Assert.That(Nickname.Clean(name), Is.EqualTo(expected));
            Assert.That(Nickname.Clean(expected), Is.EqualTo(expected));
        }
    }
}
