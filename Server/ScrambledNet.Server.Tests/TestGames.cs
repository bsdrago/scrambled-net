// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System.Text.Json;
using ScrambledNet.Core;

namespace ScrambledNet.Server.Tests;

/// <summary>
/// Games played by a careful robot that knows the answer, at the pace of a person.
/// </summary>
static class TestGames
{
    public const int Day = 20261226;
    public const long Seed = 123456789012345;
    public static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    static readonly JsonSerializerOptions Options = new() { IncludeFields = true };

    public static SavedGame Play(SkillLevel level = SkillLevel.Novice, long seed = Seed,
        float pause = 0.3f, int wastedClicks = 0, int day = Day)
    {
        var session = new GameSession();
        session.StartDaily(day, level, seed);
        Wait(session, 1f);

        Cell first = session.Board.Cells.First(cell => !cell.IsEmpty);
        Cell second = session.Board.Cells.Last(cell => !cell.IsEmpty);
        for (int i = 0; i < wastedClicks; i++)
        {
            session.TurnCell(i % 2 == 0 ? first : second, 1);
            Wait(session, pause);
        }

        foreach (Cell cell in session.Board.Cells)
        {
            while (!session.IsSolved && GetFinalSide(cell) != session.Solution[cell.X, cell.Y])
            {
                session.TurnCell(cell, 1);
                Wait(session, pause);
            }
        }
        Wait(session, 2f);
        return session.Save();
    }

    public static string ToText(SavedGame game) => JsonSerializer.Serialize(game, Options);

    public static Submission Send(SavedGame game, string player = "ana", string id = "s1",
        DateTime? at = null, string? nickname = "Ana")
    {
        return new Submission(id, player, nickname, at ?? Noon, ToText(game));
    }

    static void Wait(GameSession session, float duration)
    {
        for (float time = 0f; time < duration && !session.IsSolved; time += 0.016f)
            session.Tick(0.016f);
    }

    static Direction GetFinalSide(Cell cell)
    {
        Direction side = cell.Connections;
        for (int i = cell.PendingTurns & 3; i > 0; i--)
            side = side.RotateClockwise();
        return side;
    }
}
