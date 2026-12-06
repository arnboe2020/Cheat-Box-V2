using System;
using System.Globalization;
using System.Reflection;
using BetterCheatBoxNamespace.Features;
using BetterCheatBoxNamespace.Models;
using BetterCheatboxV2.Features;
using BetterCheatboxV2.Models;
using BetterCheatboxV2.UI;
using MSCLoader;
using UnityEngine;

namespace BetterCheatBoxNamespace.UI
{
    /// <summary>
    /// Modernized Crimson Red & Black IMGUI window for BetterCheatBox.
    /// </summary>
    public class MainCheatWindow
    {
        private enum SideMenuTab
        {
            None = -1,
            Timescaler = 0,
            Keys = 1,
            SpawnObjects = 2
        }

        private Rect guiBox;
        private Rect sideGuiBox;
        private float titleSize;
        private float subtitleSize;

        private GUILayoutOption[] colButtonWidth;
        private GUILayoutOption[] subButtonWidth;

        private SideMenuTab activeSideTab = SideMenuTab.None;
        private Vector2 subMenuScroll;

        // Safe text input buffers (avoids float.Parse crashes on partial input)
        private string moneyInput = "0";
        private string timeScaleInput = "600";
        private string physicsScaleInput = "1";
        private string cachedScreenshotText;

        private static readonly string[] DayNames = new string[]
        {
            "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"
        };

        public void InitializeLayout()
        {
            float width = Mathf.Min(Screen.width / 2.6f, Screen.height / 1.15f - 120f);
            width = Mathf.Max(540f, width);
            float height = Mathf.Min(Screen.height / 1.18f, width + 180f);
            height = Mathf.Max(500f, height);

            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;
            guiBox = new Rect(x, y, width, height);

            float sideWidth = Mathf.Max(230f, Screen.width / 6.2f);
            sideGuiBox = new Rect(guiBox.xMax + 10f, guiBox.y, sideWidth, guiBox.height);

            titleSize = Mathf.Clamp(guiBox.width / 24f, 18f, 26f);
            subtitleSize = Mathf.Clamp(guiBox.width / 42f, 11f, 14f);

            float colBtnW = (guiBox.width - 56f) / 3f;
            colButtonWidth = new GUILayoutOption[] { GUILayout.Width(colBtnW) };
            subButtonWidth = new GUILayoutOption[] { GUILayout.Width(sideWidth - 44f) };
        }

        public void Draw(
            string version,
            TeleportManager teleport,
            PlayerCheatsManager playerCheats,
            WorldToolsManager worldTools,
            VehicleTuningManager tuningManager,
            TuningWindow tuningWindow,
            SettingsKeybind screenshotBind)
        {
            CheatUITheme.EnsureInitialized();

            DrawMainPanel(version, teleport, playerCheats, worldTools, tuningManager, tuningWindow, screenshotBind);
            DrawSideSubmenu(playerCheats, worldTools);
        }

