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
    /// Prepares the images: import settings, grey cables and the TileSprites assets.
    /// Run it again after changing an image.
    /// </summary>
    public static class TileArtBuilder
    {
        const string ArtFolder = "Assets/ScrambledNet/View/Art";
        const string ThemeFolder = "Assets/ScrambledNet/View/Themes";
        const int PixelsPerCell = 256;

        [MenuItem("Scrambled Net/Build Tile Art")]
        public static void Build()
        {
            CreateGreyCables();
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("/Icon/"))     // The icon of the app has its own settings.
                    ConfigureImport(path);
            }

            FillClassic();
            FillModern("ModernTiles", "_off");
            FillModern("ContrastTiles", "_thin");
            FillAscii();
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

        // These images already have their colors: the theme paints them with white.
        static void FillClassic()
        {
            TileSprites tiles = LoadTiles("ClassicTiles");
            FillCables(tiles.connectedCables, "Cables/", "");
            FillCables(tiles.disconnectedCables, "CablesGrey/", "");
            tiles.normalTile = LoadSprite("Tiles/tile");
            tiles.lockedTile = LoadSprite("Tiles/tile_locked");
            tiles.emptyTile = LoadSprite("Tiles/tile_empty");
            tiles.padlock = null;
            tiles.focus = LoadSprite("Tiles/focus");
            tiles.terminalOff = new[] { Layer("Devices/computer1", ThemePart.ScreenOff) };
            tiles.terminalOn = new[] { Layer("Devices/computer2", ThemePart.ScreenOn) };
            tiles.server = new[] { Layer("Devices/server", ThemePart.ServerRack) };
            tiles.serverSolved = new[] { Layer("Devices/server1", ThemePart.ServerRack) };
            tiles.pulse = new[] { Layer("Pulses/pulse", ThemePart.Data) };
            tiles.pulseGrey = new[] { Layer("Pulses/pulse_grey", ThemePart.Data) };
            tiles.glow = LoadSprite("Pulses/glow");
            FillShine(tiles);
        }

        // White images, one for each color. The cable without signal has two versions.
        static void FillModern(string assetName, string offSuffix)
        {
            TileSprites tiles = LoadTiles(assetName);
            tiles.isWhite = true;
            FillCables(tiles.connectedCables, "Modern/", "");
            FillCables(tiles.disconnectedCables, "Modern/", offSuffix);
            tiles.normalTile = LoadSprite("Modern/face");
            tiles.lockedTile = tiles.normalTile;
            tiles.emptyTile = LoadSprite("Modern/square");
            tiles.padlock = LoadSprite("Modern/padlock");
            tiles.focus = LoadSprite("Modern/focus");
            tiles.terminalOff = new[]
            {
                Layer("Modern/terminal_frame", ThemePart.FrameOff),
                Layer("Modern/terminal_screen", ThemePart.ScreenOff)
            };
            tiles.terminalOn = new[]
            {
                Layer("Modern/terminal_frame", ThemePart.FrameOn),
                Layer("Modern/terminal_screen", ThemePart.ScreenOn),
                Layer("Modern/terminal_bars", ThemePart.Bars)
            };
            tiles.server = CreateServer(ThemePart.LedWait);
            tiles.serverSolved = CreateServer(ThemePart.LedOn);
            tiles.pulse = new[]
            {
                Layer("Modern/pulse_ring", ThemePart.DataEdge),
                Layer("Modern/pulse_core", ThemePart.Data)
            };
            tiles.pulseGrey = new[]
            {
                Layer("Modern/pulse_ring", ThemePart.CableOff),
                Layer("Modern/pulse_core", ThemePart.Tile)
            };
            tiles.glow = LoadSprite("Modern/glow");
            FillShine(tiles);
        }

        // White images too, made of characters. The state shows in the characters, not only in the color.
        static void FillAscii()
        {
            TileSprites tiles = LoadTiles("AsciiTiles");
            tiles.isWhite = true;
            FillCables(tiles.connectedCables, "Ascii/", "");
            FillCables(tiles.disconnectedCables, "Ascii/", "_off");
            tiles.normalTile = LoadSprite("Ascii/tile");
            tiles.lockedTile = tiles.normalTile;
            tiles.emptyTile = tiles.normalTile;
            tiles.padlock = LoadSprite("Ascii/lock");
            tiles.focus = LoadSprite("Ascii/focus");
            tiles.terminalOff = new[]
            {
                Layer("Ascii/device_back", ThemePart.ScreenOff),
                Layer("Ascii/terminal_frame", ThemePart.FrameOff),
                Layer("Ascii/terminal_off", ThemePart.FrameOff)
            };
            tiles.terminalOn = new[]
            {
                Layer("Ascii/device_back", ThemePart.ScreenOn),
                Layer("Ascii/terminal_frame", ThemePart.FrameOn),
                Layer("Ascii/terminal_on", ThemePart.Bars)
            };
            tiles.server = CreateAsciiServer(ThemePart.LedWait);
            tiles.serverSolved = CreateAsciiServer(ThemePart.LedOn);
            tiles.pulse = new[]
            {
                Layer("Ascii/data_back", ThemePart.DataEdge),
                Layer("Ascii/data", ThemePart.Data)
            };
            tiles.pulseGrey = new[]
            {
                Layer("Ascii/data_back", ThemePart.Tile),
                Layer("Ascii/data", ThemePart.CableOff)
            };
            tiles.glow = LoadSprite("Modern/glow");
            for (int i = 0; i < tiles.shine.Length; i++)
                tiles.shine[i] = LoadSprite("Ascii/shine" + i);
        }

        static TileLayer[] CreateAsciiServer(ThemePart letter)
        {
            return new[]
            {
                Layer("Ascii/device_back", ThemePart.ServerRack),
                Layer("Ascii/server_frame", ThemePart.ServerFrame),
                Layer("Ascii/server_letter", letter)
            };
        }

        static TileLayer[] CreateServer(ThemePart otherLeds)
        {
            return new[]
            {
                Layer("Modern/server_frame", ThemePart.ServerFrame),
                Layer("Modern/server_rack", ThemePart.ServerRack),
                Layer("Modern/server_lines", ThemePart.ServerFrame),
                Layer("Modern/server_led_on", ThemePart.LedOn),
                Layer("Modern/server_led_wait", otherLeds)
            };
        }

        static TileSprites LoadTiles(string name)
        {
            string path = $"{ThemeFolder}/{name}.asset";
            var tiles = AssetDatabase.LoadAssetAtPath<TileSprites>(path);
            if (tiles == null)
            {
                tiles = ScriptableObject.CreateInstance<TileSprites>();
                AssetDatabase.CreateAsset(tiles, path);
            }
            EditorUtility.SetDirty(tiles);
            return tiles;
        }

        // The file name has the four bits: cable1100 is up + right.
        static void FillCables(Sprite[] cables, string folder, string suffix)
        {
            for (int bits = 1; bits < 16; bits++)
                cables[bits] = LoadSprite($"{folder}cable{Convert.ToString(bits, 2).PadLeft(4, '0')}{suffix}");
        }

        static void FillShine(TileSprites tiles)
        {
            tiles.shine = new Sprite[8];
            for (int i = 0; i < tiles.shine.Length; i++)
                tiles.shine[i] = LoadSprite("Shine/shine" + i);
        }

        static TileLayer Layer(string name, ThemePart part) => new TileLayer(LoadSprite(name), part);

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
