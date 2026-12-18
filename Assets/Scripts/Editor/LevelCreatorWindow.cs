using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using KidGame.Interface;
using KidGame.Mechanics.Matching;

namespace KidGame.Editor
{
    public class LevelCreatorWindow : EditorWindow
    {
        private AgeGroup _targetAgeGroup = AgeGroup.Age3To5;
        private int _levelNumber = 1;
        private string _levelName = "LESSON 1";
        private string _levelSubtitle = "";
        private string _levelEndTip = "";
        private bool _isUnlockedByDefault = false;
        private bool _isPremadeLevel = false;
        private string _themePresetName = "";
        private Color _levelThemeColor = Color.white;
        private Sprite _levelBackgroundSprite;
        private List<PageData> _pages = new List<PageData>();
        private LevelData _levelDataToImport;

        // Editor Scroll View
        private Vector2 _scrollPos;

        // DB Status
        private LevelDatabase _cachedDatabase;
        private ThemeDatabase _cachedThemeDatabase;
        private string _statusText = "Ready";
        private MessageType _statusType = MessageType.Info;

        [MenuItem("Tools/Level Creator")]
        public static void ShowWindow()
        {
            var window = GetWindow<LevelCreatorWindow>("Level Creator");
            window.minSize = new Vector2(500, 600);
            window.Show();
        }

