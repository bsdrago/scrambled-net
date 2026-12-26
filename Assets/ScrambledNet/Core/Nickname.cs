// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Globalization;
using System.Text;

namespace ScrambledNet.Core
{
    /// <summary>
    /// The name of a player in the ranking. The game and the server clean it in the same way,
    /// so the player sees the name that the others will see.
    /// </summary>
    public static class Nickname
    {
        public const int Length = 16;

        // Empty means no name.
        public static string Clean(string name)
        {
            var clean = new StringBuilder();
            foreach (char letter in name ?? "")
            {
                bool isSpace = letter == ' ';
                if (isSpace ? clean.Length > 0 && clean[^1] != ' ' : IsAllowed(letter))
                    clean.Append(letter);
            }
            if (clean.Length > Length)
                clean.Length = Length;
            return clean.ToString().Trim();
        }

        // The marks are part of the letters in languages like Hindi.
        static bool IsAllowed(char letter)
        {
            return char.IsLetterOrDigit(letter) || letter is '-' or '_' or '.'
                || char.GetUnicodeCategory(letter) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
        }
    }
}
