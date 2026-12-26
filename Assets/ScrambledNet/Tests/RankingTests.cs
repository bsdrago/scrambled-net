// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using NUnit.Framework;
using ScrambledNet.Core;
using ScrambledNet.View;

namespace ScrambledNet.Tests
{
    public class RankingTests
    {
        static SavedGame CreateGame()
        {
            var session = new GameSession();
            session.StartDaily(20261225, SkillLevel.Normal, 77);
            return session.Save();
        }

        [Test]
        public void Commit_HasOnlyWhatThePlayerGave()
        {
            var profile = new RankingProfile { player = "ana" };
            string text = RankingClient.CreateCommit("d", profile, CreateGame());
            StringAssert.Contains("\"d/queue/ana-20261225-1\"", text);
            StringAssert.Contains("\"exists\":false", text);
            StringAssert.DoesNotContain("nickname", text);
            StringAssert.DoesNotContain("country", text);
        }

        [Test]
        public void Commit_KeepsStrangeNames()
        {
            var profile = new RankingProfile { player = "ana", nickname = "A\"\\ さ", country = "BR" };
            string text = RankingClient.CreateCommit("d", profile, CreateGame());
            StringAssert.Contains("\"nickname\":{\"stringValue\":\"A\\\"\\\\ さ\"}", text);
            StringAssert.Contains("\"country\":{\"stringValue\":\"BR\"}", text);
        }

        [TestCase("{\"fields\":{\"seed\":{\"integerValue\":\"-9007199254740993\"}}}", -9007199254740993L)]
        [TestCase("{\"fields\":{}}", null)]
        [TestCase("<html>", null)]
        [TestCase("", null)]
        public void Seed_ComesFromTheDocument(string text, long? expected)
        {
            Assert.That(RankingClient.ParseSeed(text), Is.EqualTo(expected));
        }

        [Test]
        public void Leaderboard_WithoutData_IsNull()
        {
            Assert.That(RankingClient.ParseLeaderboard("{\"fields\":{}}"), Is.Null);
            Assert.That(RankingClient.ParseLeaderboard("<html>"), Is.Null);
        }

        [Test]
        public void Number_IsAlwaysTheSame()
        {
            Assert.That(RankingProfile.GetNumber("ana"), Is.EqualTo(RankingProfile.GetNumber("ana")));
            Assert.That(RankingProfile.GetNumber("ana"), Is.Not.EqualTo(RankingProfile.GetNumber("bia")));
            for (int i = 0; i < 500; i++)
                Assert.That(RankingProfile.GetNumber("p" + i), Is.InRange(1000, 9999));
        }

        [Test]
        public void Profile_IsRepaired()
        {
            var profile = new RankingProfile
            {
                choice = (RankingChoice)9, nickname = "  abcdefghijklmnopqrstu ", country = "br", player = null
            };
            profile.Repair();
            Assert.That(profile.choice, Is.EqualTo(RankingChoice.NotAsked));
            Assert.That(profile.nickname, Is.EqualTo("abcdefghijklmnop"));
            Assert.That(profile.country, Is.Empty);
            Assert.That(profile.HasLogin, Is.False);
        }

        [Test]
        public void OnlyBoardsOfTheServer_CanEnter()
        {
            Assert.That(DailyChallenge.HasTrueBoard(CreateGame(), 77), Is.True);
            Assert.That(DailyChallenge.HasTrueBoard(CreateGame(), DailyChallenge.GetOfflineSeed(20261225)), Is.False);
        }
    }
}
