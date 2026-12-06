using System;
using System.Collections.Generic;
using BetterCheatBoxNamespace.Core;
using BetterCheatBoxNamespace.Models;
using UnityEngine;

namespace BetterCheatBoxNamespace.Features
{
    /// <summary>
    /// Manages player teleportation to Store, Repair shop, Drag strip, and Loppe house.
    /// </summary>
    public class TeleportManager
    {
        // Outside the front door of the house (original Home button position, clear of garage/Satsuma)
        private static readonly Vector3 HomeDoorCoords = new Vector3(-9.5f, 0.35f, 11.5f);
        // Vanilla abandoned mansion / Loppe House mod site coordinates
        private static readonly Vector3 LoppeHouseFallbackCoords = new Vector3(1360f, 10f, 796f);

        private Transform player;
        public TPMeToObject[] Locations { get; private set; }

        public void Initialize(Transform playerTransform, Dictionary<string, Transform> sceneIndex)
        {
            player = playerTransform;

            Transform loppeTransform = FindLoppeHouseTransform(sceneIndex);

            Locations = new TPMeToObject[]
            {
                new TPMeToObject
                {
                    buttonName = "Home",
                    vector = HomeDoorCoords
                },
                new TPMeToObject
                {
                    buttonName = "Store",
                    transform = FindDirect("SpawnToStore")
                },
                new TPMeToObject
                {
                    buttonName = "Repair shop",
                    transform = FindDirect("SpawnToRepair")
                },
                new TPMeToObject
                {
                    buttonName = "Drag strip",
                    transform = FindDirect("SpawnToDrag")
                },
                new TPMeToObject
                {
                    buttonName = "Loppe house",
                    transform = loppeTransform,
                    vector = loppeTransform == null ? LoppeHouseFallbackCoords : Vector3.zero
                }
            };
        }

        public void AddLocation(TPMeToObject location)
        {
            if (location == null)
                throw new ArgumentNullException("location");

            Locations = Locations.Insert(location);
        }

        public bool CanTeleport(TPMeToObject target)
        {
            return target != null && (target.transform != null || !target.vector.Equals(Vector3.zero));
        }

        public void TeleportPlayerTo(TPMeToObject target)
        {
            if (player == null || target == null)
                return;

            if (target.transform != null)
            {
                player.position = target.transform.position;
            }
            else if (!target.vector.Equals(Vector3.zero))
            {
                player.position = target.vector;
            }
        }

        private static Transform FindDirect(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }

        private static Transform FindLoppeHouseTransform(Dictionary<string, Transform> sceneIndex)
        {
            string[] candidates = new string[]
            {
                "SpawnToLoppeHouse",
                "SpawnToLoppe",
                "LoppeHouse",
                "Loppe_House",
                "Loppe House",
                "LoppeHouse(Clone)"
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                Transform direct = FindDirect(candidates[i]);
                if (direct != null)
                    return direct;

                Transform indexed;
                if (sceneIndex != null && sceneIndex.TryGetValue(candidates[i], out indexed) && indexed != null)
                    return indexed;
            }

            return null;
        }
    }
}
