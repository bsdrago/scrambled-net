// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System.Collections.Generic;
using ScrambledNet.Core;
using ScrambledNet.View;
using UnityEngine;

namespace ScrambledNet.Showcase
{
    /// <summary>
    /// Shows the same board in every theme, side by side, without Play. It is not in the build.
    /// It uses the themes of the game, so a change in one of them appears here too.
    /// </summary>
    [ExecuteAlways]
    public sealed class ThemeShowcase : MonoBehaviour
    {
        const int BoardWidth = 5;
        const int BoardHeight = 4;
        const int Seed = 7;
        const float Gap = 1f;
        const float NameHeight = 0.9f;

        [SerializeField] Theme[] themes;
        [SerializeField] CellView cellPrefab;
        [SerializeField] Sprite white;
        [SerializeField] Font font;
        [SerializeField] int columns = 5;

        readonly List<(CellView view, Cell cell, Theme theme)> cells =
            new List<(CellView view, Cell cell, Theme theme)>();
        Transform content;

        void OnEnable()
        {
            Build();
        }

        void OnDisable()
        {
            if (content != null)
                DestroyImmediate(content.gameObject);
            cells.Clear();
        }

        // In the editor it only runs when something changes, which is enough.
        void Update()
        {
            foreach ((CellView view, Cell cell, Theme theme) in cells)
                view.Render(cell, theme, false);
        }

        // The samples are never saved in the scene, or they would become old.
        void Build()
        {
            content = new GameObject("Samples") { hideFlags = HideFlags.DontSave }.transform;
            content.SetParent(transform, false);

            Board board = CreateBoard();
            for (int i = 0; i < themes.Length; i++)
            {
                var sample = new GameObject(themes[i].Id).transform;
                sample.SetParent(content, false);
                sample.localPosition = new Vector3(
                    i % columns * (BoardWidth + Gap), -(i / columns) * (BoardHeight + Gap + NameHeight));
                AddSample(sample, board, themes[i]);
            }
            Update();
        }

        // A network almost ready: with and without signal, and with a locked cell.
        static Board CreateBoard()
        {
            var board = new Board(BoardWidth, BoardHeight, false);
            new BoardGenerator(new System.Random(Seed)).Generate(board, LevelRules.For(SkillLevel.Normal));
            Cell turned = board[2, BoardHeight - 1];
            turned.Connections = turned.Connections.RotateClockwise();
            board[1, 2].IsLocked = true;
            NetworkTracer.UpdateConnections(board);
            return board;
        }

        void AddSample(Transform sample, Board board, Theme theme)
        {
            var center = new Vector3((BoardWidth - 1) * 0.5f, (1 - BoardHeight) * 0.5f);
            AddImage(sample, "Background", white, theme.background, center, -2)
                .transform.localScale = new Vector3(BoardWidth + 0.4f, BoardHeight + 0.4f, 1f);
            AddImage(sample, "Edge", white, theme.tileEdge, center, -1)
                .transform.localScale = new Vector3(BoardWidth, BoardHeight, 1f);

            foreach (Cell cell in board.Cells)
            {
                CellView view = Instantiate(cellPrefab, sample);
                view.transform.localPosition = new Vector3(cell.X, -cell.Y);
                cells.Add((view, cell, theme));
            }

            AddImage(sample, "Focus", theme.Sprites.focus, theme.focus, Vector3.zero, 11);
            AddName(sample, theme.name, new Vector3(center.x, 1.05f));
        }

        static SpriteRenderer AddImage(
            Transform parent, string imageName, Sprite sprite, Color color, Vector3 position, int order)
        {
            var image = new GameObject(imageName).AddComponent<SpriteRenderer>();
            image.transform.SetParent(parent, false);
            image.transform.localPosition = position;
            image.sprite = sprite;
            image.color = color;
            image.sortingOrder = order;
            return image;
        }

        void AddName(Transform parent, string text, Vector3 position)
        {
            var label = new GameObject("Name").AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.font = font;
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            label.text = text;
            label.fontSize = 48;
            label.characterSize = 0.1f;
            label.anchor = TextAnchor.MiddleCenter;
        }
    }
}
