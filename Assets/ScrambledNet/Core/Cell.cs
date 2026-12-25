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

using System;

namespace ScrambledNet.Core
{
    /// <summary>One cell of the board: its cables, its state and the turn in progress.</summary>
    public sealed class Cell
    {
        public const float DefaultTurnDuration = 0.25f;

        int pendingTurns;      // Positive: clockwise. Negative: counterclockwise.
        float elapsed;
        float turnDuration = DefaultTurnDuration;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public Direction Connections { get; set; }
        public bool IsServer { get; set; }
        public bool IsConnected { get; set; }
        public bool IsLocked { get; set; }
        public bool IsBlind { get; set; }

        public bool IsEmpty => Connections == Direction.None;
        public bool IsTerminal => !IsServer && Connections.CountConnections() == 1;
        public bool IsTurning => pendingTurns != 0;
        public int PendingTurns => pendingTurns;

        // Current angle in degrees, clockwise, for drawing.
        public float Angle => IsTurning
            ? Math.Sign(pendingTurns) * 90f * elapsed / turnDuration
            : 0f;

        // A turning cell is not connected to anyone.
        public bool HasConnection(Direction side)
        {
            return !IsTurning && Connections.Has(side);
        }

        public void Turn(int quarterTurns, float duration = DefaultTurnDuration)
        {
            // A turn in progress keeps its own speed.
            if (!IsTurning)
            {
                elapsed = 0f;
                turnDuration = duration;
            }
            pendingTurns += quarterTurns;
        }

        // Advances the animation. Returns true when it completes a quarter turn.
        public bool Tick(float deltaTime)
        {
            if (!IsTurning)
                return false;

            elapsed += deltaTime;
            if (elapsed < turnDuration)
                return false;

            if (pendingTurns > 0)
            {
                Connections = Connections.RotateClockwise();
                pendingTurns--;
            }
            else
            {
                Connections = Connections.RotateCounterclockwise();
                pendingTurns++;
            }

            // Keep the spare time for the next turn in the queue.
            elapsed = IsTurning ? elapsed - turnDuration : 0f;
            return true;
        }
    }
}