        private void OnEnable()
        {
            FindOrCreateDatabase();
            FindOrCreateThemeDatabase();
            CheckLevelStatus();
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            GUILayout.Label("Level Creator & Lesson Manager", new GUIStyle(EditorStyles.boldLabel) { fontSize = 16, alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(10);

            // Database status banner
            if (_cachedDatabase != null)
            {
                EditorGUILayout.HelpBox($"Level Database Loaded ({_targetAgeGroup}): '{GetDatabaseAssetPath(_targetAgeGroup)}' (Contains {_cachedDatabase.allLevels.Count} levels)", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox($"No LevelDatabase found for {_targetAgeGroup}. Generate will create one at '{GetDatabaseAssetPath(_targetAgeGroup)}'.", MessageType.Warning);
            }

            // Level detection status
            EditorGUILayout.HelpBox(_statusText, _statusType);

            GUILayout.Space(10);

            // Import section
            GUILayout.Label("Import Level Data", EditorStyles.boldLabel);
            GUILayout.BeginHorizontal();
            _levelDataToImport = (LevelData)EditorGUILayout.ObjectField("Import Template", _levelDataToImport, typeof(LevelData), false);
            if (GUILayout.Button("Import", GUILayout.Width(80)))
            {
                ImportLevelDetails(_levelDataToImport);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            GUILayout.Space(5);

            // Scrollable view starts
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            // 1. Level Meta Data
            GUILayout.Label("Level Config", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            _targetAgeGroup = (AgeGroup)EditorGUILayout.EnumPopup("Target Age Group", _targetAgeGroup);
            _levelNumber = EditorGUILayout.IntField("Level Number", _levelNumber);
            if (EditorGUI.EndChangeCheck())
            {
                if (_levelNumber < 1) _levelNumber = 1;
                if (string.IsNullOrWhiteSpace(_levelName) ||
                    _levelName == "New Level" ||
                    _levelName.StartsWith("LESSON ", System.StringComparison.OrdinalIgnoreCase))
                {
                    _levelName = $"LESSON {_levelNumber}";
                }
                FindOrCreateDatabase();
                CheckLevelStatus();
            }

            _levelName = EditorGUILayout.TextField("Level Name", _levelName);
            _levelSubtitle = EditorGUILayout.TextField("Level Subtitle", _levelSubtitle);
            _levelEndTip = EditorGUILayout.TextField("Level End Tip", _levelEndTip);
            _isUnlockedByDefault = EditorGUILayout.Toggle("Unlocked by Default", _isUnlockedByDefault);
            _isPremadeLevel = EditorGUILayout.Toggle("Is Premade Level", _isPremadeLevel);

            // Theme Preset Selection
            if (_cachedThemeDatabase != null && _cachedThemeDatabase.presets.Count > 0)
            {
                List<string> themeOptions = new List<string> { "None (Custom)" };
                int selectedThemeIndex = 0;
                for (int t = 0; t < _cachedThemeDatabase.presets.Count; t++)
                {
                    string pName = _cachedThemeDatabase.presets[t].themeName;
                    themeOptions.Add(pName);
                    if (pName == _themePresetName)
                    {
                        selectedThemeIndex = t + 1;
                    }
                }

                int newThemeIndex = EditorGUILayout.Popup("Theme Preset", selectedThemeIndex, themeOptions.ToArray());
                if (newThemeIndex != selectedThemeIndex)
                {
                    if (newThemeIndex == 0)
                    {
                        _themePresetName = "";
                    }
                    else
                    {
                        _themePresetName = themeOptions[newThemeIndex];
                        // Auto-fill color and background from preset
                        var preset = _cachedThemeDatabase.presets[newThemeIndex - 1];
                        _levelThemeColor = preset.themeColor;
                        _levelBackgroundSprite = preset.backgroundSprite;
                    }
                }
            }

            _levelThemeColor = EditorGUILayout.ColorField("Level Theme Color", _levelThemeColor);
            _levelBackgroundSprite = (Sprite)EditorGUILayout.ObjectField("Background Image", _levelBackgroundSprite, typeof(Sprite), false);

            GUILayout.Space(15);
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            GUILayout.Space(5);

            // 2. Page Configuration List
            GUILayout.Label($"Pages & Rounds ({_pages.Count})", EditorStyles.boldLabel);
            GUILayout.Space(5);

            for (int i = 0; i < _pages.Count; i++)
            {
                PageData page = _pages[i];

                // Page Foldout Box Style
                GUILayout.BeginVertical("box");
                
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Page {i + 1}", EditorStyles.boldLabel);
                
                // Move Page Up/Down & Delete buttons
                GUI.enabled = (i > 0);
                if (GUILayout.Button("▲", GUILayout.Width(25)))
                {
                    SwapPages(i, i - 1);
                    break;
                }
                GUI.enabled = (i < _pages.Count - 1);
                if (GUILayout.Button("▼", GUILayout.Width(25)))
                {
                    SwapPages(i, i + 1);
                    break;
                }
                GUI.enabled = true;

                if (GUILayout.Button("Delete Page", GUILayout.Width(90)))
                {
                    _pages.RemoveAt(i);
                    break;
                }
                GUILayout.EndHorizontal();

                // Page parameters
                page.gameType = (GameType)EditorGUILayout.EnumPopup("Game Mode Type", page.gameType);

                GUILayout.Space(4);

                // Sound Button (scene-level button, shown via GameFlowManager). Independent of Tracing,
                // which always shows the button and auto-detects the traced letter/number.
                GUILayout.Label("Sound Button:", EditorStyles.boldLabel);
                page.showSoundButton = EditorGUILayout.Toggle("Show Sound Button", page.showSoundButton);
                using (new EditorGUI.DisabledScope(!page.showSoundButton))
                {
                    page.soundButtonValue = EditorGUILayout.TextField("Sound To Play (Number or Letter)", page.soundButtonValue);

                    if (page.showSoundButton && string.IsNullOrEmpty(page.soundButtonValue))
                    {
                        EditorGUILayout.HelpBox(
                            "No sound value set. Clips are loaded from Resources/Audio/1 - 50/ for numbers " +
                            "and Resources/Audio/A - Z/ for letters.",
                            MessageType.Warning);
                    }
                }

                GUILayout.Space(4);

                // Dialogue lines editing section
                GUILayout.Label("Dialogue Lines (Supports {playername}):", EditorStyles.boldLabel);
                if (page.dialogueLines == null) page.dialogueLines = new List<DialogueLine>();
                for (int d = 0; d < page.dialogueLines.Count; d++)
                {
                    GUILayout.BeginVertical("box");
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"Line {d + 1}", EditorStyles.boldLabel);
                    if (GUILayout.Button("X", GUILayout.Width(25)))
                    {
                        page.dialogueLines.RemoveAt(d);
                        break;
                    }
                    GUILayout.EndHorizontal();

                    if (page.dialogueLines[d] == null) page.dialogueLines[d] = new DialogueLine();
                    page.dialogueLines[d].text = EditorGUILayout.TextField("Text", page.dialogueLines[d].text);
                    page.dialogueLines[d].mascotAnimationTrigger = EditorGUILayout.TextField("Mascot Trigger", page.dialogueLines[d].mascotAnimationTrigger);
                    GUILayout.EndVertical();
                }
                if (GUILayout.Button("Add Dialogue Line", GUILayout.Width(130)))
                {
                    page.dialogueLines.Add(new DialogueLine());
                }

                GUILayout.Space(5);

                // Completion Dialogue lines editing section
                GUILayout.Label("Completion Dialogue Lines (Supports {playername}):", EditorStyles.boldLabel);
                if (page.completionDialogueLines == null) page.completionDialogueLines = new List<DialogueLine>();
                for (int d = 0; d < page.completionDialogueLines.Count; d++)
                {
                    GUILayout.BeginVertical("box");
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"Line {d + 1}", EditorStyles.boldLabel);
                    if (GUILayout.Button("X", GUILayout.Width(25)))
                    {
                        page.completionDialogueLines.RemoveAt(d);
                        break;
                    }
                    GUILayout.EndHorizontal();

                    if (page.completionDialogueLines[d] == null) page.completionDialogueLines[d] = new DialogueLine();
                    page.completionDialogueLines[d].text = EditorGUILayout.TextField("Text", page.completionDialogueLines[d].text);
                    page.completionDialogueLines[d].mascotAnimationTrigger = EditorGUILayout.TextField("Mascot Trigger", page.completionDialogueLines[d].mascotAnimationTrigger);
                    GUILayout.EndVertical();
                }
                if (GUILayout.Button("Add Completion Line", GUILayout.Width(130)))
                {
                    page.completionDialogueLines.Add(new DialogueLine());
                }

                GUILayout.Space(5);

                if (_isPremadeLevel)
                {
                    page.overrideLevelPremade = EditorGUILayout.Toggle("Override Premade (Use Procedural)", page.overrideLevelPremade);
                }

                bool showAsPremade = _isPremadeLevel && !page.overrideLevelPremade;

                if (showAsPremade)
                {
                    // Premade content is stored per game type, so the premade assignment must be
                    // game-type aware. Counting reads countingPremadeSlotPrefab at runtime; Recall reads
                    // recallPremadeSlotPrefab. Showing only the recall fields (the previous behaviour)
                    // left counting pages with a permanently null premade prefab.
                    switch (page.gameType)
                    {
                        case GameType.Counting:
                            page.countingPremadeSlotPrefab = (GameObject)EditorGUILayout.ObjectField("Premade Content Prefab", page.countingPremadeSlotPrefab, typeof(GameObject), false);
                            page.countingPremadeSlotData = (PremadeSlotData)EditorGUILayout.ObjectField("Premade Slot Data (ScriptableObject)", page.countingPremadeSlotData, typeof(PremadeSlotData), false);
                            DrawPremadeGeneratorButton();
                            break;

                        case GameType.Recall:
                            page.recallPremadeSlotPrefab = (GameObject)EditorGUILayout.ObjectField("Premade Slot Prefab", page.recallPremadeSlotPrefab, typeof(GameObject), false);
                            page.recallPremadeSlotData = (PremadeSlotData)EditorGUILayout.ObjectField("Premade Slot Data (ScriptableObject)", page.recallPremadeSlotData, typeof(PremadeSlotData), false);
                            page.recallColorizeTextInsteadOfBox = EditorGUILayout.Toggle("Colorize Text Instead Of Box", page.recallColorizeTextInsteadOfBox);
                            page.recallScaleDownCardOnDrag = EditorGUILayout.Toggle("Scale Down Card On Drag (0.5x)", page.recallScaleDownCardOnDrag);
                            page.recallIsLearningMode = EditorGUILayout.Toggle("Is Learning Mode (Show Hints)", page.recallIsLearningMode);
                            DrawPremadeGeneratorButton();
                            break;

                        default:
                            // Game types without a premade variant: let the author leave premade mode
                            // rather than showing fields that would have no effect at runtime.
                            EditorGUILayout.HelpBox(
                                $"'{page.gameType}' has no premade mode. Enable \"Override Premade (Use Procedural)\" " +
                                "above, or switch the Game Type, to configure this page.",
                                MessageType.Info);
                            break;
                    }
                }
                else
                {
                    // Show context-aware fields depending on GameType
                    switch (page.gameType)
                    {
                        case GameType.Counting:
                            page.countingSlotCount = EditorGUILayout.IntSlider("Slot Count", page.countingSlotCount, 1, 10);
                            page.countingMinCount = EditorGUILayout.IntField("Min Objects", page.countingMinCount);
                            page.countingMaxCount = EditorGUILayout.IntField("Max Objects", page.countingMaxCount);
                            page.countingDiceMode = EditorGUILayout.Toggle("Dice Mode", page.countingDiceMode);
                            page.countingFingerMode = EditorGUILayout.Toggle("Finger Mode", page.countingFingerMode);
                            page.countingActiveThemeName = EditorGUILayout.TextField("Theme Name (Optional)", page.countingActiveThemeName);
                            page.countingPremadeSlotPrefab = (GameObject)EditorGUILayout.ObjectField("Premade Content Prefab (Optional)", page.countingPremadeSlotPrefab, typeof(GameObject), false);
                            page.countingPremadeSlotData = (PremadeSlotData)EditorGUILayout.ObjectField("Premade Slot Data (Optional)", page.countingPremadeSlotData, typeof(PremadeSlotData), false);
                            if (GUILayout.Button("🛠️ Open Premade Slot Data Generator", GUILayout.Height(22)))
                            {
                                PremadeSlotDataGeneratorWindow.OpenWindow();
                            }
                            break;

                        case GameType.Addition:
                            page.additionOperation = (ArithmeticOperation)EditorGUILayout.EnumPopup("Operation", page.additionOperation);
                            page.additionSlotCount = EditorGUILayout.IntSlider("Slot Count", page.additionSlotCount, 1, 10);
                            page.additionMinPerGrid = EditorGUILayout.IntField("Min Per Grid Side", page.additionMinPerGrid);
                            page.additionMaxPerGrid = EditorGUILayout.IntField("Max Per Grid Side", page.additionMaxPerGrid);
                            page.additionDiceMode = EditorGUILayout.Toggle("Dice Mode", page.additionDiceMode);
                            page.additionFingerMode = EditorGUILayout.Toggle("Finger Mode", page.additionFingerMode);
                            page.additionCountAddMode = EditorGUILayout.Toggle("Count-Add Mode", page.additionCountAddMode);
                            page.additionNumbersOnlyMode = EditorGUILayout.Toggle("Numbers Only Mode", page.additionNumbersOnlyMode);
                            page.additionMinOperandCount = EditorGUILayout.IntSlider("Min Operands", page.additionMinOperandCount, 2, 5);
                            page.additionMaxOperandCount = EditorGUILayout.IntSlider("Max Operands", page.additionMaxOperandCount, 2, 5);
                            page.additionMinNumberValue = EditorGUILayout.IntField("Min Operand Value", page.additionMinNumberValue);
                            page.additionMaxNumberValue = EditorGUILayout.IntField("Max Operand Value", page.additionMaxNumberValue);
                            page.additionActiveThemeName = EditorGUILayout.TextField("Theme Name (Optional)", page.additionActiveThemeName);
                            break;

                        case GameType.Comparison:
                            page.comparisonSlotCount = EditorGUILayout.IntSlider("Slot Count", page.comparisonSlotCount, 1, 10);
                            page.comparisonMinVal = EditorGUILayout.IntField("Min Value", page.comparisonMinVal);
                            page.comparisonMaxVal = EditorGUILayout.IntField("Max Value", page.comparisonMaxVal);
                            page.comparisonMixAdditionEquations = EditorGUILayout.Toggle("Mix Addition", page.comparisonMixAdditionEquations);
                            page.comparisonNumbersOnlyMode = EditorGUILayout.Toggle("Numbers Only Mode", page.comparisonNumbersOnlyMode);
                            page.comparisonActiveThemeName = EditorGUILayout.TextField("Theme Name (Optional)", page.comparisonActiveThemeName);
                            break;

                        case GameType.Matching:
                            page.matchingLeftVariant = (MatchVariant)EditorGUILayout.EnumPopup("Left Side Type", page.matchingLeftVariant);
                            page.matchingRightVariant = (MatchVariant)EditorGUILayout.EnumPopup("Right Side Type", page.matchingRightVariant);
                            page.matchingSlotCount = EditorGUILayout.IntSlider("Slot Count (Pairs)", page.matchingSlotCount, 3, 10);
                            page.matchingMinVal = EditorGUILayout.IntField("Min Value", page.matchingMinVal);
                            page.matchingMaxVal = EditorGUILayout.IntField("Max Value", page.matchingMaxVal);
                            page.matchingShuffleLeftColumn = EditorGUILayout.Toggle("Shuffle Left Column", page.matchingShuffleLeftColumn);
                            page.matchingObjectSlotPrefab = (GameObject)EditorGUILayout.ObjectField("Custom Object Slot Row Prefab (Optional)", page.matchingObjectSlotPrefab, typeof(GameObject), false);
                            break;

                        case GameType.Recall:
                            page.recallPremadeSlotPrefab = (GameObject)EditorGUILayout.ObjectField("Premade Slot Prefab (Optional)", page.recallPremadeSlotPrefab, typeof(GameObject), false);
                            page.recallPremadeSlotData = (PremadeSlotData)EditorGUILayout.ObjectField("Premade Slot Data (Optional)", page.recallPremadeSlotData, typeof(PremadeSlotData), false);
                            page.recallColorizeTextInsteadOfBox = EditorGUILayout.Toggle("Colorize Text Instead Of Box", page.recallColorizeTextInsteadOfBox);
                    page.recallScaleDownCardOnDrag = EditorGUILayout.Toggle("Scale Down Card On Drag (0.5x)", page.recallScaleDownCardOnDrag);
                            page.recallIsLearningMode = EditorGUILayout.Toggle("Is Learning Mode (Show Hints)", page.recallIsLearningMode);
                            if (GUILayout.Button("🛠️ Open Premade Slot Data Generator", GUILayout.Height(22)))
                            {
                                PremadeSlotDataGeneratorWindow.OpenWindow();
                            }
                            page.recallIsSequenceFillMode = EditorGUILayout.Toggle("Sequence Fill Mode (1 to X Fill)", page.recallIsSequenceFillMode);
                            page.recallSlotCount = EditorGUILayout.IntSlider("Slot Count", page.recallSlotCount, 1, 10);
                            page.recallMinSequenceLength = EditorGUILayout.IntField("Min Seq Length", page.recallMinSequenceLength);
                            page.recallMaxSequenceLength = EditorGUILayout.IntField("Max Seq Length", page.recallMaxSequenceLength);
                            page.recallMinStartValue = EditorGUILayout.IntField("Min Start Val", page.recallMinStartValue);
                            page.recallMaxStartValue = EditorGUILayout.IntField("Max Start Val", page.recallMaxStartValue);
                            page.recallStep = EditorGUILayout.IntField("Step Count", page.recallStep);
                            page.recallCountBackwards = EditorGUILayout.Toggle("Count Backwards", page.recallCountBackwards);
                            page.recallMinConsecutiveRevealed = EditorGUILayout.IntSlider("Min Revealed", page.recallMinConsecutiveRevealed, 1, 5);
                            page.recallMaxConsecutiveRevealed = EditorGUILayout.IntSlider("Max Revealed", page.recallMaxConsecutiveRevealed, 1, 5);
                            page.recallMinConsecutiveHidden = EditorGUILayout.IntSlider("Min Hidden", page.recallMinConsecutiveHidden, 1, 5);
                            page.recallMaxConsecutiveHidden = EditorGUILayout.IntSlider("Max Hidden", page.recallMaxConsecutiveHidden, 1, 5);
                            break;

                        case GameType.Tracing:
                            page.tracingSpellModeActive = EditorGUILayout.Toggle("Spell Mode Active", page.tracingSpellModeActive);
                            if (page.tracingSpellModeActive)
                            {
                                page.tracingIsLearningMode = EditorGUILayout.Toggle("Is Learning Mode (Show Hints)", page.tracingIsLearningMode);
                            }
                            page.tracingCustomSpawnCount = EditorGUILayout.IntSlider("Custom Spawn Count", page.tracingCustomSpawnCount, 1, 4);
                            
                            // List of values to trace
                            GUILayout.Label("Values To Trace:", EditorStyles.boldLabel);
                            if (page.tracingValuesToTrace == null) page.tracingValuesToTrace = new List<string>();
                            for (int j = 0; j < page.tracingValuesToTrace.Count; j++)
                            {
                                GUILayout.BeginHorizontal();
                                page.tracingValuesToTrace[j] = EditorGUILayout.TextField($"Element {j}", page.tracingValuesToTrace[j]);
                                if (GUILayout.Button("X", GUILayout.Width(25)))
                                {
                                    page.tracingValuesToTrace.RemoveAt(j);
                                    break;
                                }
                                GUILayout.EndHorizontal();
                            }
                            if (GUILayout.Button("Add Value", GUILayout.Width(100)))
                            {
                                page.tracingValuesToTrace.Add("");
                            }
                            break;

                        case GameType.Map:
                            page.customGamePrefab = (GameObject)EditorGUILayout.ObjectField("Map Game Prefab", page.customGamePrefab, typeof(GameObject), false);
                            page.recallColorizeTextInsteadOfBox = EditorGUILayout.Toggle("Colorize Text Instead Of Box", page.recallColorizeTextInsteadOfBox);
                            page.recallScaleDownCardOnDrag = EditorGUILayout.Toggle("Scale Down Card On Drag (0.5x)", page.recallScaleDownCardOnDrag);
                            break;

                        case GameType.HowMany:
                            page.howManySlotCount = EditorGUILayout.IntSlider("Target Object Types", page.howManySlotCount, 1, 8);
                            page.howManyMinCount = EditorGUILayout.IntField("Min Count Per Type", page.howManyMinCount);
                            page.howManyMaxCount = EditorGUILayout.IntField("Max Count Per Type", page.howManyMaxCount);
                            page.howManyDistractorCount = EditorGUILayout.IntSlider("Distractor Types", page.howManyDistractorCount, 0, 5);
                            page.howManyActiveThemeName = EditorGUILayout.TextField("Theme Name (Optional)", page.howManyActiveThemeName);
                            break;

                        case GameType.Sequence:
                            page.sequenceSlotCount = EditorGUILayout.IntSlider("Pattern Rows", page.sequenceSlotCount, 1, 10);
                            page.sequenceColorCount = EditorGUILayout.IntSlider("Active Colors (Tray Cards)", page.sequenceColorCount, 2, 6);
                            break;
                    }
                }

                GUILayout.EndVertical();
                GUILayout.Space(10);
            }

            if (GUILayout.Button("Add Page / Round", GUILayout.Height(30)))
            {
                _pages.Add(new PageData());
            }

            GUILayout.Space(25);
            EditorGUILayout.EndScrollView();

            // 3. Save / Generate buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save / Generate Level", GUILayout.Height(40)))
            {
                GenerateLevelAsset();
            }
            if (GUILayout.Button("Load Level Details", GUILayout.Height(40)))
            {
                LoadExistingLevel();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
        }

        private void SwapPages(int a, int b)
        {
            PageData temp = _pages[a];
            _pages[a] = _pages[b];
            _pages[b] = temp;
        }

        /// <summary>Opens the Premade Slot Data generator used to author premade layouts for a page.</summary>
        private static void DrawPremadeGeneratorButton()
        {
            if (GUILayout.Button("🛠️ Open Premade Slot Data Generator", GUILayout.Height(25)))
            {
                PremadeSlotDataGeneratorWindow.OpenWindow();
            }
        }

        private void CheckLevelStatus()
        {
            if (_cachedDatabase == null)
            {
                FindOrCreateDatabase();
            }

            LevelData existing = FindLevelInDatabase(_levelNumber, _targetAgeGroup);
            if (existing != null)
            {
                _statusText = $"Level {_levelNumber} ({_targetAgeGroup}) already exists in database ('{existing.levelName}'). Loading details will overwrite window fields.";
                _statusType = MessageType.Warning;
            }
            else
            {
                _statusText = $"Level {_levelNumber} ({_targetAgeGroup}) is a new level and does not exist in the database.";
                _statusType = MessageType.Info;
            }
        }

        private LevelData FindLevelInDatabase(int number, AgeGroup ageGroup)
        {
            if (_cachedDatabase == null) return null;
            foreach (var lvl in _cachedDatabase.allLevels)
            {
                if (lvl != null && lvl.targetAgeGroup == ageGroup && lvl.levelNumber == number)
                {
                    return lvl;
                }
            }
            return null;
        }

        private static string GetLevelFolderPath(AgeGroup ageGroup)
        {
            return $"Assets/Levels/{ageGroup}";
        }

        private static string GetLevelAssetPath(int number, AgeGroup ageGroup)
        {
            return $"{GetLevelFolderPath(ageGroup)}/Level_{number}.asset";
        }

        private static string GetDatabaseAssetPath(AgeGroup ageGroup)
        {
            return $"{GetLevelFolderPath(ageGroup)}/LevelDatabase.asset";
        }

        private void FindOrCreateDatabase()
        {
            _cachedDatabase = AssetDatabase.LoadAssetAtPath<LevelDatabase>(GetDatabaseAssetPath(_targetAgeGroup));
        }

        private void FindOrCreateThemeDatabase()
        {
            string[] guids = AssetDatabase.FindAssets("t:ThemeDatabase");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                _cachedThemeDatabase = AssetDatabase.LoadAssetAtPath<ThemeDatabase>(path);
            }
        }

        private void ImportLevelDetails(LevelData source)
        {
            if (source != null)
            {
                LoadLevelDetailsInternal(source);
                ShowNotification(new GUIContent($"Imported fields from '{source.name}'!"));
            }
            else
            {
                ShowNotification(new GUIContent("Please assign a Level Data asset to import."));
            }
        }

        private void LoadExistingLevel()
        {
            LevelData existing = FindLevelInDatabase(_levelNumber, _targetAgeGroup);
            if (existing != null)
            {
                LoadLevelDetailsInternal(existing);
                ShowNotification(new GUIContent($"Loaded {_targetAgeGroup} Level {_levelNumber} details!"));
            }
            else
            {
                ShowNotification(new GUIContent($"{_targetAgeGroup} Level {_levelNumber} not found to load."));
            }
        }

        private void LoadLevelDetailsInternal(LevelData source)
        {
            _targetAgeGroup = source.targetAgeGroup;
            FindOrCreateDatabase();
            _levelNumber = source.levelNumber;
            _levelName = source.levelName;
            _levelSubtitle = source.levelSubtitle;
            _levelEndTip = source.levelEndTip;
            _isUnlockedByDefault = source.isUnlockedByDefault;
            _isPremadeLevel = source.isPremadeLevel;
            _themePresetName = source.themePresetName;
            _levelThemeColor = source.levelThemeColor;
            _levelBackgroundSprite = source.levelBackgroundSprite;
            _pages = new List<PageData>();
            
            foreach (var page in source.pages)
            {
                PageData copy = new PageData
                {
                    gameType = page.gameType,
                    overrideLevelPremade = page.overrideLevelPremade,
                    dialogueLines = CopyDialogueLines(page.dialogueLines),
                    completionDialogueLines = CopyDialogueLines(page.completionDialogueLines),
                    countingSlotCount = page.countingSlotCount,
                    countingMinCount = page.countingMinCount,
                    countingMaxCount = page.countingMaxCount,
                    countingDiceMode = page.countingDiceMode,
                    countingFingerMode = page.countingFingerMode,
                    countingActiveThemeName = page.countingActiveThemeName,
                    additionOperation = page.additionOperation,
                    additionSlotCount = page.additionSlotCount,
                    additionMinPerGrid = page.additionMinPerGrid,
                    additionMaxPerGrid = page.additionMaxPerGrid,
                    additionDiceMode = page.additionDiceMode,
                    additionFingerMode = page.additionFingerMode,
                    additionCountAddMode = page.additionCountAddMode,
                    additionNumbersOnlyMode = page.additionNumbersOnlyMode,
                    additionMinOperandCount = page.additionMinOperandCount,
                    additionMaxOperandCount = page.additionMaxOperandCount,
                    additionMinNumberValue = page.additionMinNumberValue,
                    additionMaxNumberValue = page.additionMaxNumberValue,
                    additionActiveThemeName = page.additionActiveThemeName,
                    comparisonSlotCount = page.comparisonSlotCount,
                    comparisonMinVal = page.comparisonMinVal,
                    comparisonMaxVal = page.comparisonMaxVal,
                    comparisonMixAdditionEquations = page.comparisonMixAdditionEquations,
                    comparisonNumbersOnlyMode = page.comparisonNumbersOnlyMode,
                    comparisonActiveThemeName = page.comparisonActiveThemeName,
                    matchingLeftVariant = page.matchingLeftVariant,
                    matchingRightVariant = page.matchingRightVariant,
                    matchingSlotCount = page.matchingSlotCount,
                    matchingMinVal = page.matchingMinVal,
                    matchingMaxVal = page.matchingMaxVal,
                    matchingShuffleLeftColumn = page.matchingShuffleLeftColumn,
                    matchingObjectSlotPrefab = page.matchingObjectSlotPrefab,
                    recallSlotCount = page.recallSlotCount,
                    recallMinSequenceLength = page.recallMinSequenceLength,
                    recallMaxSequenceLength = page.recallMaxSequenceLength,
                    recallMinStartValue = page.recallMinStartValue,
                    recallMaxStartValue = page.recallMaxStartValue,
                    recallStep = page.recallStep,
                    recallCountBackwards = page.recallCountBackwards,
                    recallMinConsecutiveRevealed = page.recallMinConsecutiveRevealed,
                    recallMaxConsecutiveRevealed = page.recallMaxConsecutiveRevealed,
                    recallMinConsecutiveHidden = page.recallMinConsecutiveHidden,
                    recallMaxConsecutiveHidden = page.recallMaxConsecutiveHidden,
                    recallIsLearningMode = page.recallIsLearningMode,
                    recallIsSequenceFillMode = page.recallIsSequenceFillMode,
                    recallColorizeTextInsteadOfBox = page.recallColorizeTextInsteadOfBox,
                    recallScaleDownCardOnDrag = page.recallScaleDownCardOnDrag,
                    tracingSpellModeActive = page.tracingSpellModeActive,
                    tracingIsLearningMode = page.tracingIsLearningMode,
                    tracingCustomSpawnCount = page.tracingCustomSpawnCount,
                    tracingValuesToTrace = page.tracingValuesToTrace != null ? new List<string>(page.tracingValuesToTrace) : new List<string>(),
                    customGamePrefab = page.customGamePrefab,
                    howManySlotCount = page.howManySlotCount,
                    howManyMinCount = page.howManyMinCount,
                    howManyMaxCount = page.howManyMaxCount,
                    howManyDistractorCount = page.howManyDistractorCount,
                    howManyActiveThemeName = page.howManyActiveThemeName,
                    sequenceSlotCount = page.sequenceSlotCount,
                    sequenceColorCount = page.sequenceColorCount,
                    countingPremadeSlotPrefab = page.countingPremadeSlotPrefab,
                    countingPremadeSlotData = page.countingPremadeSlotData,
                    recallPremadeSlotPrefab = page.recallPremadeSlotPrefab,
                    recallPremadeSlotData = page.recallPremadeSlotData
                };
                _pages.Add(copy);
            }
        }

        private List<DialogueLine> CopyDialogueLines(List<DialogueLine> original)
        {
            if (original == null) return new List<DialogueLine>();
            List<DialogueLine> copyList = new List<DialogueLine>();
            foreach (var line in original)
            {
                if (line != null)
                {
                    copyList.Add(new DialogueLine
                    {
                        text = line.text,
                        mascotAnimationTrigger = line.mascotAnimationTrigger
                    });
                }
            }
            return copyList;
        }

        private void GenerateLevelAsset()
        {
            // Ensure folder structure exists
            if (!AssetDatabase.IsValidFolder("Assets/Levels"))
            {
                AssetDatabase.CreateFolder("Assets", "Levels");
            }

            string folderPath = GetLevelFolderPath(_targetAgeGroup);
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder("Assets/Levels", _targetAgeGroup.ToString());
            }

            string assetPath = GetLevelAssetPath(_levelNumber, _targetAgeGroup);
            LevelData asset = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);

            bool isNew = (asset == null);

            // Guard against silently clobbering an unrelated level. This happens when a level asset is
            // duplicated in the Project window: the copy keeps the original's levelNumber, so editing
            // from the creator would write into the ORIGINAL's file instead of the duplicate.
            if (!isNew && !string.IsNullOrEmpty(asset.levelName) && asset.levelName != _levelName)
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Level Already Exists",
                    $"'{assetPath}' already contains Level {_levelNumber} named '{asset.levelName}', " +
                    $"which differs from the name you are about to save ('{_levelName}').\n\n" +
                    "Overwriting will replace that existing level's data. If you duplicated a level and " +
                    "expected a separate copy, cancel and assign it a unique Level Number.",
                    "Overwrite", "Cancel");

                if (!overwrite)
                {
                    ShowNotification(new GUIContent("Save cancelled — no changes were written."));
                    return;
                }
            }

