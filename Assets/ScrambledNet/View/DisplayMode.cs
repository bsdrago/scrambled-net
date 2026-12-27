// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>Full screen or window. Only the computer versions let the player choose.</summary>
    public static class DisplayMode
    {
        // The editor shows the options, but they only work in the built game.
        public static bool IsSupported =>
            Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.LinuxPlayer
            || Application.isEditor;

        // Two thirds of the monitor: clearly a window, and still comfortable to play.
        public static void UseWindow()
        {
            DisplayInfo monitor = Screen.mainWindowDisplayInfo;
            Screen.SetResolution(monitor.width * 2 / 3, monitor.height * 2 / 3, FullScreenMode.Windowed);
        }

        public static void UseFullScreen()
        {
            DisplayInfo monitor = Screen.mainWindowDisplayInfo;
            Screen.SetResolution(monitor.width, monitor.height, FullScreenMode.FullScreenWindow);
        }
    }
}
