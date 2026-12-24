// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using UnityEngine;
using UnityEngine.UIElements;

namespace ScrambledNet.DevConsole
{
    /// <summary>Development screen that runs commands and shows their results.</summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class ConsoleScreen : MonoBehaviour
    {
        const int MaximumLines = 500;

        // Every character has the same width, so columns and boards line up.
        static readonly string[] MonospacedFonts =
            { "Cascadia Mono", "Consolas", "Menlo", "DejaVu Sans Mono", "Courier New" };

        readonly ConsoleCommands commands = new ConsoleCommands();

        GameCommands game;
        PanelRenderer panel;
        int uiVersion;
        ScrollView output;
        TextField input;

        void Awake()
        {
            commands.Register("clear", "Clears the screen.", _ => ClearOutput());
            commands.Register("version", "Shows the Unity and C# runtime versions.",
                _ => $"Unity {Application.unityVersion}, .NET {System.Environment.Version}");
            CoreCommands.Register(commands);
            BoardCommands.Register(commands);
            NetworkCommands.Register(commands);
            game = new GameCommands(text => Print(text, "result"));
            game.Register(commands);

            panel = GetComponent<PanelRenderer>();
            panel.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDestroy()
        {
            panel.UnregisterUIReloadCallback(OnUIReload);
        }

        void Update()
        {
            game.Tick(Time.deltaTime);
        }

        void OnEnable()
        {
            Application.logMessageReceived += OnLogMessage;
        }

        void OnDisable()
        {
            Application.logMessageReceived -= OnLogMessage;
        }

        // Unity calls this when the UXML is ready, and again if it changes.
        void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            // Same version: the elements were not rebuilt, so they are already set up.
            if (version == uiVersion)
                return;
            uiVersion = version;

            Font font = Font.CreateDynamicFontFromOSFont(MonospacedFonts, 24);
            root.style.unityFontDefinition = FontDefinition.FromFont(font);

            output = root.Q<ScrollView>("output");
            input = root.Q<TextField>("input");

            // TrickleDown sees the key before the text field consumes it.
            input.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            Print("Scrambled Net - development console. Type help.", "info");
            FocusInput();
        }

        void OnKeyDown(KeyDownEvent keyEvent)
        {
            if (keyEvent.keyCode != KeyCode.Return && keyEvent.keyCode != KeyCode.KeypadEnter)
                return;

            keyEvent.StopPropagation();
            Submit(input.value);
            input.value = "";
            FocusInput();
        }

        void Submit(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return;

            Print("> " + line, "command");
            string result = commands.Execute(line);
            if (!string.IsNullOrEmpty(result))
                Print(result, "result");
        }

        // Shows Debug.Log messages here too.
        void OnLogMessage(string message, string stackTrace, LogType type)
        {
            Print(message, type == LogType.Log ? "info" : "problem");
        }

        void Print(string text, string styleClass)
        {
            if (output == null)
                return;

            // Only results use color tags. What the user types is shown as it is.
            var line = new Label(text) { enableRichText = styleClass == "result" };
            line.AddToClassList("line");
            line.AddToClassList(styleClass);
            output.Add(line);

            if (output.childCount > MaximumLines)
                output.RemoveAt(0);

            // Wait for the layout, so the new line already has a size.
            output.schedule.Execute(() =>
            {
                // The clear command may have removed the line in the meantime.
                if (output.Contains(line))
                    output.ScrollTo(line);
            });
        }

        string ClearOutput()
        {
            output.Clear();
            return "";
        }

        void FocusInput()
        {
            input.schedule.Execute(() => input.Focus());
        }
    }
}
