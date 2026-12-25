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
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace ScrambledNet.Editor
{
    /// <summary>
    /// Records the Game view to Videos/date-lesson-name.mp4, which git ignores.
    /// The recording must survive while Play mode runs, so its static state is kept.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class VideoRecorder
    {
        const string StartMenu = "Scrambled Net/Start Video";
        const string StopMenu = "Scrambled Net/Stop Video";

        static RecorderController controller;
        static string currentFile;

        public static bool IsRecording => controller != null && controller.IsRecording();

        [MenuItem(StartMenu)]
        static void StartFromMenu() => StartVideo("Gameplay");

        [MenuItem(StartMenu, true)]
        static bool CanStart() => Application.isPlaying && !IsRecording;

        [MenuItem(StopMenu)]
        static void StopFromMenu() => StopVideo();

        [MenuItem(StopMenu, true)]
        static bool CanStop() => IsRecording;

        /// <summary>Example: "Aula04-Rotate" creates 2026-12-24-Aula04-Rotate.mp4.</summary>
        public static string StartVideo(string name)
        {
            if (!Application.isPlaying)
                throw new InvalidOperationException("Enter Play mode before recording.");
            if (IsRecording)
                StopVideo();

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Videos"));
            Directory.CreateDirectory(folder);
            currentFile = Path.Combine(folder, $"{DateTime.Now:yyyy-MM-dd}-{name}");

            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Video";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            // As the Game view: lying down, or standing up like a phone.
            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
            movie.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = (int)width / 2 * 2,       // The encoder needs even numbers.
                OutputHeight = (int)height / 2 * 2
            };
            movie.CaptureAudio = true;
            movie.OutputFile = currentFile; // The Recorder adds ".mp4".

            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = 60f; // Constant: a slow computer does not slow the video.

            controller = new RecorderController(settings);
            controller.PrepareRecording();
            controller.StartRecording();
            return currentFile + ".mp4";
        }

        public static string StopVideo()
        {
            if (controller == null)
                return null;

            controller.StopRecording();
            controller = null;
            return currentFile + ".mp4";
        }
    }
}
