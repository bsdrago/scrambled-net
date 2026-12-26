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
using System.Globalization;
using System.Linq;

namespace ScrambledNet.View
{
    /// <summary>
    /// The names of the countries in one language, from the file made by ArtSource/make_countries.mjs.
    /// </summary>
    public sealed class CountryNames
    {
        readonly Dictionary<string, string> names = new Dictionary<string, string>();
        readonly CompareInfo order;

        public CountryNames(string file, string language)
        {
            string[] lines = file.Split('\n');
            string[] codes = lines[0].TrimEnd('\r').Split('\t');
            string line = Array.Find(lines, text => text.StartsWith(language + "\t"))
                ?? Array.Find(lines, text => text.StartsWith("en\t"));
            string[] words = line.TrimEnd('\r').Split('\t');
            for (int i = 1; i < codes.Length; i++)
                names[codes[i]] = words[i];
            order = GetOrder(language);
        }

        public IEnumerable<string> SortedCodes =>
            names.Keys.OrderBy(code => names[code], Comparer<string>.Create((a, b) => order.Compare(a, b)));

        public bool Contains(string code) => code != null && names.ContainsKey(code);

        // Empty for who hides it, and for a code that this version does not know.
        public string Find(string code) => Contains(code) ? names[code] : "";

        static CompareInfo GetOrder(string language)
        {
            try
            {
                return CultureInfo.GetCultureInfo(language).CompareInfo;
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture.CompareInfo;
            }
        }
    }
}
