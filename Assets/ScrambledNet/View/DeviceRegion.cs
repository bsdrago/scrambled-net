// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Globalization;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace ScrambledNet.View
{
    /// <summary>
    /// The country in the settings of the device. It is only a suggestion, and does not use
    /// the location. Empty when the system does not say.
    /// </summary>
    public static class DeviceRegion
    {
        public static string Find()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var locales = new AndroidJavaClass("java.util.Locale");
            using var locale = locales.CallStatic<AndroidJavaObject>("getDefault");
            return locale.Call<string>("getCountry");
#else
            try
            {
                return RegionInfo.CurrentRegion.TwoLetterISORegionName;
            }
            catch (ArgumentException)
            {
                return "";     // The system has a language without a country.
            }
#endif
        }
    }
}
