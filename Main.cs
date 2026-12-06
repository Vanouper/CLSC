using HarmonyLib;
using System.Reflection;
using UnityEngine;
using UnityModManagerNet;

namespace CLSC
{
    public static class Main
    {

        private static Harmony harmony;

        public static bool Enabled = true;
        public static bool PracticeMode = false;
        public static int ModeIndex = 0; // 0 = Curl (D→F→K→J)
        public static int Step = 0;

        public static int PracticeSubMode = 0; // 0 = Standard, 1 = Only Lethal Misinputs, 2 = Only No Checkpoints
        private static readonly string[] PracticeSubModeNames =
        {
            "Standard",
            "ONLY Checkpoints (Lethal Misinputs)",
            "ONLY Block Inputs (No Checkpoints)"
        };

        private static int savedCheckpointStep = 0;
        private static bool hasActiveSmartCheckpoint = false;
        public static bool SmartCheckpoints = true;
        private static States lastControllerState = States.None;

        private static string statusText = "";
        private static float statusTimer = 0f;

        // Guard so Input.GetKeyDown postfix doesn't consume keystrokes while CLSC is reading inputs
        private static bool isCheckingInput = false;

        private static string wipeConfirmText = "";
        private static string currentWipePin = UnityEngine.Random.Range(1000, 10000).ToString();

        private static readonly string[] PatternNames = new string[]
        {
            "Curl (D→F→K→J)",
            "Line (D→F→J→K)",
            "Anti-Line (D→K→J→F)",
            "Anti-Curl (D→J→K→F)",
            "Skip (D→J→F→K)",
            "Anti-Skip (D→K→F→J)"
        };

        private static readonly KeyCode[][] Patterns = new KeyCode[][]
        {
            new[] { KeyCode.D, KeyCode.F, KeyCode.K, KeyCode.J }, // Curl
            new[] { KeyCode.D, KeyCode.F, KeyCode.J, KeyCode.K }, // Line
            new[] { KeyCode.D, KeyCode.K, KeyCode.J, KeyCode.F }, // Anti-Line
            new[] { KeyCode.D, KeyCode.J, KeyCode.K, KeyCode.F }, // Anti-Curl
            new[] { KeyCode.D, KeyCode.J, KeyCode.F, KeyCode.K }, // Skip
            new[] { KeyCode.D, KeyCode.K, KeyCode.F, KeyCode.J }  // Anti-Skip
        };

        private static readonly Color GreenLanternTint = new Color(0.25f, 1f, 0.45f, 1f);

        private static string GetCurrentWorldKey()
        {
            if (!string.IsNullOrEmpty(scrController.currentWorldString))
                return scrController.currentWorldString.Split('-')[0];

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            return !string.IsNullOrEmpty(GCS.internalLevelName)
                ? GCS.internalLevelName.Split('-')[0]
                : (!string.IsNullOrEmpty(GCS.sceneToLoad) && GCS.sceneToLoad != "scnGame" && GCS.sceneToLoad != "scnLevelSelect"
                    ? GCS.sceneToLoad.Split('-')[0]
                    : activeScene.Split('-')[0]);
        }

        private static bool IsClscWorldCleared(string worldKey) =>
            !string.IsNullOrEmpty(worldKey) && PlayerPrefs.GetInt("CLSC_World_" + worldKey, 0) == 1;

        private static bool IsClscCustomCleared(string hash) =>
            !string.IsNullOrEmpty(hash) && PlayerPrefs.GetInt("CLSC_Custom_" + hash, 0) == 1;

        private static bool IsCurrentLevelClscCleared()
        {
            if (ADOBase.isCLSLevel)
            {
                string hash = (scnGame.instance != null && scnGame.instance.levelData != null)
                    ? scnGame.instance.levelData.Hash
                    : (ADOBase.customLevel != null && ADOBase.customLevel.levelData != null ? ADOBase.customLevel.levelData.Hash : null);
                return IsClscCustomCleared(hash);
            }
            return IsClscWorldCleared(GetCurrentWorldKey());
        }

