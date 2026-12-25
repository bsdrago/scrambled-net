// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Collections;
using ScrambledNet.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ScrambledNet.Opening
{
    /// <summary>
    /// The first scene: the name of the publisher is a scrambled network, and four turns connect it.
    /// The XUTI.NET name and logo belong to their owners. If you build your own version of the game,
    /// delete this folder: nothing else depends on it.
    /// </summary>
    public sealed class Opening : MonoBehaviour
    {
        [Serializable]
        struct Tile
        {
            public Transform transform;
            public SpriteRenderer live;
            public SpriteRenderer dead;

            public void SetLive(bool isLive)
            {
                live.enabled = isLive;
                dead.enabled = !isLive;
            }
        }

        const string NextScene = "Game";
        const float FirstWait = 0.5f;
        const float TurnTime = 0.22f;
        const float TurnWait = 0.16f;
        const float PulseTime = 0.8f;
        const float CaptionTime = 0.3f;
        const float LastWait = 1.2f;
        const float LogoWidth = 6.8f;       // In cells, with a small margin.
        const float SmallestHeight = 5.2f;  // So that the logo does not fill a wide screen.

        [SerializeField] Camera sceneCamera;
        [SerializeField] SoundPlayer sounds;
        [SerializeField] Tile[] tiles;               // From the server to the terminal.
        [SerializeField] Transform pulse;
        [SerializeField] Vector2[] pulsePath;
        [SerializeField] SpriteRenderer screen;
        [SerializeField] Color liveScreenColor;
        [SerializeField] SpriteRenderer screenBars;
        [SerializeField] SpriteRenderer caption;

        AsyncOperation loading;

        void Start()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = GameController.PhoneFrameRate;
            sounds.SetMode(SaveStore.ReadSettings().soundMode);
            FitCamera();

            loading = SceneManager.LoadSceneAsync(NextScene);
            loading.allowSceneActivation = false;
            StartCoroutine(Play());
        }

        void Update()
        {
            FitCamera();
            if (IsSkipped())
                loading.allowSceneActivation = true;
        }

        // On the release, so that the same touch does not also press something in the game.
        static bool IsSkipped()
        {
            return Pointer.current is { } pointer && pointer.press.wasReleasedThisFrame
                || Keyboard.current is { } keyboard && keyboard.anyKey.wasReleasedThisFrame;
        }

        void FitCamera()
        {
            sceneCamera.orthographicSize = Mathf.Max(SmallestHeight, LogoWidth / sceneCamera.aspect) / 2f;
        }

        IEnumerator Play()
        {
            yield return new WaitForSeconds(FirstWait);
            for (int i = 1; i < tiles.Length - 1; i++)
            {
                yield return Turn(tiles[i].transform);
                tiles[i].SetLive(true);
                sounds.Play(sounds.connect);
                yield return new WaitForSeconds(TurnWait);
            }
            tiles[^1].SetLive(true);

            yield return SendPulse();
            screen.color = liveScreenColor;
            screenBars.enabled = true;
            sounds.Play(sounds.win);

            Color color = caption.color;
            yield return Animate(CaptionTime, t =>
            {
                color.a = t;
                caption.color = color;
            });
            yield return new WaitForSeconds(LastWait);
            loading.allowSceneActivation = true;
        }

        IEnumerator Turn(Transform tile)
        {
            sounds.Play(sounds.turn);
            tile.localPosition += Vector3.back;     // Over the tiles beside it.
            Quaternion start = tile.localRotation;
            yield return Animate(TurnTime,
                t => tile.localRotation = Quaternion.Slerp(start, Quaternion.identity, Mathf.SmoothStep(0f, 1f, t)));
        }

        IEnumerator SendPulse()
        {
            float length = 0f;
            for (int i = 1; i < pulsePath.Length; i++)
                length += Vector2.Distance(pulsePath[i - 1], pulsePath[i]);

            pulse.gameObject.SetActive(true);
            yield return Animate(PulseTime, t => pulse.localPosition = GetPointAt(t * length));
            pulse.gameObject.SetActive(false);
        }

        Vector2 GetPointAt(float distance)
        {
            for (int i = 1; i < pulsePath.Length; i++)
            {
                float part = Vector2.Distance(pulsePath[i - 1], pulsePath[i]);
                if (distance <= part)
                    return Vector2.Lerp(pulsePath[i - 1], pulsePath[i], part > 0f ? distance / part : 1f);
                distance -= part;
            }
            return pulsePath[^1];
        }

        // Calls the step with values from 0 to 1, and always ends with 1.
        static IEnumerator Animate(float duration, Action<float> step)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                step(time / duration);
                yield return null;
            }
            step(1f);
        }
    }
}
