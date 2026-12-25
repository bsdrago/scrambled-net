// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using UnityEngine;
using UnityEngine.UIElements;
using Application = UnityEngine.Device.Application;
using Screen = UnityEngine.Device.Screen;

namespace ScrambledNet.View
{
    /// <summary>
    /// Tells the style sheets that the screen is a phone, where the menus fill it and the buttons
    /// are made for fingers. Tablets and computers have room to spare and keep the common layout.
    /// </summary>
    public static class PhoneLayout
    {
        const string PhoneClass = "phone";
        const string LyingClass = "phone-lying";
        const float SmallestTabletSide = 600f;      // In units of 1/160 of an inch, as Android does.
        const float BarMargin = 16f;                // The same margins of the style sheets.
        const float CommonMargin = 12f;
        const float PhoneMargin = 16f;

        // UnityEngine.Device also answers for the phones of the Device Simulator.
        public static bool IsPhone
        {
            get
            {
                if (!Application.isMobilePlatform)
                    return false;
                float side = Mathf.Min(Screen.width, Screen.height);
                return Screen.dpi <= 0f || side * 160f / Screen.dpi < SmallestTabletSide;
            }
        }

        // The part of the width that the camera takes from a phone lying down. The board stays
        // in the middle, so it gives up the same on both sides.
        public static float SideShare
        {
            get
            {
                Rect safe = Screen.safeArea;
                return Mathf.Clamp(Mathf.Max(safe.xMin, Screen.width - safe.xMax) / Screen.width, 0f, 0.25f);
            }
        }

        // The safe area is the part of the glass without holes and round corners, in pixels.
        // UI Toolkit has no component for it: the SafeArea of Unity works only with uGUI.
        public static void Apply(VisualElement root, bool isPhone, Rect safeArea)
        {
            // The class goes on the top, so that it also reaches the status bar and the lists.
            VisualElement top = root.panel.visualTree;
            top.EnableInClassList(PhoneClass, isPhone);
            top.EnableInClassList(LyingClass, isPhone && Screen.width > Screen.height);

            // Pixels start at the bottom of the glass, and the panel measures from the top.
            float scale = top.layout.width / Screen.width;
            float left = safeArea.xMin * scale;
            float right = (Screen.width - safeArea.xMax) * scale;
            float above = (Screen.height - safeArea.yMax) * scale;
            float below = safeArea.yMin * scale;

            // The bar grows: its color goes behind the camera, and its texts stay below it.
            top.Query(null, "status-bar").ForEach(bar =>
            {
                bar.style.paddingTop = above;
                bar.style.paddingLeft = BarMargin + left;
                bar.style.paddingRight = BarMargin + right;
            });

            float margin = isPhone ? PhoneMargin : CommonMargin;
            top.Query(null, "screen").ForEach(screen =>
            {
                screen.style.marginTop = above;     // It starts where the bar ends.
                screen.style.paddingLeft = margin + left;
                screen.style.paddingRight = margin + right;
                screen.style.paddingBottom = margin + below;
            });
        }
    }
}
