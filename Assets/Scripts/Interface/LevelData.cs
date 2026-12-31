using System.Collections.Generic;
using UnityEngine;

namespace KidGame.Interface
{
    public enum AgeGroup
    {
        Age3To5,
        Age6To8,
        Age9To10
    }
    public enum GameType
    {
        Counting,
        Addition,
        Comparison,
        Matching,
        Recall,
        Tracing,
        Map,
        HowMany,
        Sequence,
        Crossword,
        Spelling
    }

    public enum ArithmeticOperation
    {
        Addition,
        Subtraction,
        Mixed
    }

    [System.Serializable]
    public class DialogueLine
    {
        [TextArea(2, 4)]
        public string text;
        [Tooltip("Optional animator trigger parameter for dialogue mascot.")]
        public string mascotAnimationTrigger;
    }

    [System.Serializable]
    public class PageData
    {
        [Tooltip("The game mode/type to play on this page.")]
        public GameType gameType = GameType.Counting;

        [Tooltip("If true, overrides the level-wide Is Premade Level toggle for this page so it uses procedural mode.")]
        public bool overrideLevelPremade = false;

        [Tooltip("Optional list of dialogue popup speech lines at the start of this page.")]
        public List<DialogueLine> dialogueLines = new List<DialogueLine>();

        [Tooltip("Optional list of dialogue popup speech lines shown on page task completion.")]
        public List<DialogueLine> completionDialogueLines = new List<DialogueLine>();

        [Header("Counting Game Settings")]
        public int countingSlotCount = 5;
        public int countingMinCount = 1;
        public int countingMaxCount = 20;
        public bool countingDiceMode = false;
        public bool countingFingerMode = false;
        [Tooltip("The active theme name to restrict object spawning. Leave empty to use all themes.")]
        public string countingActiveThemeName;
        public GameObject countingPremadeSlotPrefab;
        public PremadeSlotData countingPremadeSlotData;

        [Header("Addition Game Settings")]
        public ArithmeticOperation additionOperation = ArithmeticOperation.Addition;
        public int additionSlotCount = 5;
        public int additionMinPerGrid = 1;
        public int additionMaxPerGrid = 12;
        public bool additionDiceMode = false;
        public bool additionFingerMode = false;
        public bool additionCountAddMode = false;
        public bool additionMinusCountMode = false;
        public bool additionNumbersOnlyMode = false;
        [Range(2, 5)] public int additionMinOperandCount = 2;
        [Range(2, 5)] public int additionMaxOperandCount = 3;
        public int additionMinNumberValue = 1;
        public int additionMaxNumberValue = 50;
        [Tooltip("The active theme name to restrict object spawning. Leave empty to use all themes.")]
        public string additionActiveThemeName;

        [Header("Comparison Game Settings")]
        public int comparisonSlotCount = 3;
        public int comparisonMinVal = 1;
        public int comparisonMaxVal = 10;
        public bool comparisonMixAdditionEquations = true;
        public bool comparisonNumbersOnlyMode = false;
        [Tooltip("The active theme name to restrict object spawning. Leave empty to use all themes.")]
        public string comparisonActiveThemeName;

        [Header("Matching Game Settings")]
        public KidGame.Mechanics.Matching.MatchVariant matchingLeftVariant = KidGame.Mechanics.Matching.MatchVariant.Number;
        public KidGame.Mechanics.Matching.MatchVariant matchingRightVariant = KidGame.Mechanics.Matching.MatchVariant.Word;
        public int matchingSlotCount = 5;
        public int matchingMinVal = 1;
        public int matchingMaxVal = 10;
        public bool matchingShuffleLeftColumn = false;
        public GameObject matchingObjectSlotPrefab;

        [Header("Recall Game Settings")]
        public int recallSlotCount = 4;
        public int recallMinSequenceLength = 5;
        public int recallMaxSequenceLength = 10;
        public int recallMinStartValue = 1;
        public int recallMaxStartValue = 20;
        public int recallStep = 1;
        public bool recallCountBackwards = false;
        public int recallMinConsecutiveRevealed = 1;
        public int recallMaxConsecutiveRevealed = 2;
        public int recallMinConsecutiveHidden = 1;
        public int recallMaxConsecutiveHidden = 2;
        public bool recallIsLearningMode = true;
        public bool recallIsSequenceFillMode = false;
        public bool recallColorizeTextInsteadOfBox = false;
        public bool recallScaleDownCardOnDrag = false;
        public GameObject recallPremadeSlotPrefab;
        public PremadeSlotData recallPremadeSlotData;

        [Header("Tracing Game Settings")]
        public bool tracingSpellModeActive = false;
        public bool tracingIsLearningMode = true;
        public List<string> tracingValuesToTrace = new List<string>();
        public int tracingCustomSpawnCount = 1;

        [Header("Map / Custom Game Settings")]
        [Tooltip("Custom / Map game mode prefab. Spawns directly into the scene as an independent game mode without using slots.")]
        public GameObject customGamePrefab;

        [Header("How Many Game Settings")]
        [Tooltip("Number of distinct object types to count in the bottom slots.")]
        public int howManySlotCount = 4;
        public int howManyMinCount = 1;
        public int howManyMaxCount = 6;
        [Tooltip("Optional extra object types spawned in the box that are NOT in the bottom slots.")]
        public int howManyDistractorCount = 0;
        [Tooltip("Optional theme name to restrict object spawning. Leave empty to use all objects.")]
        public string howManyActiveThemeName;

