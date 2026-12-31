using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using KidGame.Interface;
using KidGame.Mechanics.Matching;

namespace KidGame.Editor
{
    public class LevelCreatorWindow : EditorWindow
    {
        private const string PrefKeyAgeGroup = "LevelCreator_TargetAgeGroup";
        private const string PrefKeyAgeGroupLocked = "LevelCreator_AgeGroupLocked";

        private AgeGroup _targetAgeGroup = AgeGroup.Age3To5;
        private bool _ageGroupLocked = false;
        private int _levelNumber = 1;
        private string _levelName = "LESSON 1";
        private string _levelSubtitle = "";
        private string _levelEndTip = "";
        private bool _isUnlockedByDefault = false;
        private bool _isPremadeLevel = false;
        private bool _enableTimer = false;
        private float _timerDurationSeconds = 60f;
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
            _targetAgeGroup = (AgeGroup)EditorPrefs.GetInt(PrefKeyAgeGroup, (int)AgeGroup.Age3To5);
            _ageGroupLocked = EditorPrefs.GetBool(PrefKeyAgeGroupLocked, false);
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
            GUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(_ageGroupLocked);
            AgeGroup newAgeGroup = (AgeGroup)EditorGUILayout.EnumPopup("Target Age Group", _targetAgeGroup);
            if (newAgeGroup != _targetAgeGroup)
            {
                _targetAgeGroup = newAgeGroup;
                EditorPrefs.SetInt(PrefKeyAgeGroup, (int)_targetAgeGroup);
            }
            EditorGUI.EndDisabledGroup();

