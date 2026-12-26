// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using UnityEngine;

namespace ScrambledNet.View
{
    /// <summary>
    /// Where the online ranking lives. The file is not in the repository, and a copy of
    /// the game without it never uses the network.
    /// </summary>
    [Serializable]
    public sealed class RankingService
    {
        const string FileName = "ranking";

        public string project;
        public string key;       // It only identifies the project. The access rules protect the data.
        public string databaseAddress = "https://firestore.googleapis.com";
        public string loginAddress = "https://identitytoolkit.googleapis.com";
        public string tokenAddress = "https://securetoken.googleapis.com";

        public string Documents => $"projects/{project}/databases/(default)/documents";

        // Null means that this copy of the game has no ranking.
        public static RankingService Load()
        {
            var file = Resources.Load<TextAsset>(FileName);
            if (file == null)
                return null;
            var service = JsonUtility.FromJson<RankingService>(file.text);
            return string.IsNullOrEmpty(service.project) || string.IsNullOrEmpty(service.key) ? null : service;
        }
    }
}
