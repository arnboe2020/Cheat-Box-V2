using System;
using System.Collections;
using System.Text.RegularExpressions;
using MSCLoader;
using UnityEngine;

namespace CheatBoxV2.Features
{
    /// <summary>
    /// Lightweight, silent update checker that runs once in the Main Menu.
    /// Reads the remote Version property directly from CheatBoxV2Mod.cs on GitHub
    /// and shows an optional prompt only when a newer version is available.
    /// </summary>
    public static class SilentUpdateChecker
    {
        private const string RemoteMainCsUrl = "https://raw.githubusercontent.com/arnboe2020/Cheat-Box-V2/main/CheatBoxV2Mod.cs";
        private const string ReleasesPageUrl = "https://github.com/arnboe2020/Cheat-Box-V2/releases";

        private static readonly Regex VersionRegex = new Regex(
            @"Version\s*=>\s*""([0-9]+\.[0-9]+\.[0-9]+)""",
            RegexOptions.Compiled);

        private static bool hasCheckedThisSession;

        public static void CheckInMenu(string currentVersion)
        {
            if (hasCheckedThisSession)
                return;

            hasCheckedThisSession = true;

            GameObject runnerGo = new GameObject("CheatBoxV2_UpdateChecker");
            UpdateCheckRunner runner = runnerGo.AddComponent<UpdateCheckRunner>();
            runner.Begin(currentVersion, RemoteMainCsUrl, ReleasesPageUrl);
        }

        private class UpdateCheckRunner : MonoBehaviour
        {
            public void Begin(string currentVersion, string mainCsUrl, string releasesUrl)
            {
                StartCoroutine(CheckRoutine(currentVersion, mainCsUrl, releasesUrl));
            }

            private IEnumerator CheckRoutine(string currentVersion, string mainCsUrl, string releasesUrl)
            {
                using (WWW www = new WWW(mainCsUrl))
                {
                    yield return www;

                    if (!string.IsNullOrEmpty(www.error) || string.IsNullOrEmpty(www.text))
                    {
                        Destroy(gameObject);
                        yield break;
                    }

                    Match match = VersionRegex.Match(www.text);
                    if (!match.Success)
                    {
                        Destroy(gameObject);
                        yield break;
                    }

                    string remoteText = match.Groups[1].Value;
                    Version remoteVer;
                    Version localVer;

                    if (TryParseVersion(remoteText, out remoteVer) &&
                        TryParseVersion(currentVersion, out localVer) &&
                        remoteVer > localVer)
                    {
                        ModUI.ShowYesNoMessage(
                            string.Format(
                                "A new version of Cheat Box V2 is available (V{0}).\nYou are running V{1}.\n\nOpen the GitHub releases page? (Updating is optional.)",
                                remoteText,
                                currentVersion),
                            "Cheat Box V2 - Update Available",
                            () => Application.OpenURL(releasesUrl));
                    }
                }

                Destroy(gameObject);
            }

            private static bool TryParseVersion(string raw, out Version parsed)
            {
                parsed = null;
                if (string.IsNullOrEmpty(raw))
                    return false;

                try
                {
                    parsed = new Version(raw.Trim());
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }
    }
}
