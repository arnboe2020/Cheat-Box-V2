using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BetterCheatBoxNamespace.Core;
using BetterCheatBoxNamespace.Features;
using BetterCheatBoxNamespace.Models;
using BetterCheatBoxNamespace.UI;
using BetterCheatboxV2.Features;
using BetterCheatboxV2.UI;
using CheatBoxV2.Features;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using MSCLoader;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterCheatBoxNamespace
{
    /// <summary>
    /// Cheat Box V2 entry point targeting MSCLoader 1.4.2 and .NET Framework 3.5.
    /// </summary>
    public class BetterCheatBox : Mod
    {
        public override string ID => "CheatBoxV2";
        public override string Name => "Cheat Box V2";
        public override string Author => "ELS";
        public override string Version => "1.1.7";

        // MSCLoader 1.4.2 Keybinds & Settings
        private SettingsKeybind guiKeybind;
        private SettingsKeybind tuningHudBind;
        private SettingsKeybind screenshotBind;
        private SettingsKeybind flyForward;
        private SettingsKeybind flyBack;
        private SettingsKeybind flyLeft;
        private SettingsKeybind flyRight;
        private SettingsKeybind flyAscend;
        private SettingsKeybind flyDescend;

        private SettingsSliderInt upscaleSetting;
        private SettingsCheckBox animatedIconSetting;
        private static IconAnimator iconAnimator;

        // Feature Managers & Windows
        private readonly TeleportManager teleportManager = new TeleportManager();
        private readonly PlayerCheatsManager playerCheats = new PlayerCheatsManager();
        private readonly WorldToolsManager worldTools = new WorldToolsManager();
        private readonly KeysManager keysManager = new KeysManager();
        private readonly VehicleTuningManager tuningManager = new VehicleTuningManager();
        private readonly MainCheatWindow mainWindow = new MainCheatWindow();
        private readonly TuningWindow tuningWindow = new TuningWindow();
        private readonly StrutGuideWindow strutGuideWindow = new StrutGuideWindow();

        // Input locking while cheat menu is open
        private bool guiShow;
        private FsmBool playerInMenu;
        private GetMouseButtonDown leftAction;
        private GetMouseButtonDown rightAction;

        public override void ModSetup()
        {
            SetupFunction(Setup.OnMenuLoad, Mod_OnMenuLoad);
            SetupFunction(Setup.OnLoad, Mod_OnLoad);
            SetupFunction(Setup.OnGUI, Mod_OnGUI);
            SetupFunction(Setup.Update, Mod_Update);
            SetupFunction(Setup.ModSettings, Mod_Settings);
            SetupFunction(Setup.ModSettingsLoaded, Mod_SettingsLoaded);
        }

        private void Mod_OnMenuLoad()
        {
            tuningManager.Reset();
            keysManager.Reset();
            worldTools.ResetSkip();
            CheatBoxV2.Features.SilentUpdateChecker.CheckInMenu(Version);
        }

        private void Mod_Settings()
        {
            guiKeybind = Keybind.Add("ShowGUI", "Show Cheat GUI", KeyCode.K);
            tuningHudBind = Keybind.Add("TuningHUD", "Toggle F9 Tuning Monitor", KeyCode.F9);
            screenshotBind = Keybind.Add("screenshot", "Screenshot keybind", KeyCode.LeftAlt, KeyCode.LeftControl);

            flyForward = Keybind.Add("FlyMoveF", "Fly forwards", KeyCode.W);
            flyBack = Keybind.Add("FlyMoveB", "Fly backwards", KeyCode.S);
            flyLeft = Keybind.Add("FlyMoveL", "Fly left", KeyCode.A);
            flyRight = Keybind.Add("FlyMoveR", "Fly right", KeyCode.D);
            flyAscend = Keybind.Add("FlyMoveU", "Fly up", KeyCode.Space);
            flyDescend = Keybind.Add("FlyMoveD", "Fly down", KeyCode.LeftShift);

            upscaleSetting = Settings.AddSlider("superSize", "Upscale modifier", 1, 10, 1, UpdateUpscale);
            animatedIconSetting = Settings.AddCheckBox("BCBAnimatedIcon", "Enable animated icon (Close menu to update)", true, UpdateAnimatedIcon);

            byte[] iconBytes = GetResource("BetterCheatBox.BetterCheatBoxIcon.png");
            if (iconBytes != null)
                GetType().GetProperty("Icon")?.SetValue(this, iconBytes, null);
        }

        private void Mod_SettingsLoaded()
        {
            UpdateUpscale();
            UpdateAnimatedIcon();
        }

        private void Mod_OnLoad()
        {
            // Single-pass index of scene transforms replaces repeated FindObjectsOfTypeAll LINQ scans
            Transform[] allObjects = Resources.FindObjectsOfTypeAll<Transform>();
            Dictionary<string, Transform> sceneIndex = Extensions.BuildTransformIndex(allObjects);

            playerInMenu = FsmVariables.GlobalVariables.GetFsmBool("PlayerInMenu");

            GameObject handGo = GameObject.Find("PLAYER/Pivot/AnimPivot/Camera/FPSCamera/1Hand_Assemble/Hand");
            if (handGo != null)
            {
                PlayMakerFSM handFsm = handGo.transform.FindFsm();
                if (handFsm != null && handFsm.FsmStates.Length > 1 && handFsm.FsmStates[1].Actions.Length > 5)
                {
                    leftAction = handFsm.FsmStates[1].Actions[4] as GetMouseButtonDown;
                    rightAction = handFsm.FsmStates[1].Actions[5] as GetMouseButtonDown;
                }
            }

            playerCheats.Initialize(sceneIndex);
            teleportManager.Initialize(playerCheats.Player, sceneIndex);
            worldTools.Initialize(sceneIndex);
            keysManager.Initialize();
            tuningManager.Initialize();
            mainWindow.InitializeLayout();
        }

        private void Mod_Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && guiShow)
                GuiToggle(true);

            if (guiKeybind != null && guiKeybind.GetKeybindDown())
                GuiToggle();

            if (tuningHudBind != null && tuningHudBind.GetKeybindDown())
                tuningWindow.IsOpen = !tuningWindow.IsOpen;

            if (screenshotBind != null && screenshotBind.GetKeybindDown())
                playerCheats.TakeScreenshot();

            if (playerCheats.FlyMode)
                playerCheats.HandleFlyMovement(flyForward, flyBack, flyLeft, flyRight, flyAscend, flyDescend);

            worldTools.UpdateTimeSkip(playerCheats.Player);
            if (worldTools.IsSkippingToTime)
                playerCheats.ZeroNeeds();

            playerCheats.Update();
            tuningManager.Update(tuningWindow.IsOpen || strutGuideWindow.IsOpen);
        }

        private void Mod_OnGUI()
        {
            if (guiShow)
            {
                mainWindow.Draw(
                    Version,
                    teleportManager,
                    playerCheats,
                    worldTools,
                    keysManager,
                    tuningManager,
                    tuningWindow,
                    strutGuideWindow,
                    screenshotBind);
            }

            if (tuningWindow.IsOpen)
                tuningWindow.Draw(tuningManager, strutGuideWindow);

            if (strutGuideWindow.IsOpen)
                strutGuideWindow.Draw();
        }

        public void GuiToggle(bool justHide = false)
        {
            guiShow = !justHide && !guiShow;
            if (playerInMenu != null)
                playerInMenu.Value = guiShow;

            if (leftAction != null && rightAction != null)
            {
                leftAction.button = !guiShow ? MouseButton.Left : MouseButton.None;
                rightAction.button = !guiShow ? MouseButton.Right : MouseButton.None;
            }
        }

        /// <summary>
        /// Public API for external mods to register additional teleport targets.
        /// </summary>
        public void AddLocation(TPMeToObject location)
        {
            teleportManager.AddLocation(location);
        }

        /// <summary>
        /// Public API for external mods (e.g. Loppe House) to register a PlayMaker Global Int key.
        /// </summary>
        public void RegisterGlobalFsmKey(string displayName, string globalFsmIntName)
        {
            keysManager.RegisterGlobalFsmKey(displayName, globalFsmIntName);
        }

        /// <summary>
        /// Public API for external mods to register a PlayMaker Global Bool key.
        /// </summary>
        public void RegisterGlobalFsmBoolKey(string displayName, string globalFsmBoolName)
        {
            keysManager.RegisterGlobalFsmBoolKey(displayName, globalFsmBoolName);
        }

        /// <summary>
        /// Public API for external mods to register a custom callback-driven key toggle.
        /// </summary>
        public void RegisterCustomKey(string displayName, Func<bool> isOwnedGetter, Action<bool> setOwnedSetter)
        {
            keysManager.RegisterCustomKey(displayName, isOwnedGetter, setOwnedSetter);
        }

        private void UpdateUpscale()
        {
            if (upscaleSetting != null)
                playerCheats.Upscale = upscaleSetting.GetValue();
        }

        private void UpdateAnimatedIcon()
        {
            if (animatedIconSetting == null)
                return;

            if (animatedIconSetting.GetValue())
            {
                if (iconAnimator == null)
                {
                    LayoutElement modElement = Resources.FindObjectsOfTypeAll<LayoutElement>()
                        .FirstOrDefault(x => x.gameObject.name == "ModElement");
                    if (modElement != null)
                        iconAnimator = modElement.gameObject.AddComponent<IconAnimator>();
                }
            }
            else if (iconAnimator != null)
            {
                Object.Destroy(iconAnimator);
            }
        }

        private byte[] GetResource(string resourceName)
        {
            using (Stream stream = GetType().Assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    return null;

                int totalLength = (int)stream.Length;
                byte[] imageData = new byte[totalLength];
                int offset = 0;
                while (offset < totalLength)
                {
                    int read = stream.Read(imageData, offset, totalLength - offset);
                    if (read <= 0)
                        break;
                    offset += read;
                }
                return imageData;
            }
        }
    }
}
