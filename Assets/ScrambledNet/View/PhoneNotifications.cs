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
using System.Threading.Tasks;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
using UnityEngine;
#endif

namespace ScrambledNet.View
{
    /// <summary>
    /// The notifications of the phone. The phone keeps them by itself, without any server.
    /// </summary>
    public static class PhoneNotifications
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const string Channel = "daily";
        const string SmallIcon = "icon_small";     // From the settings of the package.

        public static bool IsSupported => true;

        // Since Android 13 the system asks the player. After two refusals it no longer asks.
        public static async Task<bool> AskPermission()
        {
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending)
                await Awaitable.NextFrameAsync();
            return request.Status == PermissionStatus.Allowed;
        }

        public static void OpenSettings() => AndroidNotificationCenter.OpenNotificationSettings();

        // Replaces the ones that were waiting, and clears the one that was shown.
        public static void Schedule(IEnumerable<DateTime> times, string channelName, string text)
        {
            AndroidNotificationCenter.CancelAllNotifications();
            bool hasChannel = false;
            foreach (DateTime time in times)
            {
                if (!hasChannel)
                {
                    AndroidNotificationCenter.RegisterNotificationChannel(
                        new AndroidNotificationChannel(Channel, channelName, channelName, Importance.Default));
                    hasChannel = true;
                }
                AndroidNotificationCenter.SendNotification(new AndroidNotification(Application.productName, text, time)
                {
                    SmallIcon = SmallIcon, ShouldAutoCancel = true, IntentData = Channel
                }, Channel);
            }
        }

        // Which reminder opened the game. Empty if the player opened it in another way.
        public static string FindOpening()
        {
            AndroidNotificationIntentData data = AndroidNotificationCenter.GetLastNotificationIntent();
            return data == null ? "" : data.Notification.FireTime.Ticks.ToString();
        }
#else
        public static bool IsSupported => false;

        public static Task<bool> AskPermission() => Task.FromResult(false);

        public static void OpenSettings()
        {
        }

        public static void Schedule(IEnumerable<DateTime> times, string channelName, string text)
        {
        }

        public static string FindOpening() => "";
#endif
    }
}
