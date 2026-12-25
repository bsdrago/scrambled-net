// Scrambled Net - Unity port
// Copyright (C) 2007-2010 Ian Cameron Smith
// Copyright (C) 2014 Michael Mueller
// Copyright (C) 2026 Bruno Drago
//
// Ported to C# and modified in 2026-12 from Cell.java:
// https://github.com/SilentServices/Scrambled-Net
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Collections.Generic;
using ScrambledNet.Core;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>
    /// Draws the pulses over the cables. Uncheck this component to play without them.
    /// </summary>
    public sealed class SignalView : MonoBehaviour
    {
        const float StepTime = 0.3f;

        // The part of the step in which the pulse becomes a glow, near a device.
        const float GlowStart = 0.3f;

        // Pulses run over the cables (1) and behind the devices (4 to 8). The glow is in front.
        const int PulseOrder = 2;
        const int GlowOrder = 9;

        // Sparks that the data leaves behind.
        const float SparkInterval = 0.05f;
        const float SparkSpeed = 0.35f;     // In cells per second, like the other measures.
        const float SparkSpread = 0.05f;

        [SerializeField] SpriteRenderer pulsePrefab;
        [SerializeField] ParticleSystem sparks;

        // Pulses are never destroyed: the ones left over are hidden and used again.
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        int usedCount;

        BoardView boardView;
        Board board;
        SignalFlow flow;
        float stepProgress;
        Theme theme;
        float sparkTimer;
        bool isSparkFrame;

        public void SetTheme(Theme newTheme)
        {
            theme = newTheme;
            sparks.Clear();
        }

        public void Build(BoardView newBoardView)
        {
            boardView = newBoardView;
            board = boardView.Board;
            flow = new SignalFlow(board);
            stepProgress = 0f;
            sparks.Clear();
        }

        public void Clear(Cell cell)
        {
            flow.Clear(cell);
        }

        public void Render(float deltaTime)
        {
            if (!enabled)
                return;

            stepProgress += deltaTime / StepTime;
            while (stepProgress >= 1f)
            {
                stepProgress -= 1f;
                flow.Step();
            }

            sparkTimer += deltaTime;
            isSparkFrame = sparkTimer >= SparkInterval;
            if (isSparkFrame)
                sparkTimer %= SparkInterval;

            usedCount = 0;
            foreach (Cell cell in board.Cells)
            {
                // The pulses would give away the cables of a blind cell.
                if (!cell.IsBlind && !cell.IsTurning)
                    DrawCell(cell);
            }
            for (int i = usedCount; i < pool.Count; i++)
                pool[i].enabled = false;
        }

        void OnDisable()
        {
            foreach (SpriteRenderer pulse in pool)
            {
                if (pulse != null)
                    pulse.enabled = false;
            }
            if (sparks != null)
                sparks.Clear();
        }

        void DrawCell(Cell cell)
        {
            Direction incoming = flow.GetIncoming(cell);
            Direction outgoing = flow.GetOutgoing(cell);
            if (incoming == Direction.None && outgoing == Direction.None)
                return;

            Vector3 center = boardView.GridToWorld(cell.X, cell.Y);
            bool isGlowing = false;
            foreach (Direction side in Board.Sides)
            {
                // Data that arrives at a terminal: a pulse and then a glow.
                if (incoming.Has(side))
                {
                    if (cell.IsTerminal && stepProgress > GlowStart)
                        isGlowing = cell.IsConnected;
                    else
                        DrawPulse(cell, center, side, 1f - stepProgress);
                }

                // Data that leaves the server: a glow and then a pulse.
                if (outgoing.Has(side))
                {
                    isGlowing |= cell.IsServer;
                    DrawPulse(cell, center, side, stepProgress);
                }
            }
            if (isGlowing)
                DrawGlow(center, cell.IsServer ? stepProgress : (stepProgress - GlowStart) / (1f - GlowStart));
        }

        // The distance goes from 0, at the center, to 1, at the border.
        void DrawPulse(Cell cell, Vector3 center, Direction side, float distance)
        {
            Vector3 position = center + GetOffset(side) * (distance * 0.5f);
            TileLayer[] layers = cell.IsConnected ? theme.Sprites.pulse : theme.Sprites.pulseGrey;
            for (int i = 0; i < layers.Length; i++)
            {
                SpriteRenderer pulse = TakePulse();
                pulse.sprite = layers[i].sprite;
                pulse.color = theme.GetColor(layers[i].part);
                pulse.sortingOrder = PulseOrder + i;
                pulse.transform.localPosition = position;
                pulse.transform.localScale = Vector3.one;
            }
            if (isSparkFrame && cell.IsConnected)
                EmitSpark(position);
        }

        // The size, the life and the fading are in the ParticleSystem, in the Inspector.
        void EmitSpark(Vector3 position)
        {
            var spark = new ParticleSystem.EmitParams
            {
                position = position + (Vector3)(Random.insideUnitCircle * SparkSpread),
                velocity = Random.insideUnitCircle * SparkSpeed,
                startColor = theme.spark
            };
            sparks.Emit(spark, 1);
        }

        // Grows while it disappears.
        void DrawGlow(Vector3 center, float progress)
        {
            SpriteRenderer glow = TakePulse();
            glow.sprite = theme.Sprites.glow;
            glow.sortingOrder = GlowOrder;
            Color color = theme.glow;
            color.a *= 1f - progress;
            glow.color = color;
            glow.transform.localPosition = center;
            glow.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.2f, progress);
        }

        SpriteRenderer TakePulse()
        {
            if (usedCount == pool.Count)
                pool.Add(Instantiate(pulsePrefab, transform));

            SpriteRenderer pulse = pool[usedCount++];
            pulse.enabled = true;
            return pulse;
        }

        static Vector3 GetOffset(Direction side)
        {
            switch (side)
            {
                case Direction.Up: return Vector3.up;
                case Direction.Right: return Vector3.right;
                case Direction.Down: return Vector3.down;
                default: return Vector3.left;
            }
        }
    }
}
