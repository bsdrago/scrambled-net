// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ScrambledNet.Core
{
    /// <summary>
    /// Finds offensive nicknames with a list of words. The game warns the player with it, and the
    /// server uses the same list, because a changed game could skip the warning.
    /// No list is complete: the reports of the players are for the rest.
    /// </summary>
    public sealed class NicknameFilter
    {
        const string Accented = "àáâãäåąăāçćčďèéêëęěēìíîïīıłñńňòóôõöőøōřśšşșťțţùúûüűůūýÿźżžάέήίόύώ";
        const string Plain = "aaaaaaaaacccdeeeeeeeiiiiiilnnnoooooooorssssttt" + "uuuuuuuyyzzzαεηιουω";
        const string Digits = "013457";
        const string Letters = "oieast";

        readonly HashSet<string> wholeWords = new HashSet<string>();
        readonly List<string> parts = new List<string>();

        // One word in each line. *word* is also found inside other words, and # begins a comment.
        public NicknameFilter(string list)
        {
            foreach (string line in list.Split('\n'))
            {
                string word = line.Trim();
                if (word == "" || word[0] == '#')
                    continue;
                if (word[0] == '*')
                    parts.Add(Simplify(word.Trim('*')));
                else
                    wholeWords.Add(Simplify(word));
            }
        }

        public bool IsOffensive(string nickname)
        {
            string simple = Simplify(nickname ?? "");
            return IsBlocked(simple) || IsBlocked(ReadDigits(simple));
        }

        bool IsBlocked(string name)
        {
            return HasWord(name) || HasWord(ShortenRuns(name, 2)) || HasWord(ShortenRuns(name, 1));
        }

        // The joined name finds the words written with spaces or dots between the letters.
        bool HasWord(string name)
        {
            string[] words = name.Split(new[] { ' ', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries);
            string joined = string.Concat(words);
            return wholeWords.Contains(joined) || words.Any(wholeWords.Contains)
                || parts.Any(part => joined.Contains(part));
        }

        static string Simplify(string text)
        {
            var simple = new StringBuilder();
            foreach (char letter in text.ToLowerInvariant())
            {
                int index = Accented.IndexOf(letter);
                simple.Append(letter == 'ß' ? "ss" : (index < 0 ? letter : Plain[index]).ToString());
            }
            return simple.ToString();
        }

        static string ReadDigits(string text)
        {
            return string.Concat(text.Select(letter =>
                Digits.IndexOf(letter) is var index && index >= 0 ? Letters[index] : letter));
        }

        // Only the runs of three or more, which no language needs: "Niger" is a country.
        static string ShortenRuns(string text, int length)
        {
            var result = new StringBuilder();
            for (int start = 0, end; start < text.Length; start = end)
            {
                for (end = start; end < text.Length && text[end] == text[start]; end++)
                {
                }
                result.Append(text[start], end - start >= 3 ? length : end - start);
            }
            return result.ToString();
        }
    }
}
