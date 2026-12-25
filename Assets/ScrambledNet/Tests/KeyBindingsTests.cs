// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
using System.Linq;
using NUnit.Framework;
using ScrambledNet.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrambledNet.Tests
{
    public class KeyBindingsTests
    {
        InputActionAsset asset;
        KeyBindings keys;

        // A copy: the asset of the project must not remember the tests.
        [SetUp]
        public void SetUp()
        {
            asset = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/Settings/InputSystem_Actions.inputactions"));
            keys = new KeyBindings(asset);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Defaults_EveryActionHasAllThePlacesAndNoRepeatedKey()
        {
            Assert.That(keys.Actions.Select(action => action.bindings.Count), Is.All.EqualTo(KeyBindings.SlotCount));
            var paths = keys.Actions.SelectMany(action => Enumerable.Range(0, KeyBindings.SlotCount)
                .Select(slot => keys.GetPath(action, slot))).Where(path => path != "");
            Assert.That(paths, Is.Unique);
            Assert.That(keys.IsChanged, Is.False);
            Assert.That(keys.Save(), Is.Empty);
        }

        [Test]
        public void Assign_FreeKey_TakesNothingFromOthers()
        {
            InputAction turn = keys.Find("TurnClockwise");
            Assert.That(keys.Assign(turn, 0, "<Keyboard>/k"), Is.Null);
            Assert.That(keys.GetPath(turn, 0), Is.EqualTo("<Keyboard>/k"));
            Assert.That(keys.IsChanged);
        }

        [Test]
        public void Assign_KeyOfAnotherAction_MovesIt()
        {
            InputAction pause = keys.Find("Pause");
            InputAction turn = keys.Find("TurnClockwise");
            Assert.That(keys.Assign(turn, 1, "<Keyboard>/p"), Is.EqualTo(pause));
            Assert.That(keys.GetPath(turn, 1), Is.EqualTo("<Keyboard>/p"));
            Assert.That(keys.GetPath(pause, 0), Is.Empty);
        }

        [Test]
        public void Assign_KeyOfTheSameAction_ChangesItsPlace()
        {
            InputAction up = keys.Find("FocusUp");
            Assert.That(keys.Assign(up, 2, "<Keyboard>/w"), Is.Null);
            Assert.That(keys.GetPath(up, 1), Is.Empty);
            Assert.That(keys.GetPath(up, 2), Is.EqualTo("<Keyboard>/w"));
        }

        [Test]
        public void Assign_DefaultKeyAgain_LeavesNothingToSave()
        {
            InputAction pause = keys.Find("Pause");
            keys.Assign(pause, 0, "<Keyboard>/k");
            keys.Assign(pause, 0, "<Keyboard>/p");
            Assert.That(keys.IsChanged, Is.False);
            Assert.That(keys.Save(), Is.Empty);
        }

        [Test]
        public void SaveAndLoad_KeepNewAndClearedKeys()
        {
            keys.Assign(keys.Find("Pause"), 0, "<Keyboard>/k");
            keys.Clear(keys.Find("ToggleLock"), 0);
            string saved = keys.Save();
            keys.Reset();
            Assert.That(keys.IsChanged, Is.False);

            keys.Load(saved);
            Assert.That(keys.GetPath(keys.Find("Pause"), 0), Is.EqualTo("<Keyboard>/k"));
            Assert.That(keys.GetPath(keys.Find("ToggleLock"), 0), Is.Empty);
        }

        [Test]
        public void Load_NeverChangesEsc()
        {
            InputAction menu = keys.Find("Menu");
            Assert.That(keys.IsFixed(menu, 0));
            keys.Clear(menu, 0);
            keys.Load(keys.Save());
            Assert.That(keys.GetPath(menu, 0), Is.EqualTo("<Keyboard>/escape"));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("not json")]
        public void Load_BadText_UsesTheDefaults(string saved)
        {
            keys.Assign(keys.Find("Pause"), 0, "<Keyboard>/k");
            keys.Load(saved);
            Assert.That(keys.IsChanged, Is.False);
        }

        [Test]
        public void Names_FollowTheChoices()
        {
            Assert.That(keys.GetDirectionNames(), Does.StartWith("\u2191 \u2190 \u2193 \u2192 / "));
            keys.SpaceName = "Bar";
            Assert.That(keys.GetNames("ToggleLock"), Is.EqualTo("Bar"));
            keys.Assign(keys.Find("ToggleLock"), 1, "<Keyboard>/leftShift");
            Assert.That(keys.GetNames("ToggleLock"), Is.EqualTo("Bar / Left Shift"));
            keys.Clear(keys.Find("ToggleLock"), 0);
            keys.Clear(keys.Find("ToggleLock"), 1);
            Assert.That(keys.GetNames("ToggleLock"), Is.EqualTo("\u2013"));
        }
    }
}
