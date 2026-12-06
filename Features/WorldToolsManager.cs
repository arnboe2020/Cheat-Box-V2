using System.Collections.Generic;
using System.Linq;
using BetterCheatBoxNamespace.Core;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace BetterCheatBoxNamespace.Features
{
    /// <summary>
    /// Handles Timescaler, fast safe Skip-to-12:00 with player lock, skips, weather, and store restock.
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

        // Safe Skip-to-Time state
        public bool IsSkippingToTime { get; private set; }
        public int TargetSkipHour { get; private set; }
        private float savedSunTimescale = 600f;
        private Vector3 lockedPlayerPos;
        private Rigidbody playerRb;
        private bool leftStartingTargetHour;
        private FsmBool playerStop;
        private FsmString subtitleString;

        // Faster than 1h/1s (2f) while keeping MSC's Sun FSM ticks intact so it doesn't CTD
        private const float FastSkipTimescale = 0.25f;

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
            playerStop = FsmVariables.GlobalVariables.FindFsmBool("PlayerStop");
            subtitleString = PlayMakerGlobals.Instance.Variables.FindFsmString("GUIsubtitle");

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
        }

        public int GetCurrentHour()
        {
            if (Hours == null)
                return 0;

            int hour = Hours.Value;
            if (SecondHour != null && SecondHour.Value)
                hour++;
            return ((hour % 24) + 24) % 24;
        }

        public void ResetSkip()
        {
            IsSkippingToTime = false;
            playerRb = null;
        }

        public void ToggleSkipToHour(int targetHour, Transform player)
        {
            int normalizedTarget = ((targetHour % 24) + 24) % 24;

            if (IsSkippingToTime)
            {
                if (TargetSkipHour == normalizedTarget)
                {
                    StopSkipToTime(false);
                    return;
                }

                // Switch target hour mid-skip without unlocking player
                TargetSkipHour = normalizedTarget;
                leftStartingTargetHour = GetCurrentHour() != TargetSkipHour;
                if (subtitleString != null)
                    subtitleString.Value = string.Format("<color=#DC143C>Skipping to {0:00}:00 (character locked)...</color>", TargetSkipHour);
                return;
            }

            if (TimeScale == null || Hours == null)
                return;

            TargetSkipHour = normalizedTarget;
            savedSunTimescale = TimeScale.Value > 2f ? TimeScale.Value : 600f;
            leftStartingTargetHour = GetCurrentHour() != TargetSkipHour;

            if (player != null)
            {
                lockedPlayerPos = player.position;
                playerRb = player.GetComponent<Rigidbody>();
                if (playerRb != null)
                {
                    playerRb.velocity = Vector3.zero;
                    playerRb.angularVelocity = Vector3.zero;
                }
            }

            if (playerStop != null)
                playerStop.Value = true;

            TimeScale.Value = FastSkipTimescale;
            IsSkippingToTime = true;

            if (subtitleString != null)
                subtitleString.Value = string.Format("<color=#DC143C>Skipping to {0:00}:00 (character locked)...</color>", TargetSkipHour);
        }

        public void UpdateTimeSkip(Transform player)
        {
            if (!IsSkippingToTime)
                return;

            if (TimeScale == null || Hours == null)
            {
                StopSkipToTime(false);
                return;
            }

            // Lock player position & velocity each frame while Sun FSM fast-forwards to prevent CTD/physics glitches
            if (player != null)
            {
                player.position = lockedPlayerPos;
                if (playerRb != null)
                {
                    playerRb.velocity = Vector3.zero;
                    playerRb.angularVelocity = Vector3.zero;
                }
            }

            if (playerStop != null)
                playerStop.Value = true;

            int currentHour = GetCurrentHour();
            if (!leftStartingTargetHour)
            {
                if (currentHour != TargetSkipHour)
                    leftStartingTargetHour = true;
                return;
            }

            if (currentHour == TargetSkipHour)
            {
                StopSkipToTime(true);
            }
        }

        private void StopSkipToTime(bool reachedTarget)
        {
            IsSkippingToTime = false;

            if (TimeScale != null)
                TimeScale.Value = savedSunTimescale > 2f ? savedSunTimescale : 600f;

            if (playerStop != null)
                playerStop.Value = false;

            if (subtitleString != null)
                subtitleString.Value = reachedTarget
                    ? string.Format("<color=#4ADE80>Skipped to {0:00}:00</color>", TargetSkipHour)
                    : "<color=#9C9CA8>Time skip cancelled</color>";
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
    }
}
