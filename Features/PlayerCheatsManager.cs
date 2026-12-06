using System;
using System.Collections.Generic;
using System.IO;
using BetterCheatBoxNamespace.Core;
using HutongGames.PlayMaker;
using MSCLoader;
using UnityEngine;

namespace BetterCheatBoxNamespace.Features
{
    /// <summary>
    /// Handles player needs, Godmode, money, police toggles, noclip/fly, pause, save, and screenshots.
    /// </summary>
    public class PlayerCheatsManager
    {
        public Transform Player { get; private set; }
        public Transform FpsCam { get; private set; }

        // Needs & Godmode
        public bool NeedsActive = true;
        public bool GodMode;
        public FsmFloat Fatigue { get; private set; }
        public FsmFloat[] NeedVariables { get; private set; }
        private FsmFloat playerHealth;
        private FsmBool playerDead;
        private GameObject deathController;
        private PlayMakerFSM[] deathFsms;

        // Money
        public FsmFloat Money { get; private set; }

        // Police
        public GameObject CopController { get; private set; }
        public GameObject CopsAtHome { get; private set; }

        // Flight / Pause / Screenshot
        public bool Paused { get; private set; }
        public bool FlyMode { get; private set; }
        public bool DoResetNoClip;
        public float FlySpeed = 10f;
        public float PreviousTimeScale = 1f;
        public int Upscale = 1;

        private readonly List<Collider> notEnabledColliders = new List<Collider>();
        private FsmString subtitleString;
        private FsmString playerCurrentVehicle;
        private int screenshotCount;

        public void Initialize(Dictionary<string, Transform> sceneIndex)
        {
            GameObject playerGo = GameObject.Find("PLAYER");
            Player = playerGo != null ? playerGo.transform : null;

            GameObject camGo = GameObject.Find("FPSCamera");
            FpsCam = camGo != null ? camGo.transform : null;

            NeedVariables = new FsmFloat[]
            {
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerFatigue"),
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerDirtiness"),
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerDrunk"),
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerHunger"),
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerThirst"),
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerUrine"),
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerStress"),
                FsmVariables.GlobalVariables.FindFsmFloat("PlayerStressRate")
            };

            Money = FsmVariables.GlobalVariables.GetFsmFloat("PlayerMoney");
            Fatigue = FsmVariables.GlobalVariables.GetFsmFloat("PlayerFatigue");
            playerHealth = FsmVariables.GlobalVariables.FindFsmFloat("PlayerHealth");
            playerDead = FsmVariables.GlobalVariables.FindFsmBool("PlayerDead");
            playerCurrentVehicle = PlayMakerGlobals.Instance.Variables.FindFsmString("PlayerCurrentVehicle");
            subtitleString = PlayMakerGlobals.Instance.Variables.FindFsmString("GUIsubtitle");

            // Bind death system for Godmode
            GameObject systemsDeath = GameObject.Find("Systems/Death");
            if (systemsDeath == null)
                systemsDeath = GameObject.Find("Death");
            Transform deathT;
            if (systemsDeath == null && sceneIndex != null && sceneIndex.TryGetValue("Death", out deathT) && deathT != null)
                systemsDeath = deathT.gameObject;

            deathController = systemsDeath;
            if (deathController != null)
                deathFsms = deathController.GetComponents<PlayMakerFSM>();

            // Police
            GameObject policeGo = GameObject.Find("TRAFFIC/Police");
            if (policeGo != null)
            {
                CopController = policeGo.transform.childCount > 0
                    ? policeGo.transform.GetChild(0).gameObject
                    : policeGo;
            }

            Transform copsT;
            if (sceneIndex != null && sceneIndex.TryGetValue("COPS", out copsT) && copsT != null)
                CopsAtHome = copsT.gameObject;
        }

        public void ToggleNeeds()
        {
            if (NeedVariables == null)
                return;

            NeedsActive = !NeedsActive;
            if (!NeedsActive)
                ZeroNeeds();
        }

        public void SetFullFatigue()
        {
            if (Fatigue == null)
                return;

            if (GodMode)
                SetGodMode(false);

            NeedsActive = true;
            Fatigue.Value = 100f;
        }

        public void ToggleGodMode()
        {
            SetGodMode(!GodMode);
        }

        public void SetGodMode(bool enabled)
        {
            GodMode = enabled;

            if (deathController != null)
                deathController.SetActive(!enabled);

            if (deathFsms != null)
            {
                for (int i = 0; i < deathFsms.Length; i++)
                {
                    if (deathFsms[i] != null)
                        deathFsms[i].enabled = !enabled;
                }
            }

            if (enabled)
            {
                ZeroNeeds();
                if (playerHealth != null)
                    playerHealth.Value = 100f;
                if (playerDead != null)
                    playerDead.Value = false;
            }

            if (subtitleString != null)
                subtitleString.Value = enabled
                    ? "<color=#DC143C>Godmode: ON</color>"
                    : "<color=#9C9CA8>Godmode: OFF</color>";
        }

