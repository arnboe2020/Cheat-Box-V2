using System;
using System.Collections.Generic;
using BetterCheatBoxNamespace.Models;
using HutongGames.PlayMaker;

namespace CheatBoxV2.Features
{
    /// <summary>
    /// Standalone, extensible Keys manager.
    /// Includes vanilla vehicle/house keys, auto-discovers custom mod keys (e.g. Loppe House),
    /// preserves registrations regardless of mod load order, and exposes APIs for third-party mods.
    /// </summary>
    public class KeysManager
    {
        public interface IKeyEntry
        {
            string DisplayName { get; }
            bool IsAvailable { get; }
            bool IsOwned { get; }
            void Toggle();
        }

        private class FsmIntKeyEntry : IKeyEntry
        {
            private readonly string varName;
            private FsmInt keyVar;
            public string DisplayName { get; private set; }
            public bool IsAvailable { get { return EnsureVar() != null; } }
            public bool IsOwned { get { FsmInt v = EnsureVar(); return v != null && v.Value > 0; } }

            public FsmIntKeyEntry(string displayName, string globalVarName, FsmInt initialVar = null)
            {
                DisplayName = displayName;
                varName = globalVarName;
                keyVar = initialVar;
            }

            public void Toggle()
            {
                FsmInt v = EnsureVar();
                if (v != null)
                    v.Value = v.Value > 0 ? 0 : 1;
            }

            private FsmInt EnsureVar()
            {
                if (keyVar == null && !string.IsNullOrEmpty(varName) && FsmVariables.GlobalVariables != null)
                    keyVar = FsmVariables.GlobalVariables.FindFsmInt(varName);
                return keyVar;
            }
        }

        private class FsmBoolKeyEntry : IKeyEntry
        {
            private readonly string varName;
            private FsmBool keyVar;
            public string DisplayName { get; private set; }
            public bool IsAvailable { get { return EnsureVar() != null; } }
            public bool IsOwned { get { FsmBool v = EnsureVar(); return v != null && v.Value; } }

            public FsmBoolKeyEntry(string displayName, string globalVarName, FsmBool initialVar = null)
            {
                DisplayName = displayName;
                varName = globalVarName;
                keyVar = initialVar;
            }

            public void Toggle()
            {
                FsmBool v = EnsureVar();
                if (v != null)
                    v.Value = !v.Value;
            }

            private FsmBool EnsureVar()
            {
                if (keyVar == null && !string.IsNullOrEmpty(varName) && FsmVariables.GlobalVariables != null)
                    keyVar = FsmVariables.GlobalVariables.FindFsmBool(varName);
                return keyVar;
            }
        }

        private class CustomKeyEntry : IKeyEntry
        {
            private readonly Func<bool> getter;
            private readonly Action<bool> setter;
            public string DisplayName { get; private set; }
            public bool IsAvailable { get { return getter != null && setter != null; } }
            public bool IsOwned { get { return getter != null && getter(); } }

            public CustomKeyEntry(string displayName, Func<bool> getter, Action<bool> setter)
            {
                DisplayName = displayName;
                this.getter = getter;
                this.setter = setter;
            }

            public void Toggle()
            {
                if (getter != null && setter != null)
                    setter(!getter());
            }
        }

        private readonly List<IKeyEntry> keys = new List<IKeyEntry>();
        private readonly List<IKeyEntry> externalKeys = new List<IKeyEntry>();
        private readonly HashSet<string> trackedVarNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public IList<IKeyEntry> Keys { get { return keys; } }

        public void Reset()
        {
            keys.Clear();
            externalKeys.Clear();
            trackedVarNames.Clear();
        }

        public void Initialize()
        {
            keys.Clear();
            trackedVarNames.Clear();

            // Vanilla My Summer Car keys
            AddBuiltInGlobalInt("Ferndale key", "PlayerKeyFerndale");
            AddBuiltInGlobalInt("Gifu key", "PlayerKeyGifu");
            AddBuiltInGlobalInt("Hayosiko key", "PlayerKeyHayosiko");
            AddBuiltInGlobalInt("Home key", "PlayerKeyHome");
            AddBuiltInGlobalInt("Ruscko key", "PlayerKeyRuscko");
            AddBuiltInGlobalInt("Satsuma key", "PlayerKeySatsuma");

            // Add your own built-in keys here if building from source:
            // AddBuiltInGlobalInt("My house key", "PlayerKeyMyHouse");

            // Re-attach keys already registered by mods that loaded before CheatBoxV2
            for (int i = 0; i < externalKeys.Count; i++)
            {
                if (!ContainsDisplayName(externalKeys[i].DisplayName))
                    keys.Add(externalKeys[i]);
            }

            // Auto-discover any custom mod keys (e.g. Loppe House or other vehicle/house mods)
            AutoDiscoverModKeys();
        }

        private void AddBuiltInGlobalInt(string displayName, string globalFsmIntName)
        {
            if (string.IsNullOrEmpty(displayName) || string.IsNullOrEmpty(globalFsmIntName))
                return;

            trackedVarNames.Add(globalFsmIntName);
            FsmInt keyVar = FsmVariables.GlobalVariables != null
                ? FsmVariables.GlobalVariables.FindFsmInt(globalFsmIntName)
                : null;
            keys.Add(new FsmIntKeyEntry(displayName, globalFsmIntName, keyVar));
        }