            GUI.backgroundColor = _ageGroupLocked ? new Color(1f, 0.7f, 0.35f) : Color.white;
            string lockLabel = _ageGroupLocked ? "🔒 Locked" : "🔓 Lock";
            if (GUILayout.Button(lockLabel, GUILayout.Width(85)))
            {
                _ageGroupLocked = !_ageGroupLocked;
                EditorPrefs.SetBool(PrefKeyAgeGroupLocked, _ageGroupLocked);
                EditorPrefs.SetInt(PrefKeyAgeGroup, (int)_targetAgeGroup);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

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
            _enableTimer = EditorGUILayout.Toggle("Enable Countdown Timer", _enableTimer);
            if (_enableTimer)
            {
                _timerDurationSeconds = Mathf.Max(5f, EditorGUILayout.FloatField("Timer Duration (Seconds)", _timerDurationSeconds));
            }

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

                if (GUILayout.Button("Duplicate", GUILayout.Width(75)))
                {
                    _pages.Insert(i + 1, ClonePageData(page));
                    break;
                }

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
                            "No sound value set. Clips are loaded from Resources/Audio/Numbers/ for numbers " +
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
                        {
                            float prevLabelWidth = EditorGUIUtility.labelWidth;
                            EditorGUIUtility.labelWidth = 195f;

                            page.additionOperation = (ArithmeticOperation)EditorGUILayout.EnumPopup(
                                new GUIContent("Operation", "Addition (+), Subtraction (-), or Mixed (+ and -)."),
                                page.additionOperation);
                            page.additionSlotCount = EditorGUILayout.IntSlider(
                                new GUIContent("Problem Rows", "How many math problem rows appear on this page."),
                                page.additionSlotCount, 1, 10);

                            GUILayout.Space(4);
                            page.additionNumbersOnlyMode = EditorGUILayout.Toggle(
                                new GUIContent("Numbers Only (No Pictures)", "Show number equations like 12 + 5 instead of pictures."),
                                page.additionNumbersOnlyMode);

                            if (page.additionNumbersOnlyMode)
                            {
                                page.additionMinOperandCount = EditorGUILayout.IntSlider(
                                    new GUIContent("Min Numbers Per Equation", "Minimum how many numbers appear in one equation (e.g. 2 = A + B)."),
                                    page.additionMinOperandCount, 2, 5);
                                page.additionMaxOperandCount = EditorGUILayout.IntSlider(
                                    new GUIContent("Max Numbers Per Equation", "Maximum how many numbers appear in one equation (e.g. 3 = A + B + C)."),
                                    page.additionMaxOperandCount, 2, 5);
                                page.additionMinNumberValue = EditorGUILayout.IntField(
                                    new GUIContent("Min Number Value", "Smallest number that can appear in an equation."),
                                    page.additionMinNumberValue);
                                page.additionMaxNumberValue = EditorGUILayout.IntField(
                                    new GUIContent("Max Number Value", "Largest number that can appear in an equation."),
                                    page.additionMaxNumberValue);
                            }
                            else
                            {
                                page.additionMinPerGrid = EditorGUILayout.IntField(
                                    new GUIContent("Min Items Per Side", "Smallest number of objects on each side of the + or - sign."),
                                    page.additionMinPerGrid);
                                page.additionMaxPerGrid = EditorGUILayout.IntField(
                                    new GUIContent("Max Items Per Side", "Largest number of objects on each side of the + or - sign."),
                                    page.additionMaxPerGrid);

                                GUILayout.Space(4);
                                GUILayout.Label("Picture Style & Interaction", EditorStyles.miniBoldLabel);
                                page.additionDiceMode = EditorGUILayout.Toggle(
                                    new GUIContent("Use Dice", "Show dice instead of regular objects."),
                                    page.additionDiceMode);
                                page.additionFingerMode = EditorGUILayout.Toggle(
                                    new GUIContent("Use Fingers", "Show hand fingers instead of regular objects."),
                                    page.additionFingerMode);
                                page.additionCountAddMode = EditorGUILayout.Toggle(
                                    new GUIContent("Count Groups First", "Player must drop the count of the left & right groups before the final answer."),
                                    page.additionCountAddMode);
                                page.additionMinusCountMode = EditorGUILayout.Toggle(
                                    new GUIContent("Tap-to-Cross-Out (Minus)", "Subtraction only: tap objects to cross them out up to the subtract amount."),
                                    page.additionMinusCountMode);

                                if (!page.additionDiceMode && !page.additionFingerMode)
                                {
                                    page.additionActiveThemeName = EditorGUILayout.TextField(
                                        new GUIContent("Object Theme (Optional)", "Restrict objects to a theme (e.g. Animals, Ocean, Fruit). Leave empty for any."),
                                        page.additionActiveThemeName);
                                }
                            }

                            EditorGUIUtility.labelWidth = prevLabelWidth;
                            break;
                        }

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
                            page.sequenceNumberMode = EditorGUILayout.Toggle("Number Sequence Mode", page.sequenceNumberMode);
                            page.sequenceSlotCount = EditorGUILayout.IntSlider("Pattern Rows", page.sequenceSlotCount, 1, 10);
                            if (page.sequenceNumberMode)
                            {
                                page.sequenceNumberRepeatMode = EditorGUILayout.Toggle("Repetition Pattern (1, 2, 1, 2)", page.sequenceNumberRepeatMode);
                                page.sequenceMinStart = EditorGUILayout.IntField("Min Number", page.sequenceMinStart);
                                page.sequenceMaxStart = EditorGUILayout.IntField("Max Number", page.sequenceMaxStart);
                                if (!page.sequenceNumberRepeatMode)
                                {
                                    page.sequenceMinStep = EditorGUILayout.IntField("Min Step", page.sequenceMinStep);
                                    page.sequenceMaxStep = EditorGUILayout.IntField("Max Step", page.sequenceMaxStep);
                                    page.sequenceAllowBackwards = EditorGUILayout.Toggle("Allow Backwards", page.sequenceAllowBackwards);
                                }
                            }
                            else
                            {
                                page.sequenceColorCount = EditorGUILayout.IntSlider("Active Colors (Tray Cards)", page.sequenceColorCount, 2, 6);
                            }
                            break;

                        case GameType.Crossword:
                            page.crosswordGridRows = EditorGUILayout.IntSlider("Grid Rows", page.crosswordGridRows, 4, 14);
                            page.crosswordGridColumns = EditorGUILayout.IntSlider("Grid Columns", page.crosswordGridColumns, 4, 14);
                            page.crosswordAllowDiagonals = EditorGUILayout.Toggle("Allow Diagonals", page.crosswordAllowDiagonals);
                            page.crosswordAllowBackwards = EditorGUILayout.Toggle("Allow Backwards", page.crosswordAllowBackwards);

                            GUILayout.Space(4);
                            GUILayout.Label("Words to Find:", EditorStyles.miniBoldLabel);
                            if (page.crosswordWords == null) page.crosswordWords = new List<string>();
                            for (int w = 0; w < page.crosswordWords.Count; w++)
                            {
                                GUILayout.BeginHorizontal();
                                page.crosswordWords[w] = EditorGUILayout.TextField($"Word {w + 1}", page.crosswordWords[w]);
                                if (GUILayout.Button("X", GUILayout.Width(25)))
                                {
                                    page.crosswordWords.RemoveAt(w);
                                    break;
                                }
                                GUILayout.EndHorizontal();
                            }
                            if (GUILayout.Button("Add Word", GUILayout.Width(100)))
                            {
                                page.crosswordWords.Add("");
                            }
                            break;

                        case GameType.Spelling:
                            page.spellingMinNumber = EditorGUILayout.IntField("Min Number", page.spellingMinNumber);
                            page.spellingMaxNumber = EditorGUILayout.IntField("Max Number", Mathf.Max(page.spellingMinNumber, page.spellingMaxNumber));
                            page.spellingQuestionCount = EditorGUILayout.IntSlider("Questions (Random Mode)", page.spellingQuestionCount, 1, 10);
                            page.spellingHintMode = EditorGUILayout.Toggle("Hint Mode (Faded Answer)", page.spellingHintMode);

                            GUILayout.Space(4);
                            GUILayout.Label("Custom Numbers (Optional, overrides random):", EditorStyles.miniBoldLabel);
                            if (page.spellingCustomNumbers == null) page.spellingCustomNumbers = new List<int>();
                            for (int s = 0; s < page.spellingCustomNumbers.Count; s++)
                            {
                                GUILayout.BeginHorizontal();
                                page.spellingCustomNumbers[s] = EditorGUILayout.IntField($"Number {s + 1}", page.spellingCustomNumbers[s]);
                                if (GUILayout.Button("X", GUILayout.Width(25)))
                                {
                                    page.spellingCustomNumbers.RemoveAt(s);
                                    break;
                                }
                                GUILayout.EndHorizontal();
                            }
                            if (GUILayout.Button("Add Number", GUILayout.Width(100)))
                            {
                                page.spellingCustomNumbers.Add(1);
                            }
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
                AgeGroup currentTargetGroup = _targetAgeGroup;
                LoadLevelDetailsInternal(source);
                _targetAgeGroup = currentTargetGroup;
                FindOrCreateDatabase();
                CheckLevelStatus();
                ShowNotification(new GUIContent($"Imported fields from '{source.name}' into {_targetAgeGroup}!"));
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
            if (!_ageGroupLocked)
            {
                _targetAgeGroup = source.targetAgeGroup;
                EditorPrefs.SetInt(PrefKeyAgeGroup, (int)_targetAgeGroup);
                FindOrCreateDatabase();
            }
            _levelNumber = source.levelNumber;
            _levelName = source.levelName;
            _levelSubtitle = source.levelSubtitle;
            _levelEndTip = source.levelEndTip;
            _isUnlockedByDefault = source.isUnlockedByDefault;
            _isPremadeLevel = source.isPremadeLevel;
            _enableTimer = source.enableTimer;
            _timerDurationSeconds = source.timerDurationSeconds > 0f ? source.timerDurationSeconds : 60f;
            _themePresetName = source.themePresetName;
            _levelThemeColor = source.levelThemeColor;
            _levelBackgroundSprite = source.levelBackgroundSprite;
            _pages = new List<PageData>();
            
            foreach (var page in source.pages)
            {
                _pages.Add(ClonePageData(page));
            }
        }