        private static readonly System.Collections.Generic.Dictionary<int, Color> originalLightColors =
            new System.Collections.Generic.Dictionary<int, Color>();

        private static void TintPortalBlueLantern(WorldLightsDisplay lanterns, bool green)
        {
            if (lanterns == null || lanterns.lights == null || lanterns.lights.Length == 0)
                return;

            bool isCrystal = !(lanterns is WorldLightsDisplay_Lanterns);
            var renderers = lanterns.lights[0].GetComponentsInChildren<SpriteRenderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                int id = renderers[i].GetInstanceID();
                if (green)
                {
                    if (!originalLightColors.ContainsKey(id))
                        originalLightColors[id] = renderers[i].color;

                    // i == 0: outer lantern glass (Green)
                    // i == 1: solid inner white core (White)
                    // i >= 2: soft outer glow halo behind the lantern
                    Color greenWithOrigAlpha = new Color(GreenLanternTint.r, GreenLanternTint.g, GreenLanternTint.b, originalLightColors[id].a);
                    renderers[i].color = (!isCrystal && i == 1) ? Color.white : greenWithOrigAlpha;
                }
                else if (originalLightColors.TryGetValue(id, out Color origColor))
                {
                    renderers[i].color = origColor;
                }
            }
        }

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            modEntry.Logger.Log("This game is modded."); // Log Flag

