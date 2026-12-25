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
using System.IO;
using ScrambledNet.View;
using UnityEditor;
using UnityEngine;

namespace ScrambledNet.Editor
{
    /// <summary>
    /// Prepares the images: import settings, grey cables and the TileSprites asset.
    /// Run it again after changing an image.
    /// </summary>
    public static class TileArtBuilder
    {
        const string ArtFolder = "Assets/ScrambledNet/View/Art";
        const string AssetPath = "Assets/ScrambledNet/View/ClassicTiles.asset";
        const int PixelsPerCell = 256;

        [MenuItem("Scrambled Net/Build Tile Art")]
        public static void Build()
        {
            CreateGreyCables();
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
                ConfigureImport(AssetDatabase.GUIDToAssetPath(guid));

            FillTileSprites();
            AssetDatabase.SaveAssets();
        }

        static void CreateGreyCables()
        {
            Directory.CreateDirectory($"{ArtFolder}/CablesGrey");
            foreach (string path in Directory.GetFiles($"{ArtFolder}/Cables", "*.png"))
            {
                var texture = new Texture2D(2, 2);
                texture.LoadImage(File.ReadAllBytes(path));
                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = GreyOut(pixels[i]);

                texture.SetPixels32(pixels);
                File.WriteAllBytes($"{ArtFolder}/CablesGrey/{Path.GetFileName(path)}", texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        // The same formula as the Java version: 60% of the original color plus 100.
        static Color32 GreyOut(Color32 c)
        {
            return new Color32(
                (byte)(c.r * 3 / 5 + 100),
                (byte)(c.g * 3 / 5 + 100),
                (byte)(c.b * 3 / 5 + 100),
                c.a);
        }

        static void ConfigureImport(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerCell;
            importer.wrapMode = TextureWrapMode.Clamp;
            // On a phone the cells are much smaller than the image. Mipmaps avoid the flicker.
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        static void FillTileSprites()
        {
            var tiles = AssetDatabase.LoadAssetAtPath<TileSprites>(AssetPath);
            if (tiles == null)
            {
                tiles = ScriptableObject.CreateInstance<TileSprites>();
                AssetDatabase.CreateAsset(tiles, AssetPath);
            }

            // The file name has the four bits: cable1100 is up + right.
            for (int bits = 1; bits < 16; bits++)
            {
                string name = "cable" + Convert.ToString(bits, 2).PadLeft(4, '0');
                tiles.connectedCables[bits] = LoadSprite("Cables/" + name);
                tiles.disconnectedCables[bits] = LoadSprite("CablesGrey/" + name);
            }

            tiles.normalTile = LoadSprite("Tiles/tile");
            tiles.lockedTile = LoadSprite("Tiles/tile_locked");
            tiles.emptyTile = LoadSprite("Tiles/tile_empty");
            tiles.terminalOff = LoadSprite("Devices/computer1");
            tiles.terminalOn = LoadSprite("Devices/computer2");
            tiles.server = LoadSprite("Devices/server");
            tiles.serverSolved = LoadSprite("Devices/server1");
            tiles.pulse = LoadSprite("Pulses/pulse");
            tiles.pulseGrey = LoadSprite("Pulses/pulse_grey");
            tiles.glow = LoadSprite("Pulses/glow");
            tiles.shine = new Sprite[8];
            for (int i = 0; i < tiles.shine.Length; i++)
                tiles.shine[i] = LoadSprite("Shine/shine" + i);
            EditorUtility.SetDirty(tiles);
        }

        static Sprite LoadSprite(string name)
        {
            string path = $"{ArtFolder}/{name}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new FileNotFoundException("Image not found: " + path);
            return sprite;
        }
    }
}
