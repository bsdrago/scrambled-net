// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

namespace ScrambledNet.Server;

/// <summary>
/// A game that a player sent. Nothing here can be trusted, except the time when it arrived,
/// which the storage writes by itself.
/// </summary>
public sealed record Submission(
    string Id, string Player, string? Nickname, DateTime ReceivedAt, string Game,
    int Failures = 0, string? Country = null)
{
    // A player who sends the same board again uses the same id, but at another time.
    public string Key => $"{Id}@{ReceivedAt.Ticks}";
}