            harmony = new Harmony(modEntry.Info.Id);
            modEntry.OnToggle = OnToggle;
            modEntry.OnUpdate = OnUpdate;
            modEntry.OnGUI = OnGUI;
            modEntry.OnFixedGUI = OnFixedGUI;

            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            if (value)
            {
                harmony.PatchAll(Assembly.GetExecutingAssembly());
                ShowStatus($"CLSC Loaded! (Currently {(Enabled ? "ON" : "OFF")})\nF7: Toggle ON/OFF | F8: CLSC Practice |\n F9: Change Mode | Q: Reset Cycle", 10f);
            }
            else
            {
                harmony.UnpatchAll(modEntry.Info.Id);
            }
            return true;
        }

        private static void ShowStatus(string msg, float duration = 1.5f)
        {
            statusText = msg;
            statusTimer = duration;
        }

        // Handles F7, F8, F9, and Q
        private static void OnUpdate(UnityModManager.ModEntry modEntry, float dt)
        {
            if (statusTimer > 0f)
                statusTimer -= dt;

            bool inGameworld = (scnGame.instance != null) || (ADOBase.controller != null && ADOBase.controller.gameworld);
            if (!inGameworld)
            {
                // F7: Toggle CLSC Restriction ON/OFF
                if (Input.GetKeyDown(KeyCode.F7))
                {
                    Enabled = !Enabled;
                    Step = 0;
                    ShowStatus("CLSC: " + (Enabled ? "ON" : "OFF"));
                }

                // F8: Toggle CLSC Practice Mode ON/OFF
                if (Input.GetKeyDown(KeyCode.F8))
                {
                    PracticeMode = !PracticeMode;
                    Step = 0;
                    ShowStatus("CLSC Practice: " + (PracticeMode ? "ON (View UMM for types)" : "OFF"));
                }

                // F9: Cycle through CLSC patterns
                if (Input.GetKeyDown(KeyCode.F9))
                {
                    ModeIndex = (ModeIndex + 1) % Patterns.Length;
                    Step = 0;
                    ShowStatus("Mode: " + PatternNames[ModeIndex]);
                }
            }

            // Q: Manually restart the cycle back to D
            if (Input.GetKeyDown(KeyCode.Q))
            {
                bool inActiveRun = scrController.instance != null && scrController.instance.gameworld && !scrController.instance.paused;
                if (!Enabled || PracticeMode || !inActiveRun)
                {
                    Step = 0;
                    ShowStatus("Cycle Reset → [D]");
                }
                else
                {
                    ShowStatus("Q is disabled during play! (Use Practice Mode to allow Q)");
                }
            }
        }
        // Draws popup in top-left corner of the screen
        private static void OnFixedGUI(UnityModManager.ModEntry modEntry)
        {
            if (statusTimer > 0f && !string.IsNullOrEmpty(statusText))
            {
                GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 18,
                    alignment = TextAnchor.UpperLeft
                };
                GUI.Box(new Rect(20, 20, 660, statusText.Contains("\n") ? 65 : 40), statusText, boxStyle);
            }
        }

        // Settings inside UMM's Ctrl+F10 menu
        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            bool inGameworld = ADOBase.controller != null && ADOBase.controller.gameworld;

            if (inGameworld)
            {
                GUILayout.Label("<color=#FFD166>CLSC Settings cannot be changed while in a level!</color>");
            }

            GUI.enabled = !inGameworld;

            Enabled = GUILayout.Toggle(Enabled, " Enable CLSC (F7)");
            PracticeMode = GUILayout.Toggle(PracticeMode, " CLSC Practice Mode (F8)");

            GUI.enabled = !inGameworld && PracticeMode;
            for (int i = 0; i < PracticeSubModeNames.Length; i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                if (GUILayout.Toggle(PracticeSubMode == i, " " + PracticeSubModeNames[i]))
                {
                    PracticeSubMode = i;
                }
                GUILayout.EndHorizontal();
            }

            GUI.enabled = !inGameworld && PracticeMode && PracticeSubMode != 2;
            SmartCheckpoints = GUILayout.Toggle(SmartCheckpoints, " Smart Checkpoints (Checkpoints start on correct key from a 0% run)");
            GUI.enabled = !inGameworld;

            GUILayout.Space(10);
            GUILayout.Label("<b>Current Pattern (F9):</b>");
            int newMode = GUILayout.SelectionGrid(ModeIndex, PatternNames, 2);
            if (newMode != ModeIndex)
            {
                ModeIndex = newMode;
                Step = 0;
            }
            GUILayout.Space(10);
            string worldKey = GetCurrentWorldKey();
            bool isOfficialWorld = inGameworld && ADOBase.isOfficialLevel && WorldData.dict.ContainsKey(worldKey);
            string customHash = (ADOBase.isCLSLevel && ADOBase.customLevel != null && ADOBase.customLevel.levelData != null)
                ? ADOBase.customLevel.levelData.Hash
                : null;
            bool isCustomLevel = inGameworld && !isOfficialWorld && !string.IsNullOrEmpty(customHash);

            bool canRevoke = isOfficialWorld || isCustomLevel;
            string targetLabel = isOfficialWorld ? $"World {worldKey}" : (isCustomLevel ? "Custom Level" : "None");

            GUI.enabled = canRevoke;
            if (GUILayout.Button($"Revoke CLSC Lantern ({targetLabel})", GUILayout.Width(280)))
            {
                if (isOfficialWorld)
                    PlayerPrefs.DeleteKey("CLSC_World_" + worldKey);
                else if (isCustomLevel)
                    PlayerPrefs.DeleteKey("CLSC_Custom_" + customHash);
                PlayerPrefs.Save();
            }
            GUI.enabled = true;

            GUILayout.Space(40);
            GUILayout.BeginHorizontal();

            bool unlockedWipe = wipeConfirmText.Trim() == currentWipePin;
            GUI.enabled = unlockedWipe;
            if (GUILayout.Button("<color=#FF4D4D>Wipe All CLSC Progress</color>", GUILayout.Width(280)))
            {
                WipeAllClscProgress();
                wipeConfirmText = "";
                currentWipePin = UnityEngine.Random.Range(1000, 10000).ToString(); // Reroll PIN
            }
            GUI.enabled = true;

            GUILayout.Space(5);
            wipeConfirmText = GUILayout.TextField(wipeConfirmText, GUILayout.Width(50));
            GUILayout.Label($"(type {currentWipePin} to unlock)", GUILayout.ExpandWidth(false));

            GUILayout.EndHorizontal();
        }
        private static int GetTileStartStep(int tapTileSeqID) => Mathf.Max(0, tapTileSeqID - 1) % 4;

        private static void SyncStartStepFromSceneLoad(bool showNotification)
        {
            if (!Enabled)
            {
                Step = 0;
                return;
            }

            int standingSeqID = 0;
            if (scrController.instance != null)
            {
                if (scrController.instance.currFloor != null)
                    standingSeqID = scrController.instance.currFloor.seqID;
                else
                    standingSeqID = Traverse.Create(scrController.instance).Field("currentSeqID").GetValue<int>();
            }

            int firstTapSeqID = standingSeqID + 1;

            if (UseSmartCheckpoints() && firstTapSeqID > 1)
            {
                savedCheckpointStep = GetTileStartStep(firstTapSeqID);
                hasActiveSmartCheckpoint = true;
                Step = savedCheckpointStep;

                if (showNotification)
                    ShowStatus($"Smart Start (Tile {firstTapSeqID}) → First Key: [{Patterns[ModeIndex][Step]}]", 2.5f);
            }
            else
            {
                savedCheckpointStep = 0;
                hasActiveSmartCheckpoint = false;
                Step = 0;
            }
        }

        private static bool ShouldBlockCheckpoints() => Enabled && (!PracticeMode || PracticeSubMode == 2);
        private static bool ShouldKillOnMisinput() => Enabled && (!PracticeMode || PracticeSubMode == 1);
        private static bool ShouldBlockInvalidInputs() => Enabled && PracticeMode && PracticeSubMode != 1;
        private static bool UseSmartCheckpoints() => Enabled && PracticeMode && PracticeSubMode != 2 && SmartCheckpoints;

        // Strip checkpoints when events are applied to floors in custom/CLS levels
        [HarmonyPatch(typeof(scnGame), "ApplyEventsToFloors", new[] {
            typeof(System.Collections.Generic.List<scrFloor>),
            typeof(ADOFAI.LevelData),
            typeof(scrLevelMaker),
            typeof(System.Collections.Generic.List<ADOFAI.LevelEvent>)
        })]
        public static class ClscBlockFloorCheckpointsPatch
        {
            static void Prefix(out bool __state)
            {
                __state = GCS.practiceMode;
                if (ShouldBlockCheckpoints()) GCS.practiceMode = true;
            }
            static void Postfix(bool __state) => GCS.practiceMode = __state;
        }

        // Hide checkpoint icons on Awake & UpdateIconSprite
        [HarmonyPatch(typeof(ffxCheckpoint), "Awake")]
        public static class ClscHideCheckpointAwakePatch
        {
            static void Postfix(ffxCheckpoint __instance)
            {
                if (ShouldBlockCheckpoints() && __instance.floor != null)
                {
                    __instance.floor.floorIcon = FloorIcon.None;
                    __instance.floor.UpdateIconSprite();
                }
            }
        }

        // Record next expected key when Smart Checkpoints are on
        [HarmonyPatch(typeof(ffxCheckpoint), "StartEffect")]
        public static class ClscSmartCheckpointTriggerPatch
        {
            static bool Prefix(ffxCheckpoint __instance)
            {
                if (ShouldBlockCheckpoints()) return false;

                if (UseSmartCheckpoints() && __instance != null && __instance.floor != null)
                {
                    int nextTileSeqID = __instance.floor.seqID + 1;
                    savedCheckpointStep = GetTileStartStep(nextTileSeqID);
                    hasActiveSmartCheckpoint = true;
                    ShowStatus($"Smart Checkpoint (Tile {nextTileSeqID}) → Next: [{Patterns[ModeIndex][savedCheckpointStep]}]", 1.5f);
                }
                return true;
            }
        }

        // Reset checkpoints when checkpoints are disabled
        [HarmonyPatch(typeof(scrController), "Awake")]
        public static class ClscResetCheckpointAwakePatch
        {
            static void Postfix()
            {
                if (ShouldBlockCheckpoints()) GCS.checkpointNum = 0;
            }
        }

        // Reset checkpoints on level rewind (restart) when checkpoints are disabled
        [HarmonyPatch(typeof(scrController), "Awake_Rewind")]
        public static class ClscResetCheckpointRewindPatch
        {
            static void Postfix()
            {
                if (ShouldBlockCheckpoints()) GCS.checkpointNum = 0;
            }
        }

        // Intercept D/F/J/K during active gameplay
        [HarmonyPatch(typeof(scrController), "Update")]
        public static class EnforceOrderPatch
        {
            static bool Prefix(scrController __instance)
            {
                if (!Enabled || __instance == null || __instance.paused || !__instance.gameworld)
                    return true;

                if (__instance.currentState != States.PlayerControl)
                {
                    lastControllerState = __instance.currentState;
                    return true;
                }

                // Exact frame gameplay begins (after intro/countdown/checkpoint spawn): sync Step to current tile
                if (lastControllerState != States.PlayerControl)
                {
                    lastControllerState = States.PlayerControl;
                    SyncStartStepFromSceneLoad(showNotification: true);
                }

                KeyCode expected = Patterns[ModeIndex][Step];
                KeyCode[] trackedKeys = { KeyCode.D, KeyCode.F, KeyCode.J, KeyCode.K };

                isCheckingInput = true;

                if (PracticeMode && Input.GetKeyDown(KeyCode.Q))
                    Step = 0;

                foreach (KeyCode key in trackedKeys)
                {
                    if (Input.GetKeyDown(key))
                    {
                        if (key == expected)
                        {
                            Step = (Step + 1) % 4;
                        }
                        else if (ShouldKillOnMisinput())
                        {
                            // planets go boom + custom death text
                            isCheckingInput = false;
                            Step = (UseSmartCheckpoints() && hasActiveSmartCheckpoint) ? savedCheckpointStep : 0;
                            string failMsg = $"Failed CLSC - {PatternNames[ModeIndex]}\nExpected {expected}, pressed {key}!";

                            scrPlayer player = Object.FindFirstObjectByType<scrPlayer>();
                            if (player != null)
                                player.Die(false, false, failMsg, true);

                            return false;
                        }
                    }
                }
                isCheckingInput = false;

                return true;
            }
        }

        // Block out-of-order keys when CLSC Practice is ON
        [HarmonyPatch(typeof(Input), "GetKeyDown", new[] { typeof(KeyCode) })]
        public static class BlockInvalidInputPatch
        {
            static void Postfix(KeyCode key, ref bool __result)
            {
                if (isCheckingInput || !__result || !Enabled || !ShouldBlockInvalidInputs())
                    return;

                if (scrController.instance == null || scrController.instance.paused || !scrController.instance.gameworld)
                    return;

                if (key == KeyCode.D || key == KeyCode.F || key == KeyCode.J || key == KeyCode.K)
                {
                    if (key != Patterns[ModeIndex][Step])
                        __result = false;
                }
            }
        }

        // Restrict gameplay inputs strictly to the DFJK keys
        [HarmonyPatch(typeof(RDInput), "GetMain")]
        public static class ClscKeyLimiterPatch
        {
            static bool Prefix(ButtonState state, ref int __result)
            {
                if (!Enabled || scrController.instance == null || scrController.instance.paused || !scrController.instance.gameworld || scrController.instance.currentState != States.PlayerControl)
                    return true; // Paused or in menus: let RDInput handle everything normally

                int count = 0;
                KeyCode[] dfjk = { KeyCode.D, KeyCode.F, KeyCode.J, KeyCode.K };

                isCheckingInput = true;
                foreach (KeyCode key in dfjk)
                {
                    bool pressed = (state == ButtonState.IsDown)
                        ? Input.GetKey(key)
                        : (state == ButtonState.WentUp ? Input.GetKeyUp(key) : Input.GetKeyDown(key));

                    if (pressed)
                    {
                        if (!ShouldBlockInvalidInputs() || key == Patterns[ModeIndex][Step])
                            count++;
                    }
                }
                isCheckingInput = false;

                __result = count;
                return false; // bypass non-DFJK keys & mouse clicks during play
            }
        }

        /// <summary>
        /// __2 targets the 3rd parameter of scrPlayer.Die (customDeathText) thru Harmony positional syntax, letting CLSC invade ADOFAI's native death screen text without having to make custom UI
        /// </summary>
        [HarmonyPatch(typeof(scrPlayer), "Die")]
        public static class PracticeDeathHintPatch
        {
            static void Prefix(ref string __2)
            {
                if (!Enabled || !PracticeMode || PracticeSubMode == 1) return;

                KeyCode nextKey = Patterns[ModeIndex][Step];
                __2 = $"CLSC Practice - {PatternNames[ModeIndex]}\nNext key was {nextKey}!";
            }
        }

        private static bool CanAwardClscClear()
        {
            if (!Enabled || PracticeMode || GCS.practiceMode || (ADOBase.controller != null && ADOBase.controller.noFail))
                return false;

            // Allow normal 1.0x and sped-up (>= 1.0x) Speed Trials, block slowed-down (< 1.0x) cheese
            if (GCS.speedTrialMode && GCS.currentSpeedTrial < 0.999f)
                return false;

            return true;
        }

        // Save CLSC clear ONLY when vanilla ADOFAI marks the full Official/DLC World complete (never on sub-levels like 1-1)
        [HarmonyPatch(typeof(scrController), "OnLandOnPortal")]
        public static class RecordClscOfficialClearPatch
        {
            static void Prefix()
            {
                if (!CanAwardClscClear())
                    return;

                if (ADOBase.isOfficialLevel && ADOBase.isBossLevel)
                {
                    string wKey = GetCurrentWorldKey();
                    if (WorldData.dict.ContainsKey(wKey))
                        SaveClscClearKey("CLSC_World_" + wKey);
                }
            }
        }

        // Save CLSC clear on Custom / Workshop Levels
        [HarmonyPatch(typeof(scrMistakesManager), "SaveCustom")]
        public static class RecordClscCustomClearPatch
        {
            static void Postfix(string hash, bool wonLevel)
            {
                if (!CanAwardClscClear() || !wonLevel || string.IsNullOrEmpty(hash))
                    return;

                if (!ADOBase.isCLSBossLevel)
                    return;

                SaveClscClearKey("CLSC_Custom_" + hash);
            }
        }

        private static void SaveClscClearKey(string fullKey)
        {
            PlayerPrefs.SetInt(fullKey, 1);

            string existing = PlayerPrefs.GetString("CLSC_AllKeys", "");
            var keys = new System.Collections.Generic.HashSet<string>(
                existing.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries)
            );
            if (keys.Add(fullKey))
                PlayerPrefs.SetString("CLSC_AllKeys", string.Join("|", keys));

            PlayerPrefs.Save();
        }

        private static void WipeAllClscProgress()
        {
            string existing = PlayerPrefs.GetString("CLSC_AllKeys", "");
            foreach (string key in existing.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries))
                PlayerPrefs.DeleteKey(key);

            // Also wipe all known official worlds from WorldData.dict just in case
            if (WorldData.dict != null)
            {
                foreach (string wKey in WorldData.dict.Keys)
                    PlayerPrefs.DeleteKey("CLSC_World_" + wKey);
            }

            PlayerPrefs.DeleteKey("CLSC_AllKeys");
            PlayerPrefs.Save();
        }

        // Tint Endscreen Blue Lantern green if CLSC cleared
        [HarmonyPatch(typeof(EndscreenLanterns), "Show")]
        public static class GreenEndscreenLanternPatch
        {
            private static string defaultBlueLanternText = null;

            static void Postfix(EndscreenLanterns __instance)
            {
                if (__instance == null || __instance.blueLantern == null)
                    return;

                if (__instance.blueLanternText != null && defaultBlueLanternText == null)
                    defaultBlueLanternText = __instance.blueLanternText.text;

                if (IsCurrentLevelClscCleared())
                {
                    __instance.blueLantern.color = GreenLanternTint;
                    if (__instance.blueLantern.transform.childCount > 1)
                    {
                        var glowImg = __instance.blueLantern.transform.GetChild(1).GetComponent<UnityEngine.UI.Image>();
                        if (glowImg != null) glowImg.color = Color.white;
                    }
                    if (__instance.blueLanternText != null)
                        __instance.blueLanternText.text = "CLSC Clear";
                }
                else if (__instance.blueLantern.color == GreenLanternTint)
                {
                    __instance.blueLantern.color = Color.white;
                    if (__instance.blueLanternText != null && defaultBlueLanternText != null)
                        __instance.blueLanternText.text = defaultBlueLanternText;
                }
            }
        }

        // Tint Official World Portal Blue Lantern green
        [HarmonyPatch(typeof(PortalSign), "UpdateLanterns")]
        public static class GreenPortalLanternPatch
        {
            static void Postfix(PortalSign __instance, string world)
            {
                TintPortalBlueLantern(__instance.lanterns, IsClscWorldCleared(world));
            }
        }

        /// <summary>
        /// UpdateStates() doesn't pass the hash directly, so we take it right before when ADOFAI queries Persistence.GetCustomWorldCompletion(hash) for the CLS
        /// </summary>
        private static string lastQueriedCustomHash = null;

        // Tint Workshop / CLS Level Browser Blue Lantern green
        [HarmonyPatch(typeof(Persistence), "GetCustomWorldCompletion")]
        public static class TrackCustomHashForClsPatch
        {
            static void Prefix(string hash)
            {
                if (!string.IsNullOrEmpty(hash))
                    lastQueriedCustomHash = hash;
            }
        }

        // Tint workshop/CLS browser Blue Lantern green
        [HarmonyPatch(typeof(WorldLightsDisplay_Lanterns), "UpdateStates")]
        public static class GreenClsLanternPatch
        {
            static void Postfix(WorldLightsDisplay_Lanterns __instance)
            {
                if (__instance == null || ADOBase.cls == null)
                    return;

                TintPortalBlueLantern(__instance, IsClscCustomCleared(lastQueriedCustomHash));
            }
        }

        /// <summary>
        /// Prefix spoofs isWorldComplete = true so PauseLevel spawns the Blue Lantern link at the end of the pause chain (links[linkCount - 1]), giving Postfix a sprite to tint green
        /// </summary>
        [HarmonyPatch(typeof(PauseLevel), "InstantiateChain")]
        public static class GreenPauseMenuLanternPatch
        {
            static void Prefix(ref bool isWorldComplete)
            {
                if (IsCurrentLevelClscCleared())
                    isWorldComplete = true;
            }

            static void Postfix(PauseLevel __instance)
            {
                if (__instance == null)
                    return;

                var chain = Traverse.Create(__instance).Field("pauseMenuChain").GetValue();
                if (chain == null)
                    return;

                var tChain = Traverse.Create(chain);
                int linkCount = tChain.Field("linkCount").GetValue<int>();
                var links = tChain.Field("links").GetValue<System.Collections.IList>();
                if (links == null || linkCount <= 0 || linkCount > links.Count)
                    return;

                var blueLink = links[linkCount - 1] as PauseMenuChainLink;
                if (blueLink == null || blueLink.lantern == null)
                    return;

                if (IsCurrentLevelClscCleared())
                {
                    blueLink.lantern.color = GreenLanternTint;
                    if (blueLink.lanternLight != null)
                        blueLink.lanternLight.color = Color.white;
                }
                else if (blueLink.lantern.color == GreenLanternTint)
                {
                    blueLink.lantern.color = Color.white;
                }
            }
        }
    }
}