        /// <summary>
        /// Registers a PlayMaker Global Int variable as a toggleable key (0 = no, 1 = owned).
        /// Safe to call from another mod's OnLoad regardless of mod load order.
        /// </summary>
        public void RegisterGlobalFsmKey(string displayName, string globalFsmIntName)
        {
            if (string.IsNullOrEmpty(displayName) || string.IsNullOrEmpty(globalFsmIntName))
                return;

            if (trackedVarNames.Contains(globalFsmIntName) || ContainsDisplayName(displayName))
                return;

            trackedVarNames.Add(globalFsmIntName);
            FsmInt keyVar = FsmVariables.GlobalVariables != null
                ? FsmVariables.GlobalVariables.FindFsmInt(globalFsmIntName)
                : null;

            IKeyEntry entry = new FsmIntKeyEntry(displayName, globalFsmIntName, keyVar);
            externalKeys.Add(entry);
            keys.Add(entry);
        }

        /// <summary>
        /// Registers a PlayMaker Global Bool variable as a toggleable key (false = no, true = owned).
        /// Safe to call from another mod's OnLoad regardless of mod load order.
        /// </summary>
        public void RegisterGlobalFsmBoolKey(string displayName, string globalFsmBoolName)
        {
            if (string.IsNullOrEmpty(displayName) || string.IsNullOrEmpty(globalFsmBoolName))
                return;

            if (trackedVarNames.Contains(globalFsmBoolName) || ContainsDisplayName(displayName))
                return;

            trackedVarNames.Add(globalFsmBoolName);
            FsmBool keyVar = FsmVariables.GlobalVariables != null
                ? FsmVariables.GlobalVariables.FindFsmBool(globalFsmBoolName)
                : null;

            IKeyEntry entry = new FsmBoolKeyEntry(displayName, globalFsmBoolName, keyVar);
            externalKeys.Add(entry);
            keys.Add(entry);
        }

        /// <summary>
        /// Registers a custom getter/setter key for third-party mods using C# fields/save data.
        /// Safe to call from another mod's OnLoad regardless of mod load order.
        /// </summary>
        public void RegisterCustomKey(string displayName, Func<bool> isOwnedGetter, Action<bool> setOwnedSetter)
        {
            if (string.IsNullOrEmpty(displayName) || isOwnedGetter == null || setOwnedSetter == null)
                return;

            if (ContainsDisplayName(displayName))
                return;

            IKeyEntry entry = new CustomKeyEntry(displayName, isOwnedGetter, setOwnedSetter);
            externalKeys.Add(entry);
            keys.Add(entry);
        }

        /// <summary>
        /// Legacy compatibility helper for PlayerKey entries.
        /// </summary>
        public void RegisterKey(PlayerKey legacyKey)
        {
            if (legacyKey == null || string.IsNullOrEmpty(legacyKey.buttonName))
                return;

            IKeyEntry entry = new FsmIntKeyEntry(legacyKey.buttonName, null, legacyKey.keyValue);
            externalKeys.Add(entry);
            keys.Add(entry);
        }

        private bool ContainsDisplayName(string displayName)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                if (string.Equals(keys[i].DisplayName, displayName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void AutoDiscoverModKeys()
        {
            if (FsmVariables.GlobalVariables == null)
                return;

            FsmInt[] allGlobalInts = FsmVariables.GlobalVariables.IntVariables;
            if (allGlobalInts != null)
            {
                for (int i = 0; i < allGlobalInts.Length; i++)
                {
                    FsmInt v = allGlobalInts[i];
                    if (v == null || string.IsNullOrEmpty(v.Name) || trackedVarNames.Contains(v.Name))
                        continue;

                    if (LooksLikeModKeyVar(v.Name))
                    {
                        trackedVarNames.Add(v.Name);
                        keys.Add(new FsmIntKeyEntry(FormatKeyName(v.Name), v.Name, v));
                    }
                }
            }

            FsmBool[] allGlobalBools = FsmVariables.GlobalVariables.BoolVariables;
            if (allGlobalBools != null)
            {
                for (int i = 0; i < allGlobalBools.Length; i++)
                {
                    FsmBool v = allGlobalBools[i];
                    if (v == null || string.IsNullOrEmpty(v.Name) || trackedVarNames.Contains(v.Name))
                        continue;

                    if (LooksLikeModKeyVar(v.Name))
                    {
                        trackedVarNames.Add(v.Name);
                        keys.Add(new FsmBoolKeyEntry(FormatKeyName(v.Name), v.Name, v));
                    }
                }
            }
        }

        private static bool LooksLikeModKeyVar(string name)
        {
            return name.StartsWith("PlayerKey", StringComparison.OrdinalIgnoreCase) ||
                   (name.IndexOf("Loppe", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    name.IndexOf("Key", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string FormatKeyName(string rawName)
        {
            string clean = rawName;
            if (clean.StartsWith("PlayerKey", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring("PlayerKey".Length);

            return string.IsNullOrEmpty(clean) ? rawName : clean.Trim() + " key";
        }
    }
}
