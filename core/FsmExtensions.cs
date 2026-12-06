using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BetterCheatBoxNamespace.Core
{
    /// <summary>
    /// Null-safe PlayMakerFSM, Transform, and array helpers optimized for .NET 3.5.
    /// </summary>
    public static class Extensions
    {
        /// <summary>
        /// Inserts an item into an array, resizing it by 1.
        /// </summary>
        public static T[] Insert<T>(this T[] array, T item, int placement = -1)
        {
            if (array == null)
                return new T[] { item };

            if (placement < 0)
                placement = array.Length;

            placement = Mathf.Clamp(placement, 0, array.Length);
            Array.Resize(ref array, array.Length + 1);
            for (int i = array.Length - 1; i > placement; i--)
                array[i] = array[i - 1];

            array[placement] = item;
            return array;
        }

        public static PlayMakerFSM FindFsm(this Transform t, int index = 0)
        {
            if (t == null)
                return null;

            PlayMakerFSM[] fsms = t.GetComponents<PlayMakerFSM>();
            if (fsms == null || index < 0 || index >= fsms.Length)
                return null;

            return fsms[index];
        }

        public static PlayMakerFSM FindFsmByName(this Transform t, string fsmName)
        {
            if (t == null || string.IsNullOrEmpty(fsmName))
                return null;

            PlayMakerFSM[] fsms = t.GetComponents<PlayMakerFSM>();
            for (int i = 0; i < fsms.Length; i++)
            {
                if (fsms[i] != null && fsms[i].FsmName == fsmName)
                    return fsms[i];
            }
            return null;
        }

        public static FsmBool FindFsmBool(this PlayMakerFSM fsm, string name)
        {
            return fsm != null ? fsm.FsmVariables.FindFsmBool(name) : null;
        }

        public static FsmFloat FindFsmFloat(this PlayMakerFSM fsm, string name)
        {
            return fsm != null ? fsm.FsmVariables.FindFsmFloat(name) : null;
        }

        public static FsmInt FindFsmInt(this PlayMakerFSM fsm, string name)
        {
            return fsm != null ? fsm.FsmVariables.FindFsmInt(name) : null;
        }

        public static FsmGameObject FindFsmGameObject(this PlayMakerFSM fsm, string name)
        {
            return fsm != null ? fsm.FsmVariables.FindFsmGameObject(name) : null;
        }

        public static FsmStateAction FsmActionHook(this FsmState state, Action action, int placement = -1)
        {
            if (state == null || action == null)
                return null;

            FsmHookActionHere item = new FsmHookActionHere
            {
                hook = action,
                name = action.GetType().FullName
            };

            state.Actions = state.Actions.Insert(item, placement);
            return item;
        }

        /// <summary>
        /// Builds a fast name-to-Transform lookup dictionary in a single pass over scene objects.
        /// </summary>
        public static Dictionary<string, Transform> BuildTransformIndex(Transform[] allObjects)
        {
            Dictionary<string, Transform> index = new Dictionary<string, Transform>(allObjects.Length);
            for (int i = 0; i < allObjects.Length; i++)
            {
                Transform t = allObjects[i];
                if (t != null && !index.ContainsKey(t.name))
                    index[t.name] = t;
            }
            return index;
        }
    }

    public class FsmHookActionHere : FsmStateAction
    {
        public Action hook;
        public string name;

        public override void OnEnter()
        {
            if (hook != null)
                hook();
            Finish();
        }
    }
}
