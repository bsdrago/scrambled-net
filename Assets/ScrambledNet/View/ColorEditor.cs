// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Localization;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ScrambledNet.View
{
    /// <summary>
    /// The screen where the player changes the color of each part. The settings keep the theme
    /// it started from and only the changed colors, so another start does not lose them.
    /// </summary>
    public sealed class ColorEditor
    {
        const string Table = "Game";
        const string CurrentClass = "current";
        const int HueSteps = 360;
        const int PercentSteps = 100;
        const int GradientWidth = 64;

        // Raised when the player changes something, even in the middle of a drag.
        public event Action Changed;

        readonly Theme[] starts;
        readonly Settings settings;
        readonly LocalizedString startText = new LocalizedString();
        readonly LocalizedString resetText = new LocalizedString();
        readonly Dictionary<ThemePart, VisualElement> swatches = new Dictionary<ThemePart, VisualElement>();
        readonly Texture2D[] gradients = new Texture2D[3];

        VisualElement preview;
        ScrollView partList;
        Label code;
        Button resetOne;
        Button resetAll;
        SliderInt[] sliders;
        ThemePart selected = ThemePart.CableOn;
        string startId;
        bool isConfirming;

        // Themes with painted images cannot take other colors.
        public ColorEditor(Theme[] themes, Settings settings)
        {
            this.settings = settings;
            starts = themes.Where(theme => theme.Sprites.isWhite).ToArray();
            if (HasCustom)
                CreateTheme(FindStart(settings.customStartId));
        }

        public Theme Theme { get; private set; }
        public bool HasCustom => settings.customStartId != "";

        public void Dispose()
        {
            Object.Destroy(Theme);
            foreach (Texture2D gradient in gradients)
                Object.Destroy(gradient);
        }

        public void SetUp(VisualElement root)
        {
            preview = root.Q("colors-preview");
            partList = root.Q<ScrollView>("colors-parts");
            code = root.Q<Label>("color-code");
            sliders = new[]
            {
                root.Q<SliderInt>("color-hue"),
                root.Q<SliderInt>("color-saturation"),
                root.Q<SliderInt>("color-brightness")
            };

            swatches.Clear();
            // The cables and computers matter more than the board behind them, so they go first.
            foreach (ThemePart part in Enum.GetValues(typeof(ThemePart)).Cast<ThemePart>()
                .OrderBy(part => part < ThemePart.CableOn))
                partList.Add(CreatePartButton(part));

            for (int i = 0; i < sliders.Length; i++)
            {
                if (gradients[i] == null)
                    gradients[i] = new Texture2D(GradientWidth, 1) { wrapMode = TextureWrapMode.Clamp };
                sliders[i].Q(null, "unity-base-slider__tracker").style.backgroundImage =
                    Background.FromTexture2D(gradients[i]);
                sliders[i].RegisterValueChangedCallback(_ => ChangeColor(ReadSliders()));
            }

            startText.SetReference(Table, "theme." + starts[0].Id);
            root.Q<Label>("colors-start").SetBinding("text", startText);
            root.Q<Button>("start-previous").clicked += () => ChangeStart(-1);
            root.Q<Button>("start-next").clicked += () => ChangeStart(1);

            resetOne = root.Q<Button>("color-reset");
            resetOne.clicked += ResetSelected;
            resetText.SetReference(Table, "color.reset.all");
            resetAll = root.Q<Button>("colors-reset");
            resetAll.SetBinding("text", resetText);
            resetAll.clicked += ResetAll;

            if (Theme != null)
                Refresh();
        }

        /// <summary>Continues the theme of the player, or begins one from the theme in use.</summary>
        public void Open(Theme current)
        {
            if (!HasCustom)
                CreateTheme(FindStart(current.Id));
            partList.scrollOffset = Vector2.zero;
            Select(ThemePart.CableOn);
        }

        Button CreatePartButton(ThemePart part)
        {
            var button = new Button(() => Select(part)) { name = GetButtonName(part) };
            button.AddToClassList("button");
            button.AddToClassList("part");

            var swatch = new VisualElement();
            swatch.AddToClassList("swatch");
            swatches[part] = swatch;
            button.Add(swatch);

            var label = new Label();
            label.AddToClassList("part-name");
            var text = new LocalizedString();
            text.SetReference(Table, "part." + part.ToString().ToLowerInvariant());
            label.SetBinding("text", text);
            button.Add(label);
            return button;
        }

        void Select(ThemePart part)
        {
            selected = part;
            isConfirming = false;
            ShowInSliders(Theme.GetColor(part));
            Refresh();
        }

        // A grey has no hue, so the sliders follow the color only when it does not come from them.
        void ShowInSliders(Color color)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);
            sliders[0].SetValueWithoutNotify(Mathf.RoundToInt(hue * HueSteps));
            sliders[1].SetValueWithoutNotify(Mathf.RoundToInt(saturation * PercentSteps));
            sliders[2].SetValueWithoutNotify(Mathf.RoundToInt(brightness * PercentSteps));
        }

        Color ReadSliders()
        {
            return Color.HSVToRGB((float)sliders[0].value / HueSteps,
                (float)sliders[1].value / PercentSteps, (float)sliders[2].value / PercentSteps);
        }

        void ChangeColor(Color color)
        {
            Theme.SetColor(selected, color);
            settings.customColors = WithoutSelected().Append(new PartColor(selected, color)).ToArray();
            Finish();
        }

        IEnumerable<PartColor> WithoutSelected()
        {
            return settings.customColors.Where(change => change.part != selected.ToString());
        }

        void ResetSelected()
        {
            settings.customColors = WithoutSelected().ToArray();
            Rebuild(FindStart(startId));
        }

        // It throws the work of the player away, so it asks for a second click.
        void ResetAll()
        {
            if (!isConfirming)
            {
                isConfirming = true;
                Refresh();
                return;
            }
            settings.customColors = Array.Empty<PartColor>();
            Rebuild(FindStart(startId));
        }

        void ChangeStart(int step)
        {
            int index = Array.IndexOf(starts, FindStart(startId)) + step;
            Rebuild(starts[(index + starts.Length) % starts.Length]);
        }

        void Rebuild(Theme start)
        {
            CreateTheme(start);
            ShowInSliders(Theme.GetColor(selected));
            Finish();
        }

        void Finish()
        {
            settings.customStartId = startId;
            isConfirming = false;
            Refresh();
            Changed?.Invoke();
        }

        void CreateTheme(Theme start)
        {
            if (Theme != null)
                Object.Destroy(Theme);
            startId = start.Id;
            Theme = Theme.CreateCustom(start, settings.customColors);
        }

        Theme FindStart(string id) => Array.Find(starts, theme => theme.Id == id) ?? starts[0];

        void Refresh()
        {
            ThemePreview.FillStrip(preview, Theme);
            foreach (KeyValuePair<ThemePart, VisualElement> pair in swatches)
            {
                pair.Value.style.backgroundColor = Theme.GetColor(pair.Key);
                pair.Value.parent.EnableInClassList(CurrentClass, pair.Key == selected);
            }

            code.text = "#" + ColorUtility.ToHtmlStringRGB(Theme.GetColor(selected));
            startText.SetReference(Table, "theme." + startId);
            resetText.SetReference(Table, isConfirming ? "color.reset.confirm" : "color.reset.all");
            resetOne.SetEnabled(settings.customColors.Any(change => change.part == selected.ToString()));
            resetAll.SetEnabled(settings.customColors.Length > 0);
            PaintGradients();
        }

        // Each slider shows the colors that it leads to.
        void PaintGradients()
        {
            float hue = (float)sliders[0].value / HueSteps;
            float saturation = (float)sliders[1].value / PercentSteps;
            float brightness = (float)sliders[2].value / PercentSteps;
            for (int x = 0; x < GradientWidth; x++)
            {
                float share = x / (GradientWidth - 1f);
                gradients[0].SetPixel(x, 0, Color.HSVToRGB(share, 1f, 1f));
                gradients[1].SetPixel(x, 0, Color.HSVToRGB(hue, share, brightness));
                gradients[2].SetPixel(x, 0, Color.HSVToRGB(hue, saturation, share));
            }
            foreach (Texture2D gradient in gradients)
                gradient.Apply();
        }

        public static string GetButtonName(ThemePart part) => "part-" + part.ToString().ToLowerInvariant();
    }
}
