using System.Collections.Generic;
using System.Linq;
using BetterCheatBoxNamespace.Core;
using BetterCheatBoxNamespace.Models;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace BetterCheatBoxNamespace.Features
{
    /// <summary>
    /// Handles Timescaler & skips, Keys management, and Object Spawner.
    /// </summary>
    public class WorldToolsManager
    {
        // Time & World FSMs
        public FsmBool SecondHour { get; private set; }
        public FsmInt Hours { get; private set; }
        public FsmFloat Minutes { get; private set; }
        public FsmFloat TimeScale { get; private set; }
        public FsmInt Day { get; private set; }

        public FsmInt UncleStage { get; private set; }
        public Transform Hayosiko { get; private set; }
        public PlayMakerFSM OrderFsm { get; private set; }
        public PlayMakerFSM WorkOrderFsm { get; private set; }
        public FsmFloat KiljuTime { get; private set; }
        public PlayMakerFSM CloudFsm { get; private set; }
        public PlayMakerFSM InventoryFsm { get; private set; }

        private FloatCompare distanceCheck;
        private FloatCompare distanceCheck2;
        private FsmStateAction returnPosHook;

        // Keys & Spawner
        public PlayerKey[] PlayerKeys { get; private set; }
        public TPItemsButton SpawnObjectList { get; private set; }
        public int SpawnAmount = 1;

        public void Initialize(Dictionary<string, Transform> sceneIndex)
        {
            GameObject uncleGo = GameObject.Find("YARD/UNCLE");
            if (uncleGo != null)
                UncleStage = uncleGo.transform.FindFsm().FindFsmInt("UncleStage");

            GameObject hayoGo = GameObject.Find("HAYOSIKO(1500kg, 250)");
            Hayosiko = hayoGo != null ? hayoGo.transform : null;

            GameObject orderGo = GameObject.Find("Sheets/OrderList/Timer");
            OrderFsm = orderGo != null ? orderGo.transform.FindFsm() : null;

            GameObject workOrderGo = GameObject.Find("REPAIRSHOP/Order");
            WorkOrderFsm = workOrderGo != null ? workOrderGo.transform.FindFsm() : null;
            if (WorkOrderFsm != null)
            {
                FsmState distState = WorkOrderFsm.FsmStates.FirstOrDefault(s => s.Name == "Distance player");
                if (distState != null && distState.Actions.Length > 5)
                    distanceCheck = distState.Actions[5] as FloatCompare;

                FsmState waitState = WorkOrderFsm.FsmStates.FirstOrDefault(s => s.Name == "Wait day");
                if (waitState != null && waitState.Actions.Length > 2)
                    distanceCheck2 = waitState.Actions[2] as FloatCompare;
            }

            GameObject sunGo = GameObject.Find("MAP/SUN/Pivot/SUN");
            if (sunGo != null)
            {
                PlayMakerFSM sunFsm = sunGo.transform.FindFsm();
                TimeScale = sunFsm.FindFsmFloat("Timescale");
                Hours = sunFsm.FindFsmInt("Time");
            }

            Minutes = FsmVariables.GlobalVariables.GetFsmFloat("ClockMinutes");
            Day = FsmVariables.GlobalVariables.FindFsmInt("GlobalDay");

            GameObject clockGo = GameObject.Find("YARD/Building/Dynamics/SuomiClock/Clock");
            if (clockGo != null)
                SecondHour = clockGo.transform.FindFsm(1).FindFsmBool("SecondHour");

            GameObject cloudGo = GameObject.Find("MAP/CloudSystem/Clouds");
            CloudFsm = cloudGo != null ? cloudGo.transform.FindFsm() : null;

            GameObject storeInvGo = GameObject.Find("STORE/Inventory");
            InventoryFsm = storeInvGo != null ? storeInvGo.transform.FindFsm() : null;

            GameObject bucketGo = GameObject.Find("bucket(itemx)");
            if (bucketGo != null)
                KiljuTime = bucketGo.transform.FindFsm().FindFsmFloat("Time");

            InitializeKeys();
            InitializeSpawner(sceneIndex);
        }

        private void InitializeKeys()
        {
            PlayerKeys = new PlayerKey[]
            {
                new PlayerKey { buttonName = "Ferndale key", keyValue = FsmVariables.GlobalVariables.FindFsmInt("PlayerKeyFerndale") },
                new PlayerKey { buttonName = "Gifu key",     keyValue = FsmVariables.GlobalVariables.FindFsmInt("PlayerKeyGifu") },
                new PlayerKey { buttonName = "Hayosiko key", keyValue = FsmVariables.GlobalVariables.FindFsmInt("PlayerKeyHayosiko") },
                new PlayerKey { buttonName = "Home key",     keyValue = FsmVariables.GlobalVariables.FindFsmInt("PlayerKeyHome") },
                new PlayerKey { buttonName = "Ruscko key",   keyValue = FsmVariables.GlobalVariables.FindFsmInt("PlayerKeyRuscko") },
                new PlayerKey { buttonName = "Satsuma key",  keyValue = FsmVariables.GlobalVariables.FindFsmInt("PlayerKeySatsuma") }
            };
        }

        private void InitializeSpawner(Dictionary<string, Transform> sceneIndex)
        {
            SpawnObjectList = new TPItemsButton { buttonName = "Spawn objects" };

            Transform firewood = null;
            if (sceneIndex != null)
                sceneIndex.TryGetValue("firewood", out firewood);

            SpawnObjectList.items = SpawnObjectList.items.Insert(new TPMeToObject
            {
                buttonName = "Firewood",
                transform = firewood
            });

            GameObject createItemsGo = GameObject.Find("CreateItems");
            if (createItemsGo != null)
            {
                PlayMakerFSM[] fsms = createItemsGo.GetComponents<PlayMakerFSM>();
                for (int i = 0; i < fsms.Length; i++)
                {
                    PlayMakerFSM fsm = fsms[i];
                    if (fsm == null) continue;

                    FsmGameObject prefab = fsm.FsmVariables.GetFsmGameObject("CreatePrefab");
                    SpawnObjectList.items = SpawnObjectList.items.Insert(new TPMeToObject
                    {
                        buttonName = fsm.Fsm.Name,
                        transform = (prefab != null && prefab.Value != null) ? prefab.Value.transform : null
                    });
                }
            }
        }

        public void SkipUncle()
        {
            if (UncleStage != null)
                UncleStage.Value = 5;

            if (Hayosiko != null)
            {
                Hayosiko.position = new Vector3(21.7f, 0f, -48.85f);
                Hayosiko.localEulerAngles = new Vector3(0.2f, 90f, 0f);
            }
        }

        public void SkipPostOrder()
        {
            if (OrderFsm != null)
                OrderFsm.SendEvent("FINISHED");
        }

        public void SkipRepairWork()
        {
            if (WorkOrderFsm == null)
                return;

            FsmFloat orderTime = WorkOrderFsm.FsmVariables.GetFsmFloat("_OrderTime");
            if (orderTime != null)
                orderTime.Value = 0f;

            if (distanceCheck != null && distanceCheck.float2 != null)
                distanceCheck.float2.Value = -1f;
            if (distanceCheck2 != null && distanceCheck2.float2 != null)
                distanceCheck2.float2.Value = -1f;

            if (returnPosHook == null)
            {
                FsmState resetState = WorkOrderFsm.FsmStates.FirstOrDefault(x => x.Name == "Reset order");
                if (resetState != null)
                    returnPosHook = resetState.FsmActionHook(ResetTargetLocation);
            }
        }

        private void ResetTargetLocation()
        {
            if (distanceCheck != null && distanceCheck.float2 != null)
                distanceCheck.float2.Value = 100f;
            if (distanceCheck2 != null && distanceCheck2.float2 != null)
                distanceCheck2.float2.Value = 100f;
        }

        public void SkipKiljuWait()
        {
            if (KiljuTime != null)
                KiljuTime.Value = 1000f;
        }

        public void RandomizeWeather()
        {
            if (CloudFsm != null)
                CloudFsm.SendEvent("RANDOMIZE");
        }

        public void RestockStore()
        {
            if (InventoryFsm == null)
                return;

            InventoryFsm.SendEvent("DAY");
            InventoryFsm.SendEvent("PROCEED");
        }

        public void SpawnAtPlayer(TPMeToObject item, Transform player)
        {
            if (item == null || player == null)
                return;

            if (item.transforms != null)
            {
                for (int t = 0; t < item.transforms.Length; t++)
                {
                    if (item.transforms[t] == null) continue;
                    for (int i = 0; i < SpawnAmount; i++)
                        Object.Instantiate(item.transforms[t].gameObject, player.position, Quaternion.identity);
                }
            }
            else if (item.transform != null)
            {
                for (int i = 0; i < SpawnAmount; i++)
                    Object.Instantiate(item.transform.gameObject, player.position, Quaternion.identity);
            }
        }
    }
}
