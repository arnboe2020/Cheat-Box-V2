using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;

namespace CheatBoxV2.Features
{
    /// <summary>
    /// Manages the 6 stock vehicle and house keys for My Summer Car:
    /// Ferndale, Gifu, Hayosiko, Home, Ruscko, and Satsuma.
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

        private class StockKeyEntry : IKeyEntry
        {
            private readonly string varName;
            private FsmInt keyVar;

            public string DisplayName { get; private set; }

            public bool IsAvailable
            {
                get { return EnsureVar() != null; }
            }

            public bool IsOwned
            {
                get
                {
                    FsmInt v = EnsureVar();
                    return v != null && v.Value > 0;
                }
            }

            public StockKeyEntry(string displayName, string globalVarName)
            {
                DisplayName = displayName;
                varName = globalVarName;
            }

            public void Toggle()
            {
                FsmInt v = EnsureVar();
                if (v != null)
                    v.Value = v.Value > 0 ? 0 : 1;
            }

            private FsmInt EnsureVar()
            {
                if (keyVar == null && FsmVariables.GlobalVariables != null)
                    keyVar = FsmVariables.GlobalVariables.FindFsmInt(varName);

                return keyVar;
            }
        }

        private readonly List<IKeyEntry> stockKeys = new List<IKeyEntry>();

        public IList<IKeyEntry> Keys
        {
            get { return stockKeys; }
        }

        public void Initialize()
        {
            stockKeys.Clear();
            stockKeys.Add(new StockKeyEntry("Ferndale key", "PlayerKeyFerndale"));
            stockKeys.Add(new StockKeyEntry("Gifu key", "PlayerKeyGifu"));
            stockKeys.Add(new StockKeyEntry("Hayosiko key", "PlayerKeyHayosiko"));
            stockKeys.Add(new StockKeyEntry("Home key", "PlayerKeyHome"));
            stockKeys.Add(new StockKeyEntry("Ruscko key", "PlayerKeyRuscko"));
            stockKeys.Add(new StockKeyEntry("Satsuma key", "PlayerKeySatsuma"));
        }

        public void Reset()
        {
            stockKeys.Clear();
        }

        public void RefreshModKeys()
        {
            // Stock keys resolve directly from PlayMaker Globals
        }
    }
}
