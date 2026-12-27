// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.IO;
using UnityEditor.Android;
using UnityEditor.Build;

namespace ScrambledNet.Editor
{
    /// <summary>
    /// Lets the reminders arrive while the phone saves battery. The notifications package uses an
    /// alarm that Android holds back until the saving ends. This one passes, may also be a little
    /// late, and needs no permission.
    /// </summary>
    public sealed class ReminderAlarmPatch : IPostGenerateGradleAndroidProject
    {
        const string FileName = "UnityNotificationManager.java";
        const string HeldAlarm = "alarmManager.set(AlarmManager.RTC_WAKEUP, fireTime, broadcast);";
        const string AllowedAlarm = "alarmManager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, fireTime, broadcast);";

        public int callbackOrder => 0;

        // Changes only the copy in the generated project, never the package.
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string[] files = Directory.GetFiles(path, FileName, SearchOption.AllDirectories);
            if (files.Length != 1)
                throw new BuildFailedException($"Expected one {FileName} in {path}, found {files.Length}.");

            string code = File.ReadAllText(files[0]);
            if (code.Contains(AllowedAlarm))
                return;     // A build that reuses the files of the last one.
            if (!code.Contains(HeldAlarm))
                throw new BuildFailedException(
                    $"{FileName} changed with the notifications package: review {nameof(ReminderAlarmPatch)}.");
            File.WriteAllText(files[0], code.Replace(HeldAlarm, AllowedAlarm));
        }
    }
}