            if (isNew)
            {
                asset = CreateInstance<LevelData>();
            }

            // Populate fields
            asset.targetAgeGroup = _targetAgeGroup;
            asset.levelNumber = _levelNumber;
            asset.levelName = _levelName;
            asset.levelSubtitle = _levelSubtitle;
            asset.levelEndTip = _levelEndTip;
            asset.isUnlockedByDefault = _isUnlockedByDefault;
            asset.isPremadeLevel = _isPremadeLevel;
            asset.themePresetName = _themePresetName;
            asset.levelThemeColor = _levelThemeColor;
            asset.levelBackgroundSprite = _levelBackgroundSprite;
            asset.pages = new List<PageData>(_pages);

            if (isNew)
            {
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(asset);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Refresh database entry
            FindOrCreateDatabase();

            if (_cachedDatabase == null)
            {
                // Create a database for this age group if none exists
                _cachedDatabase = CreateInstance<LevelDatabase>();
                AssetDatabase.CreateAsset(_cachedDatabase, GetDatabaseAssetPath(_targetAgeGroup));
                AssetDatabase.SaveAssets();
            }

            if (_cachedDatabase != null)
            {
                if (!_cachedDatabase.allLevels.Contains(asset))
                {
                    _cachedDatabase.allLevels.Add(asset);
                }

                // Drop null/missing entries before sorting. Unity leaves blank slots in serialized
                // lists when a referenced level asset is deleted, and the comparison below reads
                // a.levelNumber, which throws on a blank entry.
                _cachedDatabase.allLevels.RemoveAll(l => l == null);

                // Keep the database sorted by age group, then level number
                _cachedDatabase.allLevels.Sort((a, b) =>
                {
                    int groupCmp = a.targetAgeGroup.CompareTo(b.targetAgeGroup);
                    return groupCmp != 0 ? groupCmp : a.levelNumber.CompareTo(b.levelNumber);
                });
                EditorUtility.SetDirty(_cachedDatabase);
                AssetDatabase.SaveAssets();
            }

            CheckLevelStatus();
            ShowNotification(new GUIContent($"Successfully generated/saved Level {_levelNumber}!"));
        }
    }
}
