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
/// A player says that the name of another one, in this leaderboard, is offensive.
/// </summary>
public sealed record Report(string Id, string Player, int Day, SkillLevel Level);

/// <summary>
/// A name that waits for a decision. A person decides, and never the number of reports, because
/// a group could agree to hide somebody. To hide the names of this player, that person changes
/// Hide to true in the database, and the next visit does the rest.
/// </summary>
public sealed record Review(string Player, string Nickname, int Reports, bool Hide = false, bool IsHidden = false);