        [Header("Sequence Game Settings")]
        [Tooltip("If true, generates number sequences instead of ABAB color patterns.")]
        public bool sequenceNumberMode = false;
        [Tooltip("In Number Sequence Mode, use repeating ABAB numbers (e.g. 1, 2, 1, 2 -> 1) instead of arithmetic steps.")]
        public bool sequenceNumberRepeatMode = false;
        [Tooltip("Number of pattern rows per round.")]
        public int sequenceSlotCount = 6;
        [Tooltip("Number of distinct colors used in Color Mode.")]
        [Range(2, 6)] public int sequenceColorCount = 2;
        [Tooltip("Minimum starting number in Number Sequence Mode.")]
        public int sequenceMinStart = 1;
        [Tooltip("Maximum starting number in Number Sequence Mode.")]
        public int sequenceMaxStart = 20;
        [Tooltip("Minimum step between consecutive numbers in Number Sequence Mode.")]
        public int sequenceMinStep = 1;
        [Tooltip("Maximum step between consecutive numbers in Number Sequence Mode.")]
        public int sequenceMaxStep = 5;
        [Tooltip("Allow descending number sequences (e.g. 12, 10, 8, 6 -> 4).")]
        public bool sequenceAllowBackwards = false;

        [Header("Crossword / Word Search Settings")]
        [Tooltip("Words to hide in the letter grid (e.g. CAT, DOG, SUN).")]
        public List<string> crosswordWords = new List<string>();
        [Range(4, 14)] public int crosswordGridRows = 9;
        [Range(4, 14)] public int crosswordGridColumns = 9;
        public bool crosswordAllowDiagonals = false;
        public bool crosswordAllowBackwards = false;

        [Header("Spelling Game Settings")]
        public int spellingMinNumber = 1;
        public int spellingMaxNumber = 100;
        [Range(1, 10)] public int spellingQuestionCount = 1;
        [Tooltip("Optional explicit list of numbers to spell in order. Leave empty to pick random numbers between Min and Max.")]
        public List<int> spellingCustomNumbers = new List<int>();
        [Tooltip("Show the full answer faded out and restore each letter's color as the player types it.")]
        public bool spellingHintMode = false;

        [Header("Sound Button Settings")]
        [Tooltip("Show the scene-level Sound button on this page. Independent of the Tracing game, which " +
                 "always shows the button so the traced letter/number can be heard.")]
        public bool showSoundButton = false;

        [Tooltip("What the Sound button plays when tapped. Accepts a number (\"7\") or a letter (\"B\"). " +
                 "Loaded from Resources/Audio/Numbers/ or Resources/Audio/A - Z/.")]
        public string soundButtonValue = "";
    }

    [CreateAssetMenu(fileName = "NewLevelData", menuName = "Level Select/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Header("Target Age Group")]
        public AgeGroup targetAgeGroup = AgeGroup.Age3To5;

        [Header("Level Information")]
        public int levelNumber;
        public string levelName;
        public string levelSubtitle;
        [TextArea(2, 4)]
        public string levelEndTip;
        public bool isUnlockedByDefault = false;
        public bool isPremadeLevel = false;

        [Header("Countdown Timer (Optional)")]
        [Tooltip("If enabled, the level counts down from Timer Duration Seconds and ends when time runs out.")]
        public bool enableTimer = false;
        [Tooltip("Countdown duration in seconds when Enable Timer is checked.")]
        public float timerDurationSeconds = 60f;

        [Header("Visual Theme")]
        [Tooltip("The preset theme name from ThemeDatabase. If selected, overrides theme color and background sprite.")]
        public string themePresetName;
        public Color levelThemeColor = Color.white;
        public Sprite levelBackgroundSprite;

        [Header("Pages (Rounds)")]
        public List<PageData> pages = new List<PageData>();

        [Header("Legacy (Fallback)")]
        [Tooltip("Scene to load if not using the dynamic scriptable game scene.")]
        public string sceneToLoad = "Game";
        public Sprite levelIcon;
    }

    public static class AgeGroupUtility
    {
        public static AgeGroup FromAge(int age)
        {
            if (age <= 5) return AgeGroup.Age3To5;
            if (age <= 8) return AgeGroup.Age6To8;
            return AgeGroup.Age9To10;
        }

        public static AgeGroup FromPlayerPrefsString(string ageGroupStr)
        {
            if (string.IsNullOrEmpty(ageGroupStr)) return AgeGroup.Age3To5;

            switch (ageGroupStr.Trim())
            {
                case "6-8":
                case "Age6To8":
                    return AgeGroup.Age6To8;
                case "9-10":
                case "Age9To10":
                    return AgeGroup.Age9To10;
                default:
                    return AgeGroup.Age3To5;
            }
        }

        public static string ToPlayerPrefsString(AgeGroup ageGroup)
        {
            switch (ageGroup)
            {
                case AgeGroup.Age6To8:
                    return "6-8";
                case AgeGroup.Age9To10:
                    return "9-10";
                default:
                    return "3-5";
            }
        }

        public static AgeGroup GetActiveAgeGroup()
        {
            string storedGroup = PlayerPrefs.GetString("PlayerAgeGroup", "");
            if (!string.IsNullOrEmpty(storedGroup))
            {
                return FromPlayerPrefsString(storedGroup);
            }

            return FromAge(PlayerPrefs.GetInt("PlayerAge", 5));
        }

        public static string GetUnlockedKey(AgeGroup ageGroup, int levelNumber)
        {
            return ageGroup == AgeGroup.Age3To5
                ? $"Level_Unlocked_{levelNumber}"
                : $"Level_Unlocked_{ageGroup}_{levelNumber}";
        }

        public static string GetStarsKey(AgeGroup ageGroup, int levelNumber)
        {
            return ageGroup == AgeGroup.Age3To5
                ? $"Level_Stars_{levelNumber}"
                : $"Level_Stars_{ageGroup}_{levelNumber}";
        }
    }
}