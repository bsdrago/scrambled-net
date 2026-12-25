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
    /// <summary>The rotation lock of phones. While locked, the screen stays as it was.</summary>
    public static class ScreenRotation
    {
        // Browsers do not let the page decide. The editor shows the option, but nothing turns there.
        public static bool IsSupported =>
            Application.platform == RuntimePlatform.Android
            || Application.platform == RuntimePlatform.IPhonePlayer
            || Application.isEditor;

        public static void SetLocked(bool isLocked)
        {
            if (!IsSupported)
                return;

            // Reading gives the present side, and writing it back holds the screen there.
            Screen.orientation = isLocked ? Screen.orientation : ScreenOrientation.AutoRotation;
        }
    }
}
