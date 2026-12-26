// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

namespace ScrambledNet.Server;

public enum Refusal
{
    None, BadPlayer, TooLarge, Unreadable, WrongDay, WrongBoard, ImpossibleMoves, NotSolved,
    TooFast, LongerThanTheDay, NotTheFirst, FailedTooOften
}
