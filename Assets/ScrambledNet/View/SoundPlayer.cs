// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from NetScramble.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using UnityEngine;

namespace ScrambledNet.View
{
    public enum SoundMode { Off, Quiet, Full }

    /// <summary>Plays the sounds of the game. It does not know when: the GameController does.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundPlayer : MonoBehaviour
    {
        const float QuietVolume = 0.3f;

        public AudioClip start;      // A new game begins.
        public AudioClip click;      // The cell cannot turn: it is empty or locked.
        public AudioClip turn;       // A cell turns.
        public AudioClip connect;    // Something new received the signal.
        public AudioClip pop;        // A cell was locked or unlocked.
        public AudioClip win;        // The network is complete.

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
        }

        // It also changes the sounds that are playing now.
        public void SetMode(SoundMode mode)
        {
            source.mute = mode == SoundMode.Off;
            source.volume = mode == SoundMode.Quiet ? QuietVolume : 1f;
        }

        // Does not stop the previous sound: the two are heard together.
        public void Play(AudioClip clip)
        {
            source.PlayOneShot(clip);
        }
    }
}