        private PageData ClonePageData(PageData page)
        {
            if (page == null) return new PageData();
            return new PageData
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
                additionMinusCountMode = page.additionMinusCountMode,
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
                sequenceNumberMode = page.sequenceNumberMode,
                sequenceNumberRepeatMode = page.sequenceNumberRepeatMode,
                sequenceSlotCount = page.sequenceSlotCount,
                sequenceColorCount = page.sequenceColorCount,
                sequenceMinStart = page.sequenceMinStart,
                sequenceMaxStart = page.sequenceMaxStart,
                sequenceMinStep = page.sequenceMinStep,
                sequenceMaxStep = page.sequenceMaxStep,
                sequenceAllowBackwards = page.sequenceAllowBackwards,
                crosswordWords = page.crosswordWords != null ? new List<string>(page.crosswordWords) : new List<string>(),
                crosswordGridRows = page.crosswordGridRows,
                crosswordGridColumns = page.crosswordGridColumns,
                crosswordAllowDiagonals = page.crosswordAllowDiagonals,
                crosswordAllowBackwards = page.crosswordAllowBackwards,
                spellingMinNumber = page.spellingMinNumber,
                spellingMaxNumber = page.spellingMaxNumber,
                spellingQuestionCount = page.spellingQuestionCount,
                spellingCustomNumbers = page.spellingCustomNumbers != null ? new List<int>(page.spellingCustomNumbers) : new List<int>(),
                spellingHintMode = page.spellingHintMode,
                countingPremadeSlotPrefab = page.countingPremadeSlotPrefab,
                countingPremadeSlotData = page.countingPremadeSlotData,
                recallPremadeSlotPrefab = page.recallPremadeSlotPrefab,
                recallPremadeSlotData = page.recallPremadeSlotData,
                showSoundButton = page.showSoundButton,
                soundButtonValue = page.soundButtonValue
            };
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
            GUI.FocusControl(null);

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
            asset.enableTimer = _enableTimer;
            asset.timerDurationSeconds = Mathf.Max(5f, _timerDurationSeconds);
            asset.themePresetName = _themePresetName;
            asset.levelThemeColor = _levelThemeColor;
            asset.levelBackgroundSprite = _levelBackgroundSprite;
            asset.pages = new List<PageData>(_pages.Count);
            foreach (var p in _pages)
            {
                if (p == null) continue;
                asset.pages.Add(new PageData
                {
                    gameType = p.gameType,
                    overrideLevelPremade = p.overrideLevelPremade,
                    dialogueLines = CopyDialogueLines(p.dialogueLines),
                    completionDialogueLines = CopyDialogueLines(p.completionDialogueLines),
                    countingSlotCount = p.countingSlotCount,
                    countingMinCount = p.countingMinCount,
                    countingMaxCount = p.countingMaxCount,
                    countingDiceMode = p.countingDiceMode,
                    countingFingerMode = p.countingFingerMode,
                    countingActiveThemeName = p.countingActiveThemeName,
                    countingPremadeSlotPrefab = p.countingPremadeSlotPrefab,
                    countingPremadeSlotData = p.countingPremadeSlotData,
                    additionOperation = p.additionOperation,
                    additionSlotCount = p.additionSlotCount,
                    additionMinPerGrid = p.additionMinPerGrid,
                    additionMaxPerGrid = p.additionMaxPerGrid,
                    additionDiceMode = p.additionDiceMode,
                    additionFingerMode = p.additionFingerMode,
                    additionCountAddMode = p.additionCountAddMode,
                    additionMinusCountMode = p.additionMinusCountMode,
                    additionNumbersOnlyMode = p.additionNumbersOnlyMode,
                    additionMinOperandCount = p.additionMinOperandCount,
                    additionMaxOperandCount = p.additionMaxOperandCount,
                    additionMinNumberValue = p.additionMinNumberValue,
                    additionMaxNumberValue = p.additionMaxNumberValue,
                    additionActiveThemeName = p.additionActiveThemeName,
                    comparisonSlotCount = p.comparisonSlotCount,
                    comparisonMinVal = p.comparisonMinVal,
                    comparisonMaxVal = p.comparisonMaxVal,
                    comparisonMixAdditionEquations = p.comparisonMixAdditionEquations,
                    comparisonNumbersOnlyMode = p.comparisonNumbersOnlyMode,
                    comparisonActiveThemeName = p.comparisonActiveThemeName,
                    matchingLeftVariant = p.matchingLeftVariant,
                    matchingRightVariant = p.matchingRightVariant,
                    matchingSlotCount = p.matchingSlotCount,
                    matchingMinVal = p.matchingMinVal,
                    matchingMaxVal = p.matchingMaxVal,
                    matchingShuffleLeftColumn = p.matchingShuffleLeftColumn,
                    matchingObjectSlotPrefab = p.matchingObjectSlotPrefab,
                    recallSlotCount = p.recallSlotCount,
                    recallMinSequenceLength = p.recallMinSequenceLength,
                    recallMaxSequenceLength = p.recallMaxSequenceLength,
                    recallMinStartValue = p.recallMinStartValue,
                    recallMaxStartValue = p.recallMaxStartValue,
                    recallStep = p.recallStep,
                    recallCountBackwards = p.recallCountBackwards,
                    recallMinConsecutiveRevealed = p.recallMinConsecutiveRevealed,
                    recallMaxConsecutiveRevealed = p.recallMaxConsecutiveRevealed,
                    recallMinConsecutiveHidden = p.recallMinConsecutiveHidden,
                    recallMaxConsecutiveHidden = p.recallMaxConsecutiveHidden,
                    recallIsLearningMode = p.recallIsLearningMode,
                    recallIsSequenceFillMode = p.recallIsSequenceFillMode,
                    recallColorizeTextInsteadOfBox = p.recallColorizeTextInsteadOfBox,
                    recallScaleDownCardOnDrag = p.recallScaleDownCardOnDrag,
                    recallPremadeSlotPrefab = p.recallPremadeSlotPrefab,
                    recallPremadeSlotData = p.recallPremadeSlotData,
                    tracingSpellModeActive = p.tracingSpellModeActive,
                    tracingIsLearningMode = p.tracingIsLearningMode,
                    tracingCustomSpawnCount = p.tracingCustomSpawnCount,
                    tracingValuesToTrace = p.tracingValuesToTrace != null ? new List<string>(p.tracingValuesToTrace) : new List<string>(),
                    customGamePrefab = p.customGamePrefab,
                    howManySlotCount = p.howManySlotCount,
                    howManyMinCount = p.howManyMinCount,
                    howManyMaxCount = p.howManyMaxCount,
                    howManyDistractorCount = p.howManyDistractorCount,
                    howManyActiveThemeName = p.howManyActiveThemeName,
                    sequenceNumberMode = p.sequenceNumberMode,
                    sequenceNumberRepeatMode = p.sequenceNumberRepeatMode,
                    sequenceSlotCount = p.sequenceSlotCount,
                    sequenceColorCount = p.sequenceColorCount,
                    sequenceMinStart = p.sequenceMinStart,
                    sequenceMaxStart = p.sequenceMaxStart,
                    sequenceMinStep = p.sequenceMinStep,
                    sequenceMaxStep = p.sequenceMaxStep,
                    sequenceAllowBackwards = p.sequenceAllowBackwards,
                    crosswordWords = p.crosswordWords != null ? new List<string>(p.crosswordWords) : new List<string>(),
                    crosswordGridRows = p.crosswordGridRows,
                    crosswordGridColumns = p.crosswordGridColumns,
                    crosswordAllowDiagonals = p.crosswordAllowDiagonals,
                    crosswordAllowBackwards = p.crosswordAllowBackwards,
                    spellingMinNumber = p.spellingMinNumber,
                    spellingMaxNumber = p.spellingMaxNumber,
                    spellingQuestionCount = p.spellingQuestionCount,
                    spellingCustomNumbers = p.spellingCustomNumbers != null ? new List<int>(p.spellingCustomNumbers) : new List<int>(),
                    spellingHintMode = p.spellingHintMode,
                    showSoundButton = p.showSoundButton,
                    soundButtonValue = p.soundButtonValue
                });
            }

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
