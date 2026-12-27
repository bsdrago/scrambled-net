// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace ScrambledNet.Editor
{
    /// <summary>Builds each version of the game into the Builds folder.</summary>
    public static class GameBuilder
    {
        [MenuItem("Scrambled Net/Build/Android")]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Android/ScrambledNet.apk");
        }

        /// <summary>
        /// Builds the signed bundle that Google Play asks for. Choose the key and type its
        /// passwords in Player Settings > Publishing Settings first: Unity never saves them.
        /// </summary>
        [MenuItem("Scrambled Net/Build/Android for Google Play")]
        public static void BuildAndroidForGooglePlay()
        {
            if (!PlayerSettings.Android.useCustomKeystore
                || string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)
                || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                throw new Exception("Choose the signing key and type its passwords in Player Settings first.");

            EditorUserBuildSettings.buildAppBundle = true;
            try
            {
                Build(BuildTarget.Android, $"Builds/Android/ScrambledNet-{PlayerSettings.bundleVersion}.aab");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = false;
            }
        }

        [MenuItem("Scrambled Net/Build/Linux")]
        public static void BuildLinux()
        {
            Build(BuildTarget.StandaloneLinux64, "Builds/Linux/ScrambledNet.x86_64");
        }

        [MenuItem("Scrambled Net/Build/Web")]
        public static void BuildWeb()
        {
            Build(BuildTarget.WebGL, "Builds/Web");
        }

        [MenuItem("Scrambled Net/Build/Windows")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ScrambledNet.exe");
        }

        static void Build(BuildTarget target, string path)
        {
            // The notifications package adds its permissions with a class that only exists when the
            // editor scripts were compiled for Android. Without it the reminders fail in silence.
            if (target == BuildTarget.Android &&
                Type.GetType("Unity.Notifications.AndroidNotificationPostProcessor, Unity.Notifications") == null)
                throw new Exception("Switch the active platform to Android and recompile the scripts before building.");

            var options = new BuildPlayerOptions
            {
                // The opening scene may have been deleted: see README.md.
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes)
                    .Where(File.Exists).ToArray(),
                locationPathName = path,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target)
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result != BuildResult.Succeeded)
                throw new Exception($"The {target} build failed with {summary.totalErrors} errors.");

            UnityEngine.Debug.Log($"{target} build ready in {summary.totalTime.TotalSeconds:0} s: {path}");
        }
    }
}