        public void Update()
        {
            if (GodMode)
            {
                ZeroNeeds();
                if (playerHealth != null)
                    playerHealth.Value = 100f;
                if (playerDead != null)
                    playerDead.Value = false;
            }
            else if (!NeedsActive)
            {
                ZeroNeeds();
            }
        }

        private void ZeroNeeds()
        {
            if (NeedVariables == null)
                return;

            for (int i = 0; i < NeedVariables.Length; i++)
            {
                if (NeedVariables[i] != null)
                    NeedVariables[i].Value = 0f;
            }
        }

        public void SaveAndExitToMenu()
        {
            PlayMakerFSM.BroadcastEvent("SAVEGAME");
            // Unity 5.0.0f4 (My Summer Car engine) uses Application.LoadLevel
            Application.LoadLevel("MainMenu");
        }

        public void TakeScreenshot()
        {
            string picturesDir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) + "/";
            string path = picturesDir + "MSC_mod_pic.png";

            while (File.Exists(path))
            {
                screenshotCount++;
                path = string.Format("{0}MSC_mod_pic{1}.png", picturesDir, screenshotCount);
            }

            // Unity 5.0.0f4 native screenshot API
            Application.CaptureScreenshot(path, Upscale);
        }

        public void ToggleNoClip()
        {
            FlyMode = !FlyMode;
            if (Player == null)
                return;

            try
            {
                Collider[] colliders = Player.GetComponents<Collider>();
                bool inVehicle = playerCurrentVehicle != null && !string.IsNullOrEmpty(playerCurrentVehicle.Value);

                for (int i = 0; i < colliders.Length; i++)
                {
                    Collider col = colliders[i];
                    if (col == null) continue;

                    if (inVehicle)
                    {
                        if (FlyMode)
                        {
                            if (!col.enabled && !notEnabledColliders.Contains(col))
                                notEnabledColliders.Add(col);
                            col.enabled = false;
                        }
                        else if (!notEnabledColliders.Contains(col))
                        {
                            col.enabled = true;
                        }
                    }
                    else
                    {
                        col.enabled = !FlyMode;
                    }
                }
            }
            catch
            {
                // Ignore collider edge-case errors during vehicle transitions
            }
        }

        public void TogglePause()
        {
            Paused = !Paused;
            if (Paused)
            {
                PreviousTimeScale = Time.timeScale;
                if (!FlyMode)
                {
                    ToggleNoClip();
                    DoResetNoClip = true;
                }
            }
            else if (DoResetNoClip && FlyMode)
            {
                ToggleNoClip();
                DoResetNoClip = false;
            }

            Time.timeScale = !Paused ? PreviousTimeScale : 0.00001f;
            if (subtitleString != null)
                subtitleString.Value = Paused ? "<color=orange>Paused</color>" : "<color=red>Unpaused</color>";
        }

        public void HandleFlyMovement(
            SettingsKeybind flyForward,
            SettingsKeybind flyBack,
            SettingsKeybind flyLeft,
            SettingsKeybind flyRight,
            SettingsKeybind flyAscend,
            SettingsKeybind flyDescend)
        {
            if (Player == null || FpsCam == null)
                return;

            float mouseRotation = Input.mouseScrollDelta.y;
            if (mouseRotation != 0f)
            {
                bool slowMove = Input.GetKey(KeyCode.LeftControl);
                FlySpeed += mouseRotation * FlySpeed / (slowMove ? 20f : 5f);
                FlySpeed = Mathf.Clamp(FlySpeed, 0.1f, 500f);

                if (subtitleString != null)
                {
                    string color = mouseRotation > 0f ? "orange" : "red";
                    string fineTag = slowMove ? " (<i>fine</i>)" : string.Empty;
                    subtitleString.Value = string.Format("Fly speed: <color={0}>{1}</color>{2}", color, Math.Round(FlySpeed, 2), fineTag);
                }
            }

            float step = FlySpeed * Time.unscaledDeltaTime;

            if (flyForward.GetKeybind())
                Player.Translate(FpsCam.forward * step, Space.World);
            if (flyBack.GetKeybind())
                Player.Translate(FpsCam.forward * -step, Space.World);
            if (flyLeft.GetKeybind())
                Player.Translate(FpsCam.right * -step, Space.World);
            if (flyRight.GetKeybind())
                Player.Translate(FpsCam.right * step, Space.World);
            if (flyAscend.GetKeybind())
                Player.Translate(FpsCam.up * step, Space.World);
            if (flyDescend.GetKeybind())
                Player.Translate(FpsCam.up * -step, Space.World);
        }
    }
}