        private void DrawMainPanel(
            string version,
            TeleportManager teleport,
            PlayerCheatsManager playerCheats,
            WorldToolsManager worldTools,
            VehicleTuningManager tuningManager,
            TuningWindow tuningWindow,
            SettingsKeybind screenshotBind)
        {
            GUILayout.BeginArea(guiBox, CheatUITheme.MainWindowStyle);
            GUILayout.BeginVertical();

            // Header
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label(
                string.Format("<size={0}><color=#F2F2F5>Cheat Box </color><color=#DC143C>V2</color></size> <size={1}><color=#9C9CA8>V{2}</color></size>",
                    (int)titleSize, (int)subtitleSize, version),
                CheatUITheme.MainHeaderTitleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Box(GUIContent.none, CheatUITheme.DividerStyle, GUILayout.ExpandWidth(true));

            // 3-Column Body
            GUILayout.BeginHorizontal();

            // Column 1: Teleport me to (Store, Repair shop, Drag strip, Loppe house)
            DrawTeleportColumn(teleport);

            GUILayout.Space(8f);

            // Column 2: Needs + Godmode, Money (20000mk / 500000mk / Custom), Police, System
            DrawPlayerColumn(playerCheats, screenshotBind);

            GUILayout.Space(8f);

            // Column 3: Tools & Tuning HUD [F9]
            DrawToolsColumn(worldTools, tuningManager, tuningWindow);

            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            GUILayout.Box(GUIContent.none, CheatUITheme.DividerStyle, GUILayout.ExpandWidth(true));
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label("<color=#9C9CA8>Crimson Edition  |  F9: Live Tuning Monitor  |  ESC: Close</color>", CheatUITheme.MutedLabelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void DrawTeleportColumn(TeleportManager teleport)
        {
            GUILayout.BeginVertical(CheatUITheme.PanelStyle, colButtonWidth);
            GUILayout.Label(string.Format("<size={0}>Teleport me to:</size>", (int)(subtitleSize + 1)), CheatUITheme.SectionTitleStyle);

            if (teleport.Locations != null)
            {
                for (int i = 0; i < teleport.Locations.Length; i++)
                {
                    TPMeToObject loc = teleport.Locations[i];
                    bool available = teleport.CanTeleport(loc);
                    GUIStyle style = available ? CheatUITheme.ButtonStyle : CheatUITheme.DisabledButtonStyle;

                    if (GUILayout.Button(string.Format("<size={0}>{1}</size>", (int)subtitleSize, loc.buttonName), style))
                    {
                        if (available)
                            teleport.TeleportPlayerTo(loc);
                    }
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();
        }

        private void DrawPlayerColumn(PlayerCheatsManager cheats, SettingsKeybind screenshotBind)
        {
            GUILayout.BeginVertical(CheatUITheme.PanelStyle, colButtonWidth);

            // Needs & Godmode
            GUILayout.Label(string.Format("<size={0}>Needs:</size>", (int)(subtitleSize + 1)), CheatUITheme.SectionTitleStyle);

            if (cheats.NeedVariables == null)
            {
                GUILayout.Button("Needs: not found", CheatUITheme.DisabledButtonStyle);
            }
            else
            {
                string needsLabel = string.Format("Needs: {0}", cheats.NeedsActive ? "ON" : "<color=#FF5566>OFF (Frozen)</color>");
                if (GUILayout.Button(needsLabel, cheats.NeedsActive ? CheatUITheme.ButtonStyle : CheatUITheme.ActiveButtonStyle))
                    cheats.ToggleNeeds();
            }

            if (cheats.Fatigue == null)
            {
                GUILayout.Button("Set full fatigue", CheatUITheme.DisabledButtonStyle);
            }
            else if (GUILayout.Button("Set full fatigue", CheatUITheme.ButtonStyle))
            {
                cheats.SetFullFatigue();
            }

            // Godmode button in the Needs section
            string godLabel = cheats.GodMode ? "Godmode: <color=#4ADE80>ON</color>" : "Godmode: OFF";
            if (GUILayout.Button(godLabel, cheats.GodMode ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle))
                cheats.ToggleGodMode();

            GUILayout.Space(8f);

            // Money (20000mk + 500000mk + custom)
            GUILayout.Label(string.Format("<size={0}>Money:</size>", (int)(subtitleSize + 1)), CheatUITheme.SectionTitleStyle);
            if (cheats.Money == null)
            {
                GUILayout.Button("Set 20000mk", CheatUITheme.DisabledButtonStyle);
                GUILayout.Button("Set 500000mk", CheatUITheme.DisabledButtonStyle);
            }
            else
            {
                if (GUILayout.Button("Set 20000mk", CheatUITheme.ButtonStyle))
                    cheats.Money.Value = 20000f;

                if (GUILayout.Button("Set 500000mk", CheatUITheme.ButtonStyle))
                    cheats.Money.Value = 500000f;

                GUILayout.BeginHorizontal();
                moneyInput = GUILayout.TextField(moneyInput, CheatUITheme.TextFieldStyle, GUILayout.ExpandWidth(true));
                float parsedMoney;
                bool validMoney = float.TryParse(moneyInput, NumberStyles.Float, CultureInfo.InvariantCulture, out parsedMoney);
                bool changed = validMoney && Math.Abs(cheats.Money.Value - parsedMoney) > 0.001f;

                if (GUILayout.Button("Apply", changed ? CheatUITheme.ActiveButtonStyle : CheatUITheme.DisabledButtonStyle, GUILayout.Width(58f)))
                {
                    if (changed)
                        cheats.Money.Value = parsedMoney;
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8f);

            // Police
            if (cheats.CopController == null)
                GUILayout.Button("Police: not found", CheatUITheme.DisabledButtonStyle);
            else if (GUILayout.Button(string.Format("Police: {0}", cheats.CopController.activeSelf ? "on road" : "off"),
                cheats.CopController.activeSelf ? CheatUITheme.ButtonStyle : CheatUITheme.ActiveButtonStyle))
                cheats.CopController.SetActive(!cheats.CopController.activeSelf);

            if (cheats.CopsAtHome == null)
                GUILayout.Button("Cops: not found", CheatUITheme.DisabledButtonStyle);
            else if (GUILayout.Button(string.Format("Cops: {0}", cheats.CopsAtHome.activeSelf ? "at home" : "off"),
                cheats.CopsAtHome.activeSelf ? CheatUITheme.ButtonStyle : CheatUITheme.ActiveButtonStyle))
                cheats.CopsAtHome.SetActive(!cheats.CopsAtHome.activeSelf);

            GUILayout.FlexibleSpace();

            // System Actions
            if (GUILayout.Button("Save game", CheatUITheme.ButtonStyle))
                cheats.SaveAndExitToMenu();

            if (GUILayout.Button(cheats.Paused ? "<color=#FF5566>Unpause</color>" : "Pause",
                cheats.Paused ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle))
                cheats.TogglePause();

            if (GUILayout.Button(string.Format("Noclip: {0}", cheats.FlyMode ? "<color=#4ADE80>ON</color>" : "OFF"),
                cheats.FlyMode ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle))
            {
                cheats.ToggleNoClip();
                cheats.DoResetNoClip = false;
            }

            if (screenshotBind != null)
            {
                if (cachedScreenshotText == null)
                    cachedScreenshotText = FormatKeybind(screenshotBind);
                GUILayout.Label("Screenshot: " + cachedScreenshotText, CheatUITheme.MutedLabelStyle);
            }

            GUILayout.EndVertical();
        }

        private void DrawToolsColumn(
            WorldToolsManager worldTools,
            VehicleTuningManager tuningManager,
            TuningWindow tuningWindow)
        {
            GUILayout.BeginVertical(CheatUITheme.PanelStyle, colButtonWidth);
            GUILayout.Label(string.Format("<size={0}>Tools:</size>", (int)(subtitleSize + 1)), CheatUITheme.SectionTitleStyle);

            if (GUILayout.Button("Timescaler", activeSideTab == SideMenuTab.Timescaler ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle))
                ToggleSideTab(SideMenuTab.Timescaler);

            if (worldTools.PlayerKeys == null)
                GUILayout.Button("Keys", CheatUITheme.DisabledButtonStyle);
            else if (GUILayout.Button("Keys", activeSideTab == SideMenuTab.Keys ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle))
                ToggleSideTab(SideMenuTab.Keys);

            if (worldTools.SpawnObjectList == null)
                GUILayout.Button("Spawn objects", CheatUITheme.DisabledButtonStyle);
            else if (GUILayout.Button("Spawn objects", activeSideTab == SideMenuTab.SpawnObjects ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle))
                ToggleSideTab(SideMenuTab.SpawnObjects);

            GUILayout.Space(12f);
            GUILayout.Label(string.Format("<size={0}>Tuning Monitor [F9]:</size>", (int)(subtitleSize + 1)), CheatUITheme.SectionTitleStyle);

            string hudState = tuningWindow.IsOpen ? "F9 Monitor: <color=#4ADE80>OPEN</color>" : "F9 Monitor: CLOSED";
            if (GUILayout.Button(hudState, tuningWindow.IsOpen ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle))
                tuningWindow.IsOpen = !tuningWindow.IsOpen;

            string guideLabel = tuningManager.GoalMode == TuningGoalMode.Inspection
                ? "Guide: Lindell Insp."
                : "Guide: Race / NOS";
            if (GUILayout.Button(guideLabel, CheatUITheme.ButtonStyle))
                tuningManager.ToggleGoalMode();

            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();
        }

        private void ToggleSideTab(SideMenuTab tab)
        {
            activeSideTab = (activeSideTab == tab) ? SideMenuTab.None : tab;
            subMenuScroll = Vector2.zero;
        }

        private void DrawSideSubmenu(PlayerCheatsManager playerCheats, WorldToolsManager worldTools)
        {
            if (activeSideTab == SideMenuTab.None)
                return;

            string title = activeSideTab == SideMenuTab.Timescaler
                ? "TimeScaler & Skips"
                : (activeSideTab == SideMenuTab.Keys ? "Keys" : "Spawn Objects");

            GUILayout.BeginArea(sideGuiBox, CheatUITheme.MainWindowStyle);
            GUILayout.BeginVertical();

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label(string.Format("<size={0}><color=#DC143C>{1}</color></size>", (int)(titleSize - 2), title), CheatUITheme.MainHeaderTitleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Box(GUIContent.none, CheatUITheme.DividerStyle, GUILayout.ExpandWidth(true));

            subMenuScroll = GUILayout.BeginScrollView(subMenuScroll, false, true);
            GUILayout.BeginVertical();

            switch (activeSideTab)
            {
                case SideMenuTab.Timescaler:
                    DrawTimescalerContent(worldTools);
                    break;
                case SideMenuTab.Keys:
                    DrawKeysContent(worldTools);
                    break;
                case SideMenuTab.SpawnObjects:
                    DrawSpawnObjectsContent(playerCheats, worldTools);
                    break;
            }

            GUILayout.EndVertical();
            GUILayout.EndScrollView();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void DrawTimescalerContent(WorldToolsManager world)
        {
            if (world.Hours != null && world.Minutes != null)
            {
                int hour = world.Hours.Value;
                if (world.SecondHour != null && world.SecondHour.Value)
                    hour++;
                hour %= 24;
                GUILayout.Label(string.Format("Time: {0:00}:{1:00}", hour, (int)world.Minutes.Value), CheatUITheme.HeaderStyle);
            }

            if (world.TimeScale != null)
            {
                if (GUILayout.Button("1 hour = 1 sec", CheatUITheme.ButtonStyle, subButtonWidth))
                    world.TimeScale.Value = 2f;

                if (GUILayout.Button("Default (5 min)", CheatUITheme.ButtonStyle, subButtonWidth))
                    world.TimeScale.Value = 600f;

                if (GUILayout.Button("1 hour = 1 hour", CheatUITheme.ButtonStyle, subButtonWidth))
                    world.TimeScale.Value = 7200f;

                GUILayout.BeginHorizontal(subButtonWidth);
                timeScaleInput = GUILayout.TextField(timeScaleInput, CheatUITheme.TextFieldStyle, GUILayout.ExpandWidth(true));
                float parsedTs;
                bool validTs = float.TryParse(timeScaleInput, NumberStyles.Float, CultureInfo.InvariantCulture, out parsedTs);
                bool tsChanged = validTs && Math.Abs(world.TimeScale.Value - parsedTs) > 0.001f;

                if (GUILayout.Button("Apply", tsChanged ? CheatUITheme.ActiveButtonStyle : CheatUITheme.DisabledButtonStyle, GUILayout.Width(56f)))
                {
                    if (tsChanged)
                        world.TimeScale.Value = parsedTs;
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8f);
            GUILayout.Label("Skips:", CheatUITheme.SectionTitleStyle);

            if (GUILayout.Button("Skip uncle", CheatUITheme.ButtonStyle, subButtonWidth))
                world.SkipUncle();

            if (world.OrderFsm != null && GUILayout.Button("Skip post order", CheatUITheme.ButtonStyle, subButtonWidth))
                world.SkipPostOrder();

            if (world.WorkOrderFsm != null && GUILayout.Button("Skip repair work", CheatUITheme.ButtonStyle, subButtonWidth))
                world.SkipRepairWork();

            if (world.KiljuTime != null && GUILayout.Button("Skip kilju wait", CheatUITheme.ButtonStyle, subButtonWidth))
                world.SkipKiljuWait();

            if (world.Day != null)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Day:", CheatUITheme.SectionTitleStyle);
                for (int i = 0; i < DayNames.Length; i++)
                {
                    int dayValue = i + 1;
                    bool isCurrent = world.Day.Value == dayValue;
                    if (GUILayout.Button(DayNames[i], isCurrent ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle, subButtonWidth))
                        world.Day.Value = dayValue;
                }
            }

            if (world.CloudFsm != null)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Weather:", CheatUITheme.SectionTitleStyle);
                if (GUILayout.Button("Randomize", CheatUITheme.ButtonStyle, subButtonWidth))
                    world.RandomizeWeather();
            }

            if (world.InventoryFsm != null)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Store:", CheatUITheme.SectionTitleStyle);
                if (GUILayout.Button("Restock", CheatUITheme.ButtonStyle, subButtonWidth))
                    world.RestockStore();
            }

            GUILayout.Space(8f);
            GUILayout.Label(string.Format("Physics speed: {0:0.##}x", Time.timeScale), CheatUITheme.SectionTitleStyle);

            if (GUILayout.Button("Double (2x)", CheatUITheme.ButtonStyle, subButtonWidth))
                Time.timeScale = 2f;
            if (GUILayout.Button("Default (1x)", CheatUITheme.ButtonStyle, subButtonWidth))
                Time.timeScale = 1f;
            if (GUILayout.Button("Slow (0.25x)", CheatUITheme.ButtonStyle, subButtonWidth))
                Time.timeScale = 0.25f;

            GUILayout.BeginHorizontal(subButtonWidth);
            physicsScaleInput = GUILayout.TextField(physicsScaleInput, CheatUITheme.TextFieldStyle, GUILayout.ExpandWidth(true));
            float parsedPhys;
            bool validPhys = float.TryParse(physicsScaleInput, NumberStyles.Float, CultureInfo.InvariantCulture, out parsedPhys) && parsedPhys > 0f;
            bool physChanged = validPhys && Math.Abs(Time.timeScale - parsedPhys) > 0.001f;

            if (GUILayout.Button("Apply", physChanged ? CheatUITheme.ActiveButtonStyle : CheatUITheme.DisabledButtonStyle, GUILayout.Width(56f)))
            {
                if (physChanged)
                    Time.timeScale = parsedPhys;
            }
            GUILayout.EndHorizontal();
        }

        private void DrawKeysContent(WorldToolsManager world)
        {
            if (world.PlayerKeys == null)
                return;

            for (int i = 0; i < world.PlayerKeys.Length; i++)
            {
                PlayerKey key = world.PlayerKeys[i];
                if (key.keyValue == null)
                {
                    GUILayout.Button(key.buttonName + ": N/A", CheatUITheme.DisabledButtonStyle, subButtonWidth);
                    continue;
                }

                bool owned = key.keyValue.Value > 0;
                string label = string.Format("{0}: {1}", key.buttonName, owned ? "<color=#4ADE80>YES</color>" : "NO");
                if (GUILayout.Button(label, owned ? CheatUITheme.ActiveButtonStyle : CheatUITheme.ButtonStyle, subButtonWidth))
                    key.keyValue.Value = owned ? 0 : 1;
            }
        }

        private void DrawSpawnObjectsContent(PlayerCheatsManager cheats, WorldToolsManager world)
        {
            if (world.SpawnObjectList == null || world.SpawnObjectList.items == null)
                return;

            GUILayout.Label(string.Format("Spawn amount: {0}", world.SpawnAmount), CheatUITheme.LabelStyle);
            world.SpawnAmount = (int)GUILayout.HorizontalSlider(world.SpawnAmount, 1f, 40f, subButtonWidth);
            GUILayout.Space(6f);

            for (int i = 0; i < world.SpawnObjectList.items.Length; i++)
            {
                TPMeToObject item = world.SpawnObjectList.items[i];
                bool valid = item.transform != null || item.transforms != null;
                GUIStyle style = valid ? CheatUITheme.ButtonStyle : CheatUITheme.DisabledButtonStyle;

                if (GUILayout.Button(item.buttonName, style, subButtonWidth) && valid)
                    world.SpawnAtPlayer(item, cheats.Player);
            }
        }

        private static string FormatKeybind(SettingsKeybind bind)
        {
            if (bind == null)
                return "None";

            Type t = bind.GetType();
            MethodInfo modMethod = t.GetMethod("GetModifierValue");
            MethodInfo keyMethod = t.GetMethod("GetKeyValue") ?? t.GetMethod("GeyKeyValue") ?? t.GetMethod("GetKeybindValue");

            object modVal = modMethod != null ? modMethod.Invoke(bind, null) : null;
            object keyVal = keyMethod != null ? keyMethod.Invoke(bind, null) : null;

            string modStr = (modVal is KeyCode && (KeyCode)modVal != KeyCode.None) ? modVal + " + " : string.Empty;
            string keyStr = keyVal != null ? keyVal.ToString() : "Custom";
            return modStr + keyStr;
        }
    }
}
