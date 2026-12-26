// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using ScrambledNet.Core;

namespace ScrambledNet.Server;

/// <summary>
/// A game that was played again and accepted. The clicks and the time are the ones of the server.
/// </summary>
public sealed record Result(
    int Day, SkillLevel Level, string Player, string? Nickname, int Clicks, float Time, string SubmissionKey,
    string? Country = null);
