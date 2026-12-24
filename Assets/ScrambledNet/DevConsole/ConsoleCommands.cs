// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using System;
using System.Collections.Generic;
using System.Text;

namespace ScrambledNet.DevConsole
{
    /// <summary>Keeps the console commands and runs the one the user typed.</summary>
    public sealed class ConsoleCommands
    {
        sealed class Command
        {
            public string Help;
            public Func<string[], string> Run;
        }

        readonly SortedDictionary<string, Command> commands =
            new SortedDictionary<string, Command>(StringComparer.OrdinalIgnoreCase);

        public ConsoleCommands()
        {
            Register("help", "Lists the commands.", _ => ListCommands());
        }

        /// <summary>Adds a command. It receives the arguments and returns the text to show.</summary>
        public void Register(string name, string help, Func<string[], string> run)
        {
            commands[name] = new Command { Help = help, Run = run };
        }

        /// <summary>Runs a line such as "name argument1 argument2".</summary>
        public string Execute(string line)
        {
            string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
                return "";

            if (!commands.TryGetValue(words[0], out Command command))
                return $"Unknown command: {words[0]}. Type help.";

            // Everything after the name is an argument.
            string[] arguments = words[1..];
            try
            {
                return command.Run(arguments);
            }
            catch (Exception exception)
            {
                // A broken command must not close the console.
                return $"Error: {exception.Message}";
            }
        }

        string ListCommands()
        {
            var text = new StringBuilder();
            foreach (KeyValuePair<string, Command> entry in commands)
                text.AppendLine($"{entry.Key,-12} {entry.Value.Help}");
            return text.ToString().TrimEnd();
        }
    }
}
