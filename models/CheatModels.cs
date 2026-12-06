using System;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BetterCheatBoxNamespace.Models
{
    [Serializable]
    public class InvalidNameException : Exception
    {
        public InvalidNameException() { }

        public InvalidNameException(string name) : base(string.Format("Invalid Menu Name: {0}", name))
        {
        }
    }

    /// <summary>
    /// Represents a teleport target using either a live Transform or static world coordinates.
    /// </summary>
    public class TPMeToObject
    {
        public string buttonName = string.Empty;
        public Transform transform;
        public Transform[] transforms;
        public Vector3 vector;
    }

    /// <summary>
    /// Represents a spawnable item category.
    /// </summary>
    public class TPItemsButton
    {
        public string buttonName = string.Empty;
        public TPMeToObject[] items;
    }

    /// <summary>
    /// Represents an unlockable vehicle or house key.
    /// </summary>
    public class PlayerKey
    {
        public string buttonName;
        public FsmInt keyValue;
    }
}
