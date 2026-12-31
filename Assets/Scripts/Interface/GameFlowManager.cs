using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using KidGame.Mechanics.Counting;
using KidGame.Mechanics.Addition;
using KidGame.Mechanics.Comparison;
using KidGame.Mechanics.Matching;
using KidGame.Mechanics.NumberRecall;
using KidGame.Mechanics.Tracing;
using KidGame.Mechanics.HowMany;
using KidGame.Mechanics.Sequence;
using KidGame.Mechanics.Crossword;
using KidGame.Mechanics.Spelling;

namespace KidGame.Interface
{
    public class GameFlowManager : MonoBehaviour
    {
        public static GameFlowManager Instance { get; private set; }

        public static LevelData ActiveLevel { get; set; }

        [Header("Fallback Settings (For Editor Testing)")]
        [SerializeField] private LevelDatabase levelDatabase;
        [SerializeField] private LevelDatabase age6To8Database;
        [SerializeField] private LevelDatabase age9To10Database;
        [SerializeField] private ThemeDatabase themeDatabase;
        [SerializeField] private AgeGroup testAgeGroup = AgeGroup.Age3To5;
        [SerializeField] private int testLevelIndex;

        [Header("Game Mode Prefabs — Portrait")]
        [SerializeField] private GameObject countingPortraitGo;
        [SerializeField] private GameObject additionPortraitGo;
        [SerializeField] private GameObject comparisonPortraitGo;
        [SerializeField] private GameObject matchingPortraitGo;
        [SerializeField] private GameObject recallPortraitGo;
        [SerializeField] private GameObject tracingPortraitGo;
        [SerializeField] private GameObject howManyPortraitGo;
        [SerializeField] private GameObject sequencePortraitGo;
        [SerializeField] private GameObject crosswordPortraitGo;
        [SerializeField] private GameObject spellingPortraitGo;

        [Header("Game Mode Prefabs — Landscape")]
        [SerializeField] private GameObject countingLandscapeGo;
        [SerializeField] private GameObject additionLandscapeGo;
        [SerializeField] private GameObject comparisonLandscapeGo;
        [SerializeField] private GameObject matchingLandscapeGo;
        [SerializeField] private GameObject recallLandscapeGo;
        [SerializeField] private GameObject tracingLandscapeGo;
        [SerializeField] private GameObject howManyLandscapeGo;
        [SerializeField] private GameObject sequenceLandscapeGo;
        [SerializeField] private GameObject crosswordLandscapeGo;
        [SerializeField] private GameObject spellingLandscapeGo;

        [Header("UI Visual Styling References")]
        [SerializeField] private Image gameBackgroundImg;
        [SerializeField] private Image[] themeImages;
        [SerializeField] private GameObject[] themeOutlines;

        [Header("Always Interactable Next Buttons (Fallback)")]
        [SerializeField] private Button[] alwaysInteractableButtons;

        private Button _activeNextButton;


        [Header("Dialogue UI References")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private GameObject dialogueMessageBox;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private Button dialogueCloseButton;
        [SerializeField] private Animator dialogueMascotAnimator;
        [SerializeField] private SpriteRenderer dialogueMascotSpriteRenderer;

        [Header("Mascot Animation")]
        [SerializeField] private Animator mascotAnimator;
        [SerializeField] private string mascotCorrectTrigger = "";
        [SerializeField] private string mascotWrongTrigger = "isNoIdea";
        [SerializeField] private string mascotWowedTrigger = "isHappy";
        [SerializeField] private string mascotVictoryTrigger = "isWinner";

        [Header("Game End Panel")]
        [SerializeField] private GameObject gameEndPanel;
        [SerializeField] private RectTransform endPanelBackground;     // Brown background panel
        [SerializeField] private TMP_Text lessonCompleteText;           // "LESSON COMPLETE!" text
        [SerializeField] private RectTransform endSphere;                // White sphere/dome shape
        [SerializeField] private GameObject endMascotObject;            // End mascot object
        [SerializeField] private GameObject endMascotVfxObject;         // End mascot VFX prefab (e.g. FX_Glimmer_Yellow)
        [SerializeField] private Animator endMascotAnimator;            // Mascot animator (isWinner loop)
        [SerializeField] private TMP_Text greatJobText;                 // "Great Job!" text

        [Header("Debug / Perf Testing")]
        [Tooltip("If true, clicking Continue/Next skips to the next page without requiring the current page's task to be completed.")]
        [SerializeField] private bool allowSkipIncompletePages = false;
        [Tooltip("Disables all mascot GameObjects and animation triggers for this build. Used to isolate whether mascot animation is a source of in-game lag.")]
        [SerializeField] private bool disableMascotAnimations = false;
        [SerializeField] private GameObject endConfettiObject;          // Confetti object
        [SerializeField] private Animator endConfettiAnimator;          // Confetti sprite animator
        [SerializeField] private TMP_Text endTipsText;
        [SerializeField] private Image[] endStars = new Image[3];
        [Tooltip("Sprite used for earned/collected stars.")]
        [SerializeField] private Sprite activeStarSprite;
        [Tooltip("Sprite used for unearned/empty stars.")]
        [SerializeField] private Sprite inactiveStarSprite;
        [SerializeField] private Color activeStarColor = Color.yellow;
        [SerializeField] private Color inactiveStarColor = new Color(1f, 1f, 1f, 0.2f);
        [SerializeField] private Button endHomeButton;                  // Home button
        [SerializeField] private Button endNextButton;                  // Next button
        [SerializeField] private Image endNextButtonBg;                 // Next button bg image (tinted next level color)
        [SerializeField] private GameObject endNoNextLevelPanel;        // Panel shown when no next level exists

        [Header("Number Sound Button")]
        [Tooltip("Scene-level Number Sound button. Lives in the Game scene rather than inside a game mode prefab, " +
                 "so it is shown only while the Tracing game is the active page.")]
        [SerializeField] private GameObject numberSoundButton;

        [Header("Game End Panel Animation Timing")]
        [Tooltip("Time delay in seconds between each star animation on the end panel.")]
        [SerializeField] private float starAnimationInterval = 0.55f;
        [Tooltip("Duration of each star scale pop animation.")]
        [SerializeField] private float starScaleDuration = 0.35f;

        [Header("Countdown Timer")]
        [Tooltip("The Timer root GameObject (Pause Header/Panel/Timer). Auto-found if left empty.")]
        [SerializeField] private GameObject timerRoot;
        [Tooltip("The TMP_Text inside Timer. Auto-found if left empty.")]
        [SerializeField] private TMP_Text timerText;

        // State variables
        private int _currentPageIndex = 0;
        public int CurrentPageIndex => _currentPageIndex;
        private int _totalMistakes = 0;
        private int _totalCorrectRequired = 0;
        private int _correctAchievedCount = 0;
        private int _consecutiveRightAnswers = 0;
        private bool _isLevelCompleted = false;
        private bool _timerActive = false;
        private float _remainingSeconds = 0f;
        private int _lastDisplayedWholeSecond = -1;

        private GameObject _activeGameModeInstance;

        private Coroutine _dialogueCoroutine;
        private Coroutine _typewriterCoroutine;
        private bool _isTyping = false;
        private string _currentFullText = "";
        private bool _skipDialogueDelay = false;
        private bool _hasTriggeredCompletionDialogueForCurrentPage = false;
        private int _activeDialogueLineIndex = 0;
        private bool _isCompletionDialogueActive = false;
        private float _lastDialogueActivityTime;
        private bool _hasPlayedInactivityAnimation = false;
        [SerializeField] private float dialogueInactivityTimeout = 8f;
        private bool _isTransitioningPage = false;
        // Dirty flag: set true when a game event may have completed the round.
        // This avoids polling IsCurrentRoundCompleted() every frame.
        private bool _roundCompletionDirty = false;
        private float _lineDisplayStartTime = 0f;

        private float _lastGameplayActivityTime;
        private bool _hasPlayedGameplayInactivity = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeGameResolution()
        {
            #if UNITY_EDITOR
            // Do not apply resolution capping in the Unity Editor to keep the game view crisp and sharp
            Debug.Log("[GameFlowManager] Running in Unity Editor. Resolution capping disabled to ensure a sharp preview.");
            return;
            #endif

            // Detect if the device is a tablet based on screen diagonal size in inches
            bool isTablet = false;
            if (Screen.dpi > 0)
            {
                float widthInches = Screen.width / Screen.dpi;
                float heightInches = Screen.height / Screen.dpi;
                float diagonalInches = Mathf.Sqrt(widthInches * widthInches + heightInches * heightInches);
                
                // Tablets generally have a diagonal screen size larger than 6.5 inches
                if (diagonalInches > 6.5f)
                {
                    isTablet = true;
                }
            }
            
            #if UNITY_IOS
            if (UnityEngine.iOS.Device.generation.ToString().Contains("iPad"))
            {
                isTablet = true;
            }
            #endif

            // Set high-density target resolutions: 1440p (QHD) for phones, 2048p (2K+) for tablets
            int maxResolutionHeight = isTablet ? 2048 : 1440;

            // Weak devices cannot push that many pixels. Scaling this with the tier is a fill-rate lever,
            // but skipped when neverDropQuality is active so game visual quality never drops.
            if (DeviceManager.Instance == null || !DeviceManager.Instance.neverDropQuality)
            {
                switch (DeviceManager.CurrentTier)
                {
                    case DeviceManager.DeviceTier.UltraLow:
                        maxResolutionHeight = Mathf.Min(maxResolutionHeight, 720);
                        break;
                    case DeviceManager.DeviceTier.Low:
                        maxResolutionHeight = Mathf.Min(maxResolutionHeight, 1080);
                        break;
                }
            }

            if (Screen.currentResolution.height > maxResolutionHeight)
            {
                int targetWidth = Mathf.RoundToInt(maxResolutionHeight * ((float)Screen.width / Screen.height));
                Screen.SetResolution(targetWidth, maxResolutionHeight, true);
                Debug.Log($"[GameFlowManager] Tablet={isTablet}, Tier={DeviceManager.CurrentTier}. Setting screen resolution to: {targetWidth}x{maxResolutionHeight}");
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            if (disableMascotAnimations)
            {
                ApplyMascotAnimationsDisabled();
            }

            #if UNITY_EDITOR
            testLevelIndex = testLevelIndex - 1;
            if (levelDatabase == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:LevelDatabase");
                if (guids.Length > 0)
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                    levelDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDatabase>(path);
                }
            }
            if (themeDatabase == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ThemeDatabase");
                if (guids.Length > 0)
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                    themeDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeDatabase>(path);
                }
            }
            #endif

            // If playing directly in the editor, load a fallback test level from the selected testAgeGroup database
            if (ActiveLevel == null)
            {
                LevelDatabase testDb = GetDatabaseForAgeGroup(testAgeGroup);
                if (testDb != null && testLevelIndex >= 0 && testLevelIndex < testDb.allLevels.Count)
                {
                    ActiveLevel = testDb.allLevels[testLevelIndex];
                }
            }

            if (ActiveLevel == null)
            {
                Debug.LogWarning("[GameFlowManager] No active LevelData found. Please load from Level Select screen.");
                return;
            }

            // Apply theme color & background immediately before the curtain opens
            // so the player never sees un-themed default UI during the transition.
            ApplyVisualTheme();

            StartCoroutine(InitializeLevelAfterTransition());
        }

        /// <summary>
        /// Debug/perf-testing toggle: hard-disables every mascot GameObject so no mascot
        /// Animator (and its per-frame sprite-swap flipbook animation) runs at all in this
        /// build. Used to isolate whether mascot animation is a source of in-game lag.
        /// </summary>
        private void ApplyMascotAnimationsDisabled()
        {
            if (mascotAnimator != null) mascotAnimator.gameObject.SetActive(false);
            if (dialogueMascotAnimator != null) dialogueMascotAnimator.gameObject.SetActive(false);
            if (endMascotObject != null) endMascotObject.SetActive(false);
        }

        /// <summary>
        /// Waits for the curtain transition to finish opening before running the heavy level
        /// initialization (game mode instantiation, slot spawning, etc.).
        /// This prevents the 60ms+ frame spike visible in the profiler.
        /// </summary>
        private IEnumerator InitializeLevelAfterTransition()
        {
            // Lock orientation once per session on first level load
            OrientationManager.LockToCurrentOrientation();

            // Wait until the SceneTransitionManager has finished its opening animation.
            if (SceneTransitionManager.Instance != null)
            {
                while (SceneTransitionManager.Instance.IsTransitioning)
                {
                    yield return null;
                }
            }

            // Give the renderer one more frame to settle after the curtain is fully open
            yield return null;

            InitializeLevel();

            // Play a random gameplay track from playlist once curtains are opened and level is initialized
            KidGame.Audio.AudioManager.Instance?.PlayRandomGameplayBgm();
        }


        private void Update()
        {
            if (_timerActive && !_isLevelCompleted)
            {
                bool dialogueBlocking = (dialoguePanel != null && dialoguePanel.activeSelf);
                if (!dialogueBlocking)
                {
                    _remainingSeconds -= Time.deltaTime;
                    if (_remainingSeconds <= 0f)
                    {
                        _remainingSeconds = 0f;
                        _timerActive = false;
                        UpdateTimerDisplay();
                        CompleteLevel(timedOut: true);
                        return;
                    }
                    UpdateTimerDisplay();
                }
            }

            // Hide the main gameplay mascot when dialogue shows
            if (!disableMascotAnimations && mascotAnimator != null)
            {
                bool shouldShowMascot = dialoguePanel != null && !dialoguePanel.activeSelf;
                if (mascotAnimator.gameObject.activeSelf != shouldShowMascot)
                {
                    mascotAnimator.gameObject.SetActive(shouldShowMascot);
                }
            }

            if (dialoguePanel != null && dialoguePanel.activeSelf && !_hasPlayedInactivityAnimation)
            {
                if (Time.time - _lastDialogueActivityTime > dialogueInactivityTimeout)
                {
                    _hasPlayedInactivityAnimation = true;
                    if (dialogueMascotAnimator != null)
                    {
                        dialogueMascotAnimator.SetTrigger("isHi");
                    }
                    if (dialogueMascotSpriteRenderer != null)
                    {
                        dialogueMascotSpriteRenderer.flipX = false;
                    }
                }
            }

            // Only check round completion when signalled by a game event (dirty flag)
            // This prevents expensive per-frame tracer iteration
            if (_roundCompletionDirty && !_isTransitioningPage && !_hasTriggeredCompletionDialogueForCurrentPage)
            {
                _roundCompletionDirty = false;
                if (IsCurrentRoundCompleted())
                {
                    if (ActiveLevel != null && _currentPageIndex < ActiveLevel.pages.Count)
                    {
                        PageData page = ActiveLevel.pages[_currentPageIndex];
                        _hasTriggeredCompletionDialogueForCurrentPage = true;

                        _isCompletionDialogueActive = true;
                        if (page.completionDialogueLines != null && page.completionDialogueLines.Count > 0)
                        {
                            StartDialogueSequence(page.completionDialogueLines, () => {
                                ProceedAfterPageCompletion();
                            });
                        }
                        else
                        {
                            StartCoroutine(DelayedProceedAfterPageCompletion(0.5f));
                        }
                    }
                }
            }

            // Gameplay inactivity check (2 minutes = 120 seconds) triggers isHi with flipX
            if (dialoguePanel != null && !dialoguePanel.activeSelf && !_hasPlayedGameplayInactivity)
            {
                if (Time.time - _lastGameplayActivityTime > 120f)
                {
                    _hasPlayedGameplayInactivity = true;
                    if (mascotAnimator != null)
                    {
                        mascotAnimator.SetTrigger("isHi");
                        var sr = mascotAnimator.GetComponent<SpriteRenderer>();
                        if (sr != null) sr.flipX = false;
                    }
                }
            }
        }

        /// <summary>
        /// Called by game managers (tracers, answer zones, etc.) whenever a player action
        /// may have completed the round. Avoids polling IsCurrentRoundCompleted() every frame.
        /// </summary>
        public void NotifyRoundStateChanged()
        {
            _roundCompletionDirty = true;
        }

        private void InitializeLevel()
        {
            _currentPageIndex = 0;
            _totalMistakes = 0;
            _totalCorrectRequired = 0;
            _correctAchievedCount = 0;
            _consecutiveRightAnswers = 0;
            _isLevelCompleted = false;
            _lastGameplayActivityTime = Time.time;
            _hasPlayedGameplayInactivity = false;

            SetupLevelTimer();

            // Apply theme styling
            ApplyVisualTheme();

            if (dialogueCloseButton != null)
            {
                dialogueCloseButton.onClick.RemoveAllListeners();
                dialogueCloseButton.onClick.AddListener(OnDialogueCloseButtonClicked);
            }

            if (gameEndPanel != null)
            {
                gameEndPanel.SetActive(false);
            }

            // Calculate total correct actions required across all pages
            foreach (var page in ActiveLevel.pages)
            {
                if (page == null) continue;
                switch (page.gameType)
                {
                    case GameType.Counting:
                        _totalCorrectRequired += page.countingSlotCount;
                        break;
                    case GameType.HowMany:
                        _totalCorrectRequired += page.howManySlotCount;
                        break;
                    case GameType.Sequence:
                        _totalCorrectRequired += page.sequenceSlotCount;
                        break;
                    case GameType.Crossword:
                        _totalCorrectRequired += (page.crosswordWords != null && page.crosswordWords.Count > 0) ? page.crosswordWords.Count : 5;
                        break;
                    case GameType.Spelling:
                        _totalCorrectRequired += (page.spellingCustomNumbers != null && page.spellingCustomNumbers.Count > 0) ? page.spellingCustomNumbers.Count : Mathf.Max(1, page.spellingQuestionCount);
                        break;
                    case GameType.Addition:
                        _totalCorrectRequired += page.additionSlotCount;
                        break;
                    case GameType.Comparison:
                        _totalCorrectRequired += page.comparisonSlotCount;
                        break;
                    case GameType.Matching:
                        _totalCorrectRequired += page.matchingSlotCount;
                        break;
                    case GameType.Recall:
                        _totalCorrectRequired += page.recallSlotCount;
                        break;
                    case GameType.Tracing:
                        // Tracing mode (excluding spell mode) has no mistakes/drops, so we treat it specially
                        if (page.tracingSpellModeActive)
                        {
                            // In spelling mode, each letter of the spelled word requires a drop
                            _totalCorrectRequired += GetSpellingLettersCount(page);
                        }
                        break;
                    case GameType.Map:
                        if (page.recallPremadeSlotData != null && page.recallPremadeSlotData.rows != null)
                        {
                            int count = 0;
                            foreach (var r in page.recallPremadeSlotData.rows)
                            {
                                if (r != null && r.boxes != null)
                                {
                                    foreach (var b in r.boxes)
                                    {
                                        if (b != null && b.isAnswerBox) count++;
                                    }
                                }
                            }
                            _totalCorrectRequired += count > 0 ? count : 20;
                        }
                        else
                        {
                            _totalCorrectRequired += 20;
                        }
                        break;
                }
            }

            LoadPage(0);
        }

        public Color GetActiveThemeColor()
        {
            if (ActiveLevel == null) return Color.white;

            Color themeColor = ActiveLevel.levelThemeColor;
            if (themeDatabase != null && !string.IsNullOrEmpty(ActiveLevel.themePresetName))
            {
                var preset = themeDatabase.GetPreset(ActiveLevel.themePresetName);
                if (preset != null)
                {
                    themeColor = preset.themeColor;
                }
            }
            themeColor.a = 1f; // Force alpha to 1.0 so theme colors are never transparent
            return themeColor;
        }

        private void ApplyVisualTheme()
        {
            if (ActiveLevel == null)
            {
                Debug.LogWarning("[GameFlowManager] ApplyVisualTheme aborted: ActiveLevel is null!");
                return;
            }

            Color themeColor = GetActiveThemeColor();
            themeColor.a = 1f; // Force alpha to 1.0 (fully visible) so theme colors aren't invisible
            Sprite bgSprite = ActiveLevel.levelBackgroundSprite;

            Debug.Log($"[GameFlowManager] ApplyVisualTheme: Styling {ActiveLevel.levelName} with color {themeColor}. Images: {(themeImages != null ? themeImages.Length : 0)}, Outlines: {(themeOutlines != null ? themeOutlines.Length : 0)}");

            // Check for theme preset override for background
            if (themeDatabase != null && !string.IsNullOrEmpty(ActiveLevel.themePresetName))
            {
                var preset = themeDatabase.GetPreset(ActiveLevel.themePresetName);
                if (preset != null)
                {
                    bgSprite = preset.backgroundSprite;
                }
            }

            // Apply theme colors to configured images
            if (themeImages != null)
            {
                foreach (var img in themeImages)
                {
                    if (img != null) img.color = themeColor;
                }
            }

            // Apply theme colors to configured outlines
            if (themeOutlines != null)
            {
                foreach (var go in themeOutlines)
                {
                    if (go != null)
                    {
                        var outlines = go.GetComponents<UnityEngine.UI.Outline>();
                        foreach (var outline in outlines)
                        {
                            if (outline != null) outline.effectColor = themeColor;
                        }
                    }
                }
            }

            // Apply background sprite
            if (gameBackgroundImg != null && bgSprite != null)
            {
                gameBackgroundImg.sprite = bgSprite;
            }

            // Customize transition curtains color
            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.SetCurtainColor(themeColor);
            }
        }

        private List<Transform> GetGameplayContainers(GameObject gameModeInstance)
        {
            List<Transform> containers = new List<Transform>();
            if (gameModeInstance == null) return containers;

            foreach (Transform child in gameModeInstance.GetComponentsInChildren<Transform>(true))
            {
                string nameLower = child.name.ToLower();
                if (nameLower.Contains("board") || 
                    nameLower.Contains("background") || 
                    nameLower.Contains("bg") || 
                    nameLower.Contains("frame") || 
                    nameLower.Contains("header") || 
                    nameLower.Contains("pause") ||
                    nameLower.Contains("answer grid") ||
                    nameLower.Contains("answergrid"))
                {
                    continue;
                }

                if (nameLower.Contains("container") || 
                    nameLower.Contains("content") || 
                    nameLower.Contains("grid") || 
                    nameLower.Contains("column") || 
                    nameLower.Contains("slots"))
                {
                    bool hasParentAlreadyAdded = false;
                    foreach (var c in containers)
                    {
                        if (child.IsChildOf(c))
                        {
                            hasParentAlreadyAdded = true;
                            break;
                        }
                    }
                    if (!hasParentAlreadyAdded)
                    {
                        containers.Add(child);
                    }
                }
            }
            return containers;
        }

        private void LoadPage(int index)
        {
            if (ActiveLevel == null || index < 0 || index >= ActiveLevel.pages.Count) return;

            _currentPageIndex = index;
            PageData page = ActiveLevel.pages[index];

            _hasTriggeredCompletionDialogueForCurrentPage = false;
            _isCompletionDialogueActive = false;

            // Find slot containers on the old page and pop them out
            var oldContainers = GetGameplayContainers(_activeGameModeInstance);
            if (oldContainers.Count > 0)
            {
                int completedCount = 0;
                foreach (var container in oldContainers)
                {
                    container.DOKill();
                    container.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InQuad).OnComplete(() =>
                    {
                        completedCount++;
                        if (completedCount == oldContainers.Count)
                        {
                            DeactivateAllGameModes();
                            SetupNewPage(page);
                        }
                    });
                }
            }
            else
            {
                DeactivateAllGameModes();
                SetupNewPage(page);
            }
        }

        private void SetupNewPage(PageData page)
        {
            _isTransitioningPage = false;
            // Configure the specific manager
            ConfigureAndSetupGameMode(page);

            // Start active game mode immediately so it is visible in the background
            StartActiveGameMode(page.gameType);

            // Pop in the new slot containers
            var newContainers = GetGameplayContainers(_activeGameModeInstance);
            foreach (var container in newContainers)
            {
                container.DOKill();
                container.localScale = Vector3.zero;
                container.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack);
            }

            // Dialogue popup check
            if (page.dialogueLines != null && page.dialogueLines.Count > 0)
            {
                StartDialogueSequence(page.dialogueLines, null);
            }
            else
            {
                if (dialoguePanel != null) dialoguePanel.SetActive(false);
            }

            _lastGameplayActivityTime = Time.time;
            _hasPlayedGameplayInactivity = false;

            if (mascotAnimator != null)
            {
                mascotAnimator.SetTrigger("isIdle");
                var sr = mascotAnimator.GetComponent<SpriteRenderer>();
                if (sr != null) sr.flipX = true;
            }
        }

        private void OnDialogueCloseButtonClicked()
        {
            // Ignore accidental skips during the first 0.5 seconds of display (e.g. from finger release after tracing)
            if (Time.time - _lineDisplayStartTime < 0.5f) return;

            if (_isTyping)
            {
                // Instantly complete typing
                if (_typewriterCoroutine != null) StopCoroutine(_typewriterCoroutine);
                if (dialogueText != null) dialogueText.maxVisibleCharacters = _currentFullText.Length;
                _isTyping = false;
            }
            else
            {
                // Skip the delay and advance
                _skipDialogueDelay = true;
            }
        }

        private void DisplayActiveDialogueLine(DialogueLine line)
        {
            if (line == null) return;

            _lastDialogueActivityTime = Time.time;
            _hasPlayedInactivityAnimation = false;

            if (dialogueText != null)
            {
                string playerName = PlayerPrefs.GetString("PlayerName", "Kid");
                string processedLine = line.text.Replace("{PLAYERNAME}", playerName).Replace("{playername}", playerName);
                dialogueText.text = processedLine;
            }

            if (dialogueMascotAnimator != null && !string.IsNullOrEmpty(line.mascotAnimationTrigger))
            {
                dialogueMascotAnimator.SetTrigger(line.mascotAnimationTrigger);
            }

            if (dialogueMascotSpriteRenderer != null)
            {
                // Flip X if the trigger is "IsTalking"
                dialogueMascotSpriteRenderer.flipX = (!string.IsNullOrEmpty(line.mascotAnimationTrigger) && line.mascotAnimationTrigger == "IsTalking");
            }
        }

        private void OnDialogueClosed()
        {
            if (dialoguePanel != null) dialoguePanel.SetActive(false);

            if (dialogueMascotAnimator != null)
            {
                dialogueMascotAnimator.SetTrigger("IsIdle");
            }
            if (dialogueMascotSpriteRenderer != null)
            {
                dialogueMascotSpriteRenderer.flipX = false;
            }

            if (ActiveLevel != null && _currentPageIndex < ActiveLevel.pages.Count)
            {
                StartActiveGameMode(ActiveLevel.pages[_currentPageIndex].gameType);
            }
        }

        private void DeactivateAllGameModes()
        {
            if (_activeGameModeInstance != null)
            {
                Destroy(_activeGameModeInstance);
                _activeGameModeInstance = null;
            }

            // Hide the scene-level Number Sound button; StartActiveGameMode re-shows it for Tracing pages.
            if (numberSoundButton != null)
            {
                numberSoundButton.SetActive(false);
            }
        }

        private void ApplyThemeToInstantiatedGameMode(GameObject go, Color themeColor)
        {
            if (go == null) return;

            // 1. Color all Outline components inside the instantiated game mode
            var outlines = go.GetComponentsInChildren<UnityEngine.UI.Outline>(true);
            foreach (var outline in outlines)
            {
                if (outline != null)
                {
                    outline.effectColor = themeColor;
                }
            }

            // 2. Color any Image components named "Outline", "ThemeColor", "Border", or similar inside the prefab
            var images = go.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            foreach (var img in images)
            {
                if (img != null)
                {
                    string nameLower = img.gameObject.name.ToLower();
                    if (nameLower.Contains("outline") || nameLower.Contains("themecolor") || nameLower.Contains("border"))
                    {
                        img.color = themeColor;
                    }
                }
            }
        }

        private void StartActiveGameMode(GameType type)
        {
            if (_activeGameModeInstance != null)
            {
                _activeGameModeInstance.SetActive(true);
            }

            UpdateNumberSoundButton(type);
        }

        /// <summary>
        /// Shows/hides the scene-level Sound button and pushes the page's explicit sound value.
        /// The Tracing game keeps its original behaviour: the button is always shown and auto-detects
        /// the traced letter/number. Other game types show it only when the page opts in, and play the
        /// value authored in the Level Creator.
        /// </summary>
        private void UpdateNumberSoundButton(GameType type)
        {
            if (numberSoundButton == null) return;

            PageData page = null;
            if (ActiveLevel != null && ActiveLevel.pages != null &&
                _currentPageIndex >= 0 && _currentPageIndex < ActiveLevel.pages.Count)
            {
                page = ActiveLevel.pages[_currentPageIndex];
            }

            bool isTracing = (type == GameType.Tracing);
            bool pageWantsSound = (page != null && page.showSoundButton);

            bool shouldShow = isTracing || pageWantsSound;
            numberSoundButton.SetActive(shouldShow);

            if (!shouldShow) return;

            // Tracing leaves the value empty so NumberSoundButton keeps auto-detecting.
            var soundBtn = numberSoundButton.GetComponent<NumberSoundButton>();
            if (soundBtn != null)
            {
                string value = (!isTracing && page != null) ? page.soundButtonValue : "";
                soundBtn.SetOverrideValue(value);
            }
        }

        private GameObject GetGameObjectForType(GameType type, PageData page = null)
        {
            if (page != null && page.customGamePrefab != null)
            {
                return page.customGamePrefab;
            }

            bool portrait = OrientationManager.IsPortrait;
            switch (type)
            {
                case GameType.Counting:   return portrait ? countingPortraitGo   : countingLandscapeGo;
                case GameType.Addition:   return portrait ? additionPortraitGo   : additionLandscapeGo;
                case GameType.Comparison: return portrait ? comparisonPortraitGo : comparisonLandscapeGo;
                case GameType.Matching:   return portrait ? matchingPortraitGo   : matchingLandscapeGo;
                case GameType.Recall:     return portrait ? recallPortraitGo     : recallLandscapeGo;
                case GameType.Tracing:    return portrait ? tracingPortraitGo    : tracingLandscapeGo;
                case GameType.HowMany:    return portrait ? howManyPortraitGo    : (howManyLandscapeGo != null ? howManyLandscapeGo : howManyPortraitGo);
                case GameType.Sequence:   return portrait ? sequencePortraitGo   : (sequenceLandscapeGo != null ? sequenceLandscapeGo : sequencePortraitGo);
                case GameType.Crossword:  return portrait ? crosswordPortraitGo  : (crosswordLandscapeGo != null ? crosswordLandscapeGo : crosswordPortraitGo);
                case GameType.Spelling:   return portrait ? spellingPortraitGo   : (spellingLandscapeGo != null ? spellingLandscapeGo : spellingPortraitGo);
                case GameType.Map:        return page != null ? page.customGamePrefab : null;
                default:                  return page != null ? page.customGamePrefab : null;
            }
        }

        private void ConfigureAndSetupGameMode(PageData page)
        {
            DeactivateAllGameModes();

            GameObject prefab = GetGameObjectForType(page.gameType, page);
            if (prefab != null)
            {
                Transform parentTransform = prefab.transform.parent;
                if (parentTransform == null && countingPortraitGo != null)
                {
                    parentTransform = countingPortraitGo.transform.parent;
                }
                if (parentTransform == null) parentTransform = transform;

                _activeGameModeInstance = Instantiate(prefab, parentTransform);
                _activeGameModeInstance.name = prefab.name; // Keep name matching

                RectTransform rt = _activeGameModeInstance.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition = Vector2.zero;
                    rt.localScale = Vector3.one;
                }

                _activeGameModeInstance.SetActive(false); // Keep inactive until StartActiveGameMode is called

                // Dynamically apply visual themes to the newly instantiated prefab
                ApplyThemeToInstantiatedGameMode(_activeGameModeInstance, GetActiveThemeColor());
            }

            if (page.gameType == GameType.Map || (page.customGamePrefab != null && page.customGamePrefab == prefab))
            {
                Button nextBtn = FindNextButtonInCustomPrefab(_activeGameModeInstance);
                SetupNextButton(nextBtn);
            }

            switch (page.gameType)
            {
                case GameType.Counting:
                    var counting = _activeGameModeInstance?.GetComponent<CountingGameManager>();
                    if (counting != null)
                    {
                        bool isPremadeCounting = (ActiveLevel != null && ActiveLevel.isPremadeLevel && !page.overrideLevelPremade);
                        counting.Configure(page.countingSlotCount, page.countingMinCount, page.countingMaxCount, page.countingDiceMode, page.countingFingerMode, page.countingActiveThemeName, isPremadeCounting ? page.countingPremadeSlotPrefab : null, isPremadeCounting ? page.countingPremadeSlotData : null);
                        SetupNextButton(counting.NextButton);
                    }
                    break;

                case GameType.Addition:
                    var addition = _activeGameModeInstance?.GetComponent<AdditionGameManager>();
                    if (addition != null)
                    {
                        addition.Configure(page.additionSlotCount, page.additionMinPerGrid, page.additionMaxPerGrid, page.additionDiceMode, page.additionFingerMode, page.additionCountAddMode, page.additionNumbersOnlyMode, page.additionMinOperandCount, page.additionMaxOperandCount, page.additionMinNumberValue, page.additionMaxNumberValue, page.additionActiveThemeName, page.additionOperation, page.additionMinusCountMode);
                        SetupNextButton(addition.NextButton);
                    }
                    break;

                case GameType.Comparison:
                    var comparison = _activeGameModeInstance?.GetComponent<ComparisonGameManager>();
                    if (comparison != null)
                    {
                        comparison.Configure(page.comparisonSlotCount, page.comparisonMinVal, page.comparisonMaxVal, page.comparisonMixAdditionEquations, page.comparisonNumbersOnlyMode, page.comparisonActiveThemeName);
                        SetupNextButton(comparison.NextButton);
                    }
                    break;

                case GameType.Matching:
                    var matching = _activeGameModeInstance?.GetComponent<MatchGameManager>();
                    if (matching != null)
                    {
                        matching.Configure(page.matchingLeftVariant, page.matchingRightVariant, page.matchingSlotCount, page.matchingMinVal, page.matchingMaxVal, page.matchingShuffleLeftColumn, page.matchingObjectSlotPrefab);
                        SetupNextButton(matching.NextButton);
                    }
                    break;

                case GameType.Recall:
                    var recall = _activeGameModeInstance?.GetComponent<NumberRecallGameManager>();
                    if (recall != null)
                    {
                        bool isPremadeRecall = (ActiveLevel != null && ActiveLevel.isPremadeLevel && !page.overrideLevelPremade);
                        recall.Configure(page.recallSlotCount, page.recallMinSequenceLength, page.recallMaxSequenceLength, page.recallMinStartValue, page.recallMaxStartValue, page.recallStep, page.recallCountBackwards, page.recallMinConsecutiveRevealed, page.recallMaxConsecutiveRevealed, page.recallMinConsecutiveHidden, page.recallMaxConsecutiveHidden, page.recallIsLearningMode, page.recallIsSequenceFillMode, isPremadeRecall ? page.recallPremadeSlotPrefab : null, isPremadeRecall ? page.recallPremadeSlotData : null, page.recallColorizeTextInsteadOfBox, page.recallScaleDownCardOnDrag);
                        SetupNextButton(recall.NextButton);
                    }
                    break;

                case GameType.Tracing:
                    var tracing = _activeGameModeInstance?.GetComponent<TracingModeManager>();
                    if (tracing != null)
                    {
                        tracing.Configure(page.tracingSpellModeActive, page.tracingValuesToTrace, page.tracingCustomSpawnCount, page.tracingIsLearningMode);
                        SetupNextButton(tracing.ContinueButton);
                    }
                    // Set answer grid visibility based on spell mode
                    float alphaVal = page.tracingSpellModeActive ? 1f : 0f;
                    SetAnswerGridOpacity(tracing?.AnswerGrid, alphaVal);
                    break;

                case GameType.HowMany:
                    var howMany = _activeGameModeInstance?.GetComponent<HowManyGameManager>();
                    if (howMany != null)
                    {
                        howMany.Configure(page.howManySlotCount, page.howManyMinCount, page.howManyMaxCount, page.howManyDistractorCount, page.howManyActiveThemeName);
                        SetupNextButton(howMany.NextButton);
                    }
                    break;

                case GameType.Sequence:
                    var sequence = _activeGameModeInstance?.GetComponent<SequenceGameManager>();
                    if (sequence != null)
                    {
                        sequence.Configure(page.sequenceSlotCount, page.sequenceColorCount, page.sequenceNumberMode, page.sequenceMinStart, page.sequenceMaxStart, page.sequenceMinStep, page.sequenceMaxStep, page.sequenceAllowBackwards, page.sequenceNumberRepeatMode);
                        SetupNextButton(sequence.NextButton);
                    }
                    break;

                case GameType.Crossword:
                    var crossword = _activeGameModeInstance?.GetComponent<CrosswordGameManager>();
                    if (crossword != null)
                    {
                        crossword.Configure(page.crosswordWords, page.crosswordGridRows, page.crosswordGridColumns, page.crosswordAllowDiagonals, page.crosswordAllowBackwards);
                        SetupNextButton(crossword.NextButton);
                    }
                    break;

                case GameType.Spelling:
                    var spelling = _activeGameModeInstance?.GetComponent<SpellingGameManager>();
                    if (spelling != null)
                    {
                        spelling.Configure(page.spellingMinNumber, page.spellingMaxNumber, page.spellingQuestionCount, page.spellingCustomNumbers, page.spellingHintMode);
                        SetupNextButton(spelling.NextButton);
                    }
                    break;

                case GameType.Map:
                    // Custom Map Game prefab instantiated directly into scene
                    if (_activeGameModeInstance != null)
                    {
                        var mapRecallManager = _activeGameModeInstance.GetComponentInChildren<NumberRecallGameManager>(true);
                        if (mapRecallManager != null)
                        {
                            mapRecallManager.ColorizeTextInsteadOfBox = page.recallColorizeTextInsteadOfBox;
                            mapRecallManager.ScaleDownCardOnDrag = page.recallScaleDownCardOnDrag;
                        }

                        var mapPremadeSlots = _activeGameModeInstance.GetComponentsInChildren<KidGame.Mechanics.NumberRecall.PremadeRecallSlot>(true);
                        foreach (var pSlot in mapPremadeSlots)
                        {
                            if (pSlot != null)
                            {
                                pSlot.colorizeTextInsteadOfBox = page.recallColorizeTextInsteadOfBox;
                            }
                        }

                        var mapRecallSlots = _activeGameModeInstance.GetComponentsInChildren<KidGame.Mechanics.NumberRecall.RecallAnswerSlot>(true);
                        foreach (var rSlot in mapRecallSlots)
                        {
                            if (rSlot != null)
                            {
                                rSlot.ColorizeTextInsteadOfBox = page.recallColorizeTextInsteadOfBox;
                            }
                        }

                        if (page.recallScaleDownCardOnDrag)
                        {
                            var mapCards = _activeGameModeInstance.GetComponentsInChildren<KidGame.Mechanics.Counting.AnswerCard>(true);
                            foreach (var card in mapCards)
                            {
                                if (card != null)
                                {
                                    card.DragScaleMultiplier = 0.5f;
                                }
                            }
                        }
                    }
                    break;
            }

            // Dynamically sync total required correct answers if instantiated prefab contains a PremadeRecallSlot
            if (_activeGameModeInstance != null)
            {
                var premadeSlot = _activeGameModeInstance.GetComponentInChildren<KidGame.Mechanics.NumberRecall.PremadeRecallSlot>(true);
                if (premadeSlot != null && premadeSlot.TotalAnswerBoxesCount > 0)
                {
                    _totalCorrectRequired = premadeSlot.TotalAnswerBoxesCount;
                }
            }
        }

        private void SetupNextButton(Button btn)
        {
            Color themeColor = GetActiveThemeColor();

            _activeNextButton = btn;

            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(OnNextClicked);
                StyleNextButton(btn, themeColor);
                btn.interactable = true;
            }
        }

        private void StyleNextButton(Button btn, Color themeColor)
        {
            if (btn == null) return;

            // If the button has an Image, tint it with the theme color
            if (btn.image != null)
            {
                btn.image.color = themeColor;
            }

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.8f); // Increased opacity (80%) so uninteractable buttons aren't transparent
            btn.colors = colors;
        }

        public void RegisterCorrectAnswer()
        {
            _correctAchievedCount++;
            _consecutiveRightAnswers++;
            _lastGameplayActivityTime = Time.time;
            _hasPlayedGameplayInactivity = false;
            if (mascotAnimator != null)
            {
                mascotAnimator.SetTrigger("isIdle");
                var sr = mascotAnimator.GetComponent<SpriteRenderer>();
                if (sr != null) sr.flipX = true;
            }
        }

        public void RegisterMistake()
        {
            _totalMistakes++;
            _consecutiveRightAnswers = 0;
            _lastGameplayActivityTime = Time.time;
            _hasPlayedGameplayInactivity = false;

            // Trigger device vibration nudge on wrong drop or wrong match
            KidGame.Audio.AudioManager.Instance?.Vibrate();

            if (mascotAnimator != null)
            {
                var sr = mascotAnimator.GetComponent<SpriteRenderer>();
                if (sr != null) sr.flipX = true;
            }
            TriggerMascotWrong();
        }

        private void TriggerMascotWrong()
        {
            if (mascotAnimator != null)
            {
                mascotAnimator.SetTrigger("isNoIdea");
            }
        }

        private static readonly Dictionary<GameType, string[]> WarningSentencesByGame = new Dictionary<GameType, string[]>
        {
            {
                GameType.Tracing, new string[]
                {
                    "We still have something to trace, {playername}!",
                    "Almost there, {playername}! Keep tracing the number!",
                    "Don't stop now, {playername}! Trace to the end!",
                    "Let me see you finish writing this, {playername}!",
                    "Hold on, {playername}! We need to trace this one first!",
                    "You're doing great, {playername}! Complete the tracing!",
                    "Tracing time isn't done yet, {playername}!",
                    "Give it a try, {playername}! Trace all the paths!",
                    "One stroke at a time, {playername}! Finish tracing first!",
                    "Wait, {playername}! Let's finish tracing the number!"
                }
            },
            {
                GameType.Counting, new string[]
                {
                    "Let me see you count all of them, {playername}!",
                    "Wait, {playername}! How many items do you see here?",
                    "Hold on, {playername}! We still need to count these!",
                    "Count them up first, {playername}!",
                    "You can do it, {playername}! Finish counting!",
                    "Let's count together, {playername}! Complete this one first!",
                    "Don't forget to count them all, {playername}!",
                    "Almost counted, {playername}! Pick the right number!",
                    "Wait, {playername}! Put the numbers in the right spot!",
                    "Count carefully, {playername}! You've got this!",
                    "Count them up, {playername}! Which number is it?"
                }
            },
            {
                GameType.HowMany, new string[]
                {
                    "Count each picture in the box, {playername}!",
                    "Wait, {playername}! How many of each item do you see?",
                    "Let's count them all and drop the numbers, {playername}!"
                }
            },
            {
                GameType.Sequence, new string[]
                {
                    "Look at the color pattern, {playername}! Finish each row!",
                    "Wait, {playername}! Which color comes next in the pattern?",
                    "Complete every pattern row before moving on, {playername}!"
                }
            },
            {
                GameType.Crossword, new string[]
                {
                    "Find all the hidden words in the grid, {playername}!",
                    "Wait, {playername}! There are still words left to find!",
                    "Drag across the letters to highlight every word, {playername}!"
                }
            },
            {
                GameType.Spelling, new string[]
                {
                    "Spell out the number using the keyboard, {playername}!",
                    "Wait, {playername}! Finish spelling the number first!",
                    "Tap the letters to spell the number before moving on, {playername}!"
                }
            },
            {
                GameType.Addition, new string[]
                {
                    "Let's solve this math problem first, {playername}!",
                    "Wait, {playername}! What does this add up to?",
                    "Hold on, {playername}! Finish the addition first!",
                    "Add the numbers together, {playername}!",
                    "You're a math genius, {playername}! Solve this one first!",
                    "Let me see you add them, {playername}!",
                    "Almost solved, {playername}! Find the sum!",
                    "Wait, {playername}! Complete the math equation!",
                    "Keep going, {playername}! What is the total?",
                    "Don't give up, {playername}! Add them up!",
                    "Work your math magic, {playername}! Solve it first!"
                }
            },
            {
                GameType.Comparison, new string[]
                {
                    "Which one is bigger, {playername}? Let me see!",
                    "Wait, {playername}! Drag the right sign to compare!",
                    "Hold on, {playername}! Is it greater or less?",
                    "Let me see which side has more, {playername}!",
                    "Compare them first, {playername}!",
                    "Which side is greater, {playername}? Pick the sign!",
                    "Wait, {playername}! Are they equal or different?",
                    "Look closely, {playername}! Finish comparing first!",
                    "You can do it, {playername}! Place the comparison sign!",
                    "Let me see you compare these two, {playername}!",
                    "Which group is larger, {playername}?"
                }
            },
            {
                GameType.Matching, new string[]
                {
                    "Match all the cards first, {playername}!",
                    "Wait, {playername}! Find the matching pairs!",
                    "Hold on, {playername}! There are still cards to match!",
                    "Where does this match go, {playername}?",
                    "Let me see you match them all, {playername}!",
                    "Almost matched, {playername}! Keep pairing!",
                    "Don't leave any cards behind, {playername}!",
                    "Match the numbers and pictures, {playername}!",
                    "You're great at memory games, {playername}! Finish matching!",
                    "Wait, {playername}! Match the items first!",
                    "Find the twin cards, {playername}!"
                }
            },
            {
                GameType.Recall, new string[]
                {
                    "Remember the order of the numbers, {playername}!",
                    "Wait, {playername}! Put the numbers back in order!",
                    "Hold on, {playername}! Complete the memory challenge first!",
                    "Which number came first, {playername}?",
                    "Use your magic memory, {playername}!",
                    "Recall all the numbers, {playername}!",
                    "Almost remembered, {playername}! Place the cards!",
                    "Wait, {playername}! Put them in the right sequence!",
                    "You have a great memory, {playername}! Finish this one!",
                    "Look carefully and recall, {playername}!",
                    "Where did that number go, {playername}?"
                }
            },
            {
                GameType.Map, new string[]
                {
                    "Follow the map path to the end, {playername}!",
                    "Wait, {playername}! Finish the map task first!",
                    "Hold on, {playername}! Keep moving along the map!",
                    "You're on the map, {playername}! Complete this step first!"
                }
            }
        };

        private string GetRandomWarningSentence(GameType gameType)
        {
            if (WarningSentencesByGame.TryGetValue(gameType, out string[] sentences) && sentences.Length > 0)
            {
                int idx = UnityEngine.Random.Range(0, sentences.Length);
                return sentences[idx];
            }
            return "Wait {playername}, let's complete this task first!";
        }

        private string GetScrollWarningSentence(GameType gameType)
        {
            switch (gameType)
            {
                case GameType.Counting:
                    return "Scroll up {playername}! There are more objects below waiting for you to count!";
                case GameType.HowMany:
                    return "Scroll up {playername}! There are more items below waiting for you to count!";
                case GameType.Sequence:
                    return "Scroll up {playername}! There are more patterns below to complete!";
                case GameType.Crossword:
                    return "Scroll up {playername}! There are more words in the list!";
                case GameType.Addition:
                    return "Scroll up {playername}! You have more addition problems below to solve!";
                case GameType.Comparison:
                    return "Scroll up {playername}! Check below for more numbers to compare!";
                case GameType.Matching:
                    return "Scroll up {playername}! There are more matching pairs below to connect!";
                case GameType.Recall:
                    return "Scroll up {playername}! Look below for the rest of the numbers!";
                default:
                    return "Scroll up {playername}! There are more tasks below for you to complete!";
            }
        }

        private bool HasUnscrolledIncompleteTasks(GameType gameType)
        {
            // Tracing game does not use scroll warning dialogue
            if (gameType == GameType.Tracing) return false;

            // Resolve the ScrollRect that actually holds the gameplay tasks. FindFirstObjectByType can
            // return the answer grid (horizontal) or a premade level's inner ScrollRect, whose
            // verticalNormalizedPosition is meaningless and would report a false "scroll up" warning.
            ScrollRect scrollRect = ResolveTaskScrollRect(gameType);
            if (scrollRect == null || scrollRect.content == null) return false;

            // Only a vertical list can hide tasks below the fold.
            if (!scrollRect.vertical) return false;

            RectTransform viewport = scrollRect.viewport != null ? scrollRect.viewport : (scrollRect.transform as RectTransform);
            if (viewport == null) return false;

            bool canScrollVertically = scrollRect.content.rect.height > (viewport.rect.height + 30f);
            if (!canScrollVertically) return false;

            // Return true if vertical position is still near top (> 0.15f) leaving lower tasks hidden below
            return scrollRect.verticalNormalizedPosition > 0.15f;
        }

        /// <summary>
        /// Finds the vertical ScrollRect that owns the current game mode's task/slot content.
        /// Falls back to the first vertical ScrollRect when the game object cannot be resolved.
        /// </summary>
        private ScrollRect ResolveTaskScrollRect(GameType gameType)
        {
            if (_activeGameModeInstance != null)
            {
                CountingGameManager counting = _activeGameModeInstance.GetComponent<CountingGameManager>();
                if (counting != null)
                {
                    var sr = counting.SlotsScrollRect;
                    if (sr != null) return sr;
                }
            }

            // Generic fallback: prefer the first vertical ScrollRect in the scene.
#if UNITY_2023_1_OR_NEWER
            var all = FindObjectsByType<ScrollRect>(FindObjectsSortMode.None);
#else
            var all = FindObjectsOfType<ScrollRect>();
#endif
            foreach (var candidate in all)
            {
                if (candidate != null && candidate.vertical) return candidate;
            }
            return null;
        }

        private void OnNextClicked()
        {
            if (_isTransitioningPage || ActiveLevel == null || _currentPageIndex >= ActiveLevel.pages.Count) return;

            // If completion dialogue is already active, make Next button act as skip/dismiss
            if (_isCompletionDialogueActive)
            {
                OnDialogueCloseButtonClicked();
                return;
            }

            // Check if the current round's task is completed
            if (!allowSkipIncompletePages && !IsCurrentRoundCompleted())
            {
                TriggerMascotWrong();

                // Show the dialogue panel with a dynamic warning message for this game type
                if (dialoguePanel != null && dialogueText != null)
                {
                    PageData page = ActiveLevel.pages[_currentPageIndex];
                    string warningText = HasUnscrolledIncompleteTasks(page.gameType)
                        ? GetScrollWarningSentence(page.gameType)
                        : GetRandomWarningSentence(page.gameType);

                    List<DialogueLine> warningLine = new List<DialogueLine> {
                        new DialogueLine { text = warningText, mascotAnimationTrigger = "IsNoIdea" }
                    };
                    StartDialogueSequence(warningLine, null);
                }
                return;
            }

            // Fallback: if completed but completion dialogue hasn't triggered yet
            if (!_hasTriggeredCompletionDialogueForCurrentPage)
            {
                PageData page = ActiveLevel.pages[_currentPageIndex];
                _hasTriggeredCompletionDialogueForCurrentPage = true;
                _isCompletionDialogueActive = true;
                if (page.completionDialogueLines != null && page.completionDialogueLines.Count > 0)
                {
                    StartDialogueSequence(page.completionDialogueLines, () => {
                        ProceedAfterPageCompletion();
                    });
                }
                else
                {
                    StartCoroutine(DelayedProceedAfterPageCompletion(0.5f));
                }
            }
        }

        private void ProceedAfterPageCompletion()
        {
            if (_isTransitioningPage) return;
            _isTransitioningPage = true;

            _isCompletionDialogueActive = false;

            if (dialogueMascotAnimator != null)
            {
                dialogueMascotAnimator.SetTrigger("isIdle");
            }
            if (dialogueMascotSpriteRenderer != null)
            {
                dialogueMascotSpriteRenderer.flipX = false;
            }

            if (ActiveLevel != null && _currentPageIndex < ActiveLevel.pages.Count - 1)
            {
                LoadPage(_currentPageIndex + 1);
            }
            else
            {
                CompleteLevel();
            }
        }

        private IEnumerator DelayedProceedAfterPageCompletion(float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            // Wait for any playing number or letter voice to finish before proceeding
            if (KidGame.Audio.AudioManager.Instance != null)
            {
                while (KidGame.Audio.AudioManager.Instance.IsVoicePlaying)
                {
                    yield return null;
                }
                yield return new WaitForSeconds(0.3f);
            }

            ProceedAfterPageCompletion();
        }

        private void SetupLevelTimer()
        {
            if (timerRoot == null)
            {
                GameObject found = GameObject.Find("Pause Header/Panel/Timer");
                if (found != null) timerRoot = found;
            }

            if (timerText == null && timerRoot != null)
            {
                timerText = timerRoot.GetComponentInChildren<TMP_Text>(true);
            }

            bool useTimer = (ActiveLevel != null && ActiveLevel.enableTimer && ActiveLevel.timerDurationSeconds > 0f);
            _timerActive = useTimer;
            _remainingSeconds = useTimer ? ActiveLevel.timerDurationSeconds : 0f;
            _lastDisplayedWholeSecond = -1;

            if (timerRoot != null)
            {
                timerRoot.SetActive(useTimer);
            }

            if (useTimer)
            {
                UpdateTimerDisplay();
            }
        }

        private void UpdateTimerDisplay()
        {
            int wholeSeconds = Mathf.CeilToInt(Mathf.Max(0f, _remainingSeconds));
            if (wholeSeconds == _lastDisplayedWholeSecond) return;
            _lastDisplayedWholeSecond = wholeSeconds;

            if (timerText != null)
            {
                int mins = wholeSeconds / 60;
                int secs = wholeSeconds % 60;
                timerText.text = $"{mins:00}:{secs:00}";
            }
        }

        private void CompleteLevel(bool timedOut = false)
        {
            if (_isLevelCompleted) return;
            _isLevelCompleted = true;
            _timerActive = false;

            DeactivateAllGameModes();

            // Calculate final performance percentage
            // Tracing levels without spelling have totalCorrectRequired = 0, so they get 3 stars (100%) by default.
            float percent = 100f;
            if (_totalCorrectRequired > 0)
            {
                if (timedOut)
                {
                    int achieved = Mathf.Clamp(_correctAchievedCount, 0, _totalCorrectRequired);
                    percent = ((float)achieved / (_totalCorrectRequired + _totalMistakes)) * 100f;
                }
                else
                {
                    percent = ((float)_totalCorrectRequired / (_totalCorrectRequired + _totalMistakes)) * 100f;
                }
            }

            int starsEarned;
            if (timedOut && _totalCorrectRequired > 0 && _correctAchievedCount <= 0)
            {
                starsEarned = 0;
            }
            else if (percent >= 70f)
            {
                starsEarned = 3;
            }
            else if (percent >= 45f)
            {
                starsEarned = 2;
            }
            else
            {
                starsEarned = 1;
            }

            Debug.Log($"[GameFlowManager] Level Completed{(timedOut ? " (Time Up)" : "")}! Achieved: {_correctAchievedCount}/{_totalCorrectRequired}, Score: {percent:F1}%, Mistakes: {_totalMistakes}, Stars: {starsEarned}");

            // Trigger winner victory animation on level complete
            if (mascotAnimator != null && !string.IsNullOrEmpty(mascotVictoryTrigger))
            {
                mascotAnimator.SetTrigger(mascotVictoryTrigger);
            }

            // Save performance to PlayerPrefs (scoped by target age group)
            if (ActiveLevel != null)
            {
                string starsKey = AgeGroupUtility.GetStarsKey(ActiveLevel.targetAgeGroup, ActiveLevel.levelNumber);
                int currentHighStars = PlayerPrefs.GetInt(starsKey, 0);
                if (starsEarned > currentHighStars)
                {
                    PlayerPrefs.SetInt(starsKey, starsEarned);

                    // The profile screen caches its star total; this is the only place stars are
                    // written, so invalidate here to keep the displayed count current.
                    ProfileMenuController.InvalidateStarCache();
                }

                // Unlock the next level in standard sequential order within this age group
                if (!timedOut || starsEarned >= 1)
                {
                    int nextLevelNumber = ActiveLevel.levelNumber + 1;
                    string nextUnlockedKey = AgeGroupUtility.GetUnlockedKey(ActiveLevel.targetAgeGroup, nextLevelNumber);
                    PlayerPrefs.SetInt(nextUnlockedKey, 1);
                }
                PlayerPrefs.Save();
            }

            // Play animated end panel sequence
            if (gameEndPanel != null)
            {
                gameEndPanel.SetActive(true);
                StartCoroutine(PlayEndPanelSequence(starsEarned));
            }
        }

        private IEnumerator PlayEndPanelSequence(int starsEarned)
        {
            // ── Step 0: Lock screen orientation strictly to Portrait mode for End Panel ─
            OrientationManager.LockToPortrait();

            // Wait for any playing voice to finish so it isn't interrupted by PauseAllSounds and victory fanfare
            if (KidGame.Audio.AudioManager.Instance != null)
            {
                while (KidGame.Audio.AudioManager.Instance.IsVoicePlaying)
                {
                    yield return null;
                }

                KidGame.Audio.AudioManager.Instance.PauseAllSounds();
                KidGame.Audio.AudioManager.Instance.PlayVictorySfx(starsEarned);
                KidGame.Audio.AudioManager.Instance.Vibrate();
            }

            // ── Prep: hide all elements before animating ──────────────────────────────
            if (endPanelBackground != null) endPanelBackground.localScale = Vector3.zero;
            if (lessonCompleteText != null) lessonCompleteText.transform.localScale = Vector3.zero;

            // Store sphere's home position, then push it 300px below so it can slide up
            Vector2 sphereHomePos = Vector2.zero;
            if (endSphere != null)
            {
                sphereHomePos = endSphere.anchoredPosition;
                endSphere.anchoredPosition = new Vector2(sphereHomePos.x, sphereHomePos.y - 300f);
            }

            if (greatJobText != null)
            {
                greatJobText.text = GetEndPraiseText(starsEarned);
                greatJobText.transform.localScale = Vector3.zero;
            }

            if (endStars != null)
            {
                foreach (var star in endStars)
                {
                    if (star != null)
                    {
                        if (inactiveStarSprite != null) star.sprite = inactiveStarSprite;
                        else star.color = inactiveStarColor;
                        star.transform.localScale = Vector3.zero;
                    }
                }
            }

            if (endMascotObject != null) endMascotObject.SetActive(false);
            if (endMascotVfxObject != null) endMascotVfxObject.SetActive(false);
            if (endConfettiAnimator != null) endConfettiAnimator.gameObject.SetActive(false);
            if (endTipsText != null) endTipsText.text = "";
            if (endNoNextLevelPanel != null) endNoNextLevelPanel.SetActive(false);
            if (endHomeButton != null) endHomeButton.transform.localScale = Vector3.zero;
            if (endNextButton != null) endNextButton.transform.localScale = Vector3.zero;

            yield return null; // let layout settle

            // ── Step 1: Background pops in ────────────────────────────────────────────
            if (endPanelBackground != null)
                endPanelBackground.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
            yield return new WaitForSeconds(0.25f);

            // ── Step 2: "LESSON COMPLETE!" pops in ────────────────────────────────────
            if (lessonCompleteText != null)
                lessonCompleteText.transform.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack);
            yield return new WaitForSeconds(0.3f);

            // ── Step 3: Sphere slides up to its home position ─────────────────────────
            if (endSphere != null)
                endSphere.DOAnchorPosY(sphereHomePos.y, 0.5f).SetEase(Ease.OutCubic);
            yield return new WaitForSeconds(0.35f);

            // ── Step 4: Mascot isWinner trigger + VFX + Praise text pop in ──────────
            if (endMascotObject != null)
            {
                endMascotObject.SetActive(true);
            }
            if (!disableMascotAnimations && endMascotAnimator != null)
            {
                endMascotAnimator.SetTrigger("isWinner");
            }
            if (endMascotVfxObject != null)
            {
                endMascotVfxObject.SetActive(true);
                var psList = endMascotVfxObject.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var ps in psList)
                {
                    ps.Play();
                }
            }
            if (greatJobText != null)
                greatJobText.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
            yield return new WaitForSeconds(0.5f);

            // ── Step 5: Stars animate in one by one with deliberate pacing ─────────────
            float scaleUpTime = starScaleDuration * 0.6f;
            float scaleDownTime = starScaleDuration * 0.4f;

            for (int i = 0; i < endStars.Length; i++)
            {
                if (endStars[i] == null) continue;

                Image starImg = endStars[i]; // local capture to avoid closure bug
                bool isEarned = (i < starsEarned);

                if (isEarned)
                {
                    // Swap to active/earned star sprite
                    if (activeStarSprite != null)
                    {
                        starImg.sprite = activeStarSprite;
                        starImg.color = Color.white;
                    }
                    else
                    {
                        starImg.color = activeStarColor;
                    }

                    // Play star SFX & vibration for each earned star
                    if (KidGame.Audio.AudioManager.Instance != null)
                    {
                        KidGame.Audio.AudioManager.Instance.PlayStarEarnedSfx();
                        KidGame.Audio.AudioManager.Instance.Vibrate();
                    }

                    // Smash-in: scale punch from 0→1.35→1.0
                    starImg.transform.localScale = Vector3.zero;
                    starImg.transform.DOScale(1.35f, scaleUpTime).SetEase(Ease.OutCubic)
                        .OnComplete(() => starImg.transform.DOScale(1f, scaleDownTime).SetEase(Ease.OutBack));

                    // If player earned 3 stars, pop confetti & play Kid Yay + Confetti SFX EXACTLY at the 3rd star (i == 2)
                    if (starsEarned == 3 && i == 2)
                    {
                        if (endConfettiAnimator != null)
                        {
                            endConfettiAnimator.gameObject.SetActive(true);
                            var cg = endConfettiAnimator.GetComponent<CanvasGroup>();
                            if (cg == null) cg = endConfettiAnimator.gameObject.AddComponent<CanvasGroup>();
                            cg.blocksRaycasts = false;
                            cg.interactable = false;
                        }

                        if (KidGame.Audio.AudioManager.Instance != null)
                        {
                            KidGame.Audio.AudioManager.Instance.PlayConfettiPopSfx();
                            KidGame.Audio.AudioManager.Instance.PlayKidYaySfx();
                        }
                    }

                    yield return new WaitForSeconds(starAnimationInterval);
                }
                else
                {
                    // Unearned: quietly fade in at unearned sprite or dim white
                    if (inactiveStarSprite != null)
                    {
                        starImg.sprite = inactiveStarSprite;
                        starImg.color = Color.white;
                    }
                    else
                    {
                        starImg.color = inactiveStarColor;
                    }
                    starImg.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack);
                    yield return new WaitForSeconds(starAnimationInterval * 0.6f);
                }
            }
            yield return new WaitForSeconds(0.3f);

            // ── Step 7: Tip text fast typewriter ──────────────────────────────────────
            if (endTipsText != null && ActiveLevel != null)
            {
                string playerName = PlayerPrefs.GetString("SingleWordName", "Kid");
                string tipText = ActiveLevel.levelEndTip
                    .Replace("{PLAYERNAME}", playerName)
                    .Replace("{playername}", playerName);
                yield return StartCoroutine(TypewriteEndTip(endTipsText, tipText, 0.02f));
            }
            yield return new WaitForSeconds(0.2f);

            // ── Step 8: Home & Next buttons pop in together ───────────────────────────
            // Tint Next button with next level's theme color
            LevelData nextLevel = GetNextLevel();
            if (endNextButtonBg != null && nextLevel != null)
            {
                Color nextColor = nextLevel.levelThemeColor;
                if (themeDatabase != null && !string.IsNullOrEmpty(nextLevel.themePresetName))
                {
                    var preset = themeDatabase.GetPreset(nextLevel.themePresetName);
                    if (preset != null) nextColor = preset.themeColor;
                }
                nextColor.a = 1f;
                endNextButtonBg.color = nextColor;
            }

            if (endHomeButton != null)
            {
                endHomeButton.onClick.RemoveAllListeners();
                endHomeButton.onClick.AddListener(OnEndHomeClicked);
                endHomeButton.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
            }
            if (endNextButton != null)
            {
                endNextButton.onClick.RemoveAllListeners();
                endNextButton.onClick.AddListener(OnEndNextClicked);
                endNextButton.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack).SetDelay(0.05f);
            }
        }

        private IEnumerator TypewriteEndTip(TMP_Text textComponent, string text, float charDelay)
        {
            textComponent.text = "";
            for (int i = 0; i <= text.Length; i++)
            {
                textComponent.text = text.Substring(0, i);
                yield return new WaitForSeconds(charDelay);
            }
        }

        private static readonly string[] ThreeStarPraiseTexts =
        {
            "Superb!",
            "Fantastic!",
            "Brilliant!",
            "Outstanding!",
            "Perfect!",
            "Amazing!",
            "Spectacular!"
        };

        private static readonly string[] TwoStarPraiseTexts =
        {
            "Great Job!",
            "That's Cool!",
            "Well Done!",
            "Awesome!",
            "Nice Work!",
            "Way to Go!"
        };

        private static readonly string[] OneStarPraiseTexts =
        {
            "Nicely Done!",
            "Good Effort!",
            "Keep Going!",
            "Almost There!",
            "Good Try!",
            "Keep It Up!"
        };

        private string GetEndPraiseText(int starsEarned)
        {
            string[] pool;
            if (starsEarned >= 3)
            {
                pool = ThreeStarPraiseTexts;
            }
            else if (starsEarned == 2)
            {
                pool = TwoStarPraiseTexts;
            }
            else
            {
                pool = OneStarPraiseTexts;
            }

            return pool[Random.Range(0, pool.Length)];
        }

        private LevelDatabase GetDatabaseForAgeGroup(AgeGroup ageGroup)
        {
            LevelDatabase db = null;
            switch (ageGroup)
            {
                case AgeGroup.Age6To8:
                    db = age6To8Database;
                    break;
                case AgeGroup.Age9To10:
                    db = age9To10Database;
                    break;
                default:
                    db = levelDatabase;
                    break;
            }

            #if UNITY_EDITOR
            if (db == null)
            {
                db = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDatabase>($"Assets/Levels/{ageGroup}/LevelDatabase.asset");
            }
            #endif

            return db != null ? db : levelDatabase;
        }

        private LevelData GetNextLevel()
        {
            if (ActiveLevel == null) return null;
            LevelDatabase db = GetDatabaseForAgeGroup(ActiveLevel.targetAgeGroup);
            if (db == null) return null;

            int nextNumber = ActiveLevel.levelNumber + 1;
            return db.allLevels.Find(l =>
                l != null &&
                l.targetAgeGroup == ActiveLevel.targetAgeGroup &&
                l.levelNumber == nextNumber);
        }

        private void OnEndHomeClicked()
        {
            Debug.Log("[GameFlowManager] Home button clicked on Game End Panel.");
            KidGame.Audio.AudioManager.Instance?.PlayMainMenuBgm();
            if (SceneTransitionManager.Instance != null)
            {
                // "Level" is the Level Select scene
                SceneTransitionManager.Instance.LoadSceneWithTransition("Level");
            }
            else
            {
                Debug.LogError("[GameFlowManager] Cannot load Home scene: SceneTransitionManager.Instance is null!");
            }
        }

        private void OnEndNextClicked()
        {
            Debug.Log("[GameFlowManager] Next button clicked on Game End Panel.");
            LevelData nextLevel = GetNextLevel();
            if (nextLevel == null)
            {
                Debug.Log("[GameFlowManager] Last level completed. Returning to Level Select scene.");
                if (endNoNextLevelPanel != null) endNoNextLevelPanel.SetActive(false);

                KidGame.Audio.AudioManager.Instance?.PlayMainMenuBgm();
                if (SceneTransitionManager.Instance != null)
                {
                    SceneTransitionManager.Instance.LoadSceneWithTransition("Level");
                }
                return;
            }

            // Determine next level's theme color
            Color nextColor = nextLevel.levelThemeColor;
            if (themeDatabase != null && !string.IsNullOrEmpty(nextLevel.themePresetName))
            {
                var preset = themeDatabase.GetPreset(nextLevel.themePresetName);
                if (preset != null) nextColor = preset.themeColor;
            }
            nextColor.a = 1f;

            // Set next level as active and transition with its curtain color
            GameFlowManager.ActiveLevel = nextLevel;

            if (SceneTransitionManager.Instance != null)
            {
                string sceneToLoad = string.IsNullOrEmpty(nextLevel.sceneToLoad) ? "Game" : nextLevel.sceneToLoad;
                SceneTransitionManager.Instance.SetCurtainColor(nextColor);
                SceneTransitionManager.Instance.LoadLevelWithTransition(
                    sceneToLoad,
                    $"LESSON {nextLevel.levelNumber}",
                    nextLevel.levelName,
                    nextLevel.levelSubtitle,
                    nextColor
                );
            }
            else
            {
                Debug.LogError("[GameFlowManager] Cannot transition to next level: SceneTransitionManager.Instance is null!");
            }
        }

        private int GetSpellingLettersCount(PageData page)
        {
            if (page.tracingValuesToTrace.Count == 0) return 0;
            
            // Build the spelled words sequence
            List<string> spellingParts = new List<string>();
            if (page.tracingValuesToTrace != null && page.tracingValuesToTrace.Count > 0)
            {
                for (int i = 0; i < page.tracingCustomSpawnCount; i++)
                {
                    int valIdx = (i < page.tracingValuesToTrace.Count) ? i : 0;
                    string entry = page.tracingValuesToTrace[valIdx].Trim();
                    if (IsNumericExpression(entry))
                    {
                        spellingParts.Add(NumberToWords(int.Parse(entry)).ToUpper());
                    }
                }
            }
            string spellingTarget = string.Join(" ", spellingParts);
            
            int letterCount = 0;
            foreach (char c in spellingTarget)
            {
                if (c != ' ' && c != ',')
                {
                    letterCount++;
                }
            }
            return letterCount;
        }

        private bool IsNumericExpression(string str)
        {
            if (string.IsNullOrWhiteSpace(str)) return false;
            foreach (char c in str)
            {
                if (c != ' ' && c != ',' && (c < '0' || c > '9'))
                    return false;
            }
            return true;
        }

        private string NumberToWords(int number)
        {
            if (number == 0) return "zero";
            if (number < 0) return "minus " + NumberToWords(Mathf.Abs(number));

            string words = "";

            if ((number / 1000000) > 0)
            {
                words += NumberToWords(number / 1000000) + " million ";
                number %= 1000000;
            }

            if ((number / 1000) > 0)
            {
                words += NumberToWords(number / 1000) + " thousand ";
                number %= 1000;
            }

            if ((number / 100) > 0)
            {
                words += NumberToWords(number / 100) + " hundred ";
                number %= 100;
            }

            if (number > 0)
            {
                if (words != "") words += "and ";

                var unitsMap = new[] { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen" };
                var tensMap = new[] { "zero", "ten", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };

                if (number < 20)
                    words += unitsMap[number];
                else
                {
                    words += tensMap[number / 10];
                    if ((number % 10) > 0)
                        words += " " + unitsMap[number % 10];
                }
            }

            return words.Trim();
        }

        private Button FindNextButtonInCustomPrefab(GameObject go)
        {
            if (go == null) return null;

            var components = go.GetComponents<MonoBehaviour>();
            foreach (var comp in components)
            {
                if (comp == null) continue;
                var prop = comp.GetType().GetProperty("NextButton") ?? comp.GetType().GetProperty("ContinueButton");
                if (prop != null && prop.PropertyType == typeof(Button))
                {
                    return (Button)prop.GetValue(comp);
                }
                var field = comp.GetType().GetField("NextButton") ?? comp.GetType().GetField("ContinueButton");
                if (field != null && field.FieldType == typeof(Button))
                {
                    return (Button)field.GetValue(comp);
                }
            }

            var buttons = go.GetComponentsInChildren<Button>(true);
            foreach (var b in buttons)
            {
                if (b == null) continue;
                string n = b.name.ToLower();
                if (n.Contains("next") || n.Contains("continue") || n.Contains("finish") || n.Contains("submit"))
                {
                    return b;
                }
            }

            if (buttons.Length == 1) return buttons[0];
            return null;
        }

        private bool CheckCustomGameRoundCompleted(GameObject instance)
        {
            if (instance == null) return true;

            var components = instance.GetComponents<MonoBehaviour>();
            foreach (var comp in components)
            {
                if (comp == null) continue;
                var method = comp.GetType().GetMethod("IsRoundCompleted", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (method != null && method.ReturnType == typeof(bool))
                {
                    return (bool)method.Invoke(comp, null);
                }
            }
            return true;
        }

        private bool IsCurrentRoundCompleted()
        {
            if (ActiveLevel == null || _currentPageIndex >= ActiveLevel.pages.Count) return true;
            PageData page = ActiveLevel.pages[_currentPageIndex];

            if (_activeGameModeInstance == null) return false;

            switch (page.gameType)
            {
                case GameType.Counting:
                    var counting = _activeGameModeInstance.GetComponent<CountingGameManager>();
                    return counting != null && counting.IsRoundCompleted();

                case GameType.Addition:
                    var addition = _activeGameModeInstance.GetComponent<AdditionGameManager>();
                    return addition != null && addition.IsRoundCompleted();

                case GameType.Comparison:
                    var comparison = _activeGameModeInstance.GetComponent<ComparisonGameManager>();
                    return comparison != null && comparison.IsRoundCompleted();

                case GameType.Matching:
                    var matching = _activeGameModeInstance.GetComponent<MatchGameManager>();
                    return matching != null && matching.IsRoundCompleted();

                case GameType.Recall:
                    var recall = _activeGameModeInstance.GetComponent<NumberRecallGameManager>();
                    return recall != null && recall.IsRoundCompleted();

                case GameType.Tracing:
                    var tracing = _activeGameModeInstance.GetComponent<TracingModeManager>();
                    return tracing != null && tracing.IsRoundCompleted();

                case GameType.Map:
                    return CheckCustomGameRoundCompleted(_activeGameModeInstance);

                case GameType.HowMany:
                    var howMany = _activeGameModeInstance.GetComponent<HowManyGameManager>();
                    return howMany != null && howMany.IsRoundCompleted();

                case GameType.Sequence:
                    var sequence = _activeGameModeInstance.GetComponent<SequenceGameManager>();
                    return sequence != null && sequence.IsRoundCompleted();

                case GameType.Crossword:
                    var crossword = _activeGameModeInstance.GetComponent<CrosswordGameManager>();
                    return crossword != null && crossword.IsRoundCompleted();

                case GameType.Spelling:
                    var spelling = _activeGameModeInstance.GetComponent<SpellingGameManager>();
                    return spelling != null && spelling.IsRoundCompleted();
            }

            if (page.customGamePrefab != null)
            {
                return CheckCustomGameRoundCompleted(_activeGameModeInstance);
            }

            return true;
        }

        private T GetPrivateField<T>(object obj, string fieldName)
        {
            if (obj == null) return default;
            var field = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                return (T)field.GetValue(obj);
            }
            return default;
        }

        private int GetPrivateListCount(object obj, string fieldName)
        {
            if (obj == null) return 0;
            var field = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                var list = field.GetValue(obj) as System.Collections.ICollection;
                if (list != null) return list.Count;
            }
            return 0;
        }

        private T InvokePrivateMethod<T>(object obj, string methodName)
        {
            if (obj == null) return default;
            var method = obj.GetType().GetMethod(methodName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (method != null)
            {
                return (T)method.Invoke(obj, null);
            }
            return default;
        }

        private T GetProperty<T>(object obj, string propertyName)
        {
            if (obj == null) return default;
            var prop = obj.GetType().GetProperty(propertyName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (prop != null)
            {
                return (T)prop.GetValue(obj);
            }
            return default;
        }

        private void SetAnswerGridOpacity(GameObject gridGo, float alpha)
        {
            if (gridGo == null) return;
            var cg = gridGo.GetComponent<CanvasGroup>();
            if (cg == null) cg = gridGo.AddComponent<CanvasGroup>();
            cg.alpha = alpha;
            cg.blocksRaycasts = (alpha > 0.1f);
        }

        private void StartDialogueSequence(List<DialogueLine> lines, System.Action onSequenceComplete)
        {
            if (lines == null || lines.Count == 0)
            {
                onSequenceComplete?.Invoke();
                return;
            }

            if (_dialogueCoroutine != null) StopCoroutine(_dialogueCoroutine);
            _dialogueCoroutine = StartCoroutine(DialogueSequenceRoutine(lines, onSequenceComplete));
        }

        private IEnumerator DialogueSequenceRoutine(List<DialogueLine> lines, System.Action onSequenceComplete)
        {
            // 0. Wait until the scene transition curtains are fully open/inactive before showing the dialogue
            if (SceneTransitionManager.Instance != null)
            {
                while (SceneTransitionManager.Instance.IsTransitioning)
                {
                    yield return null;
                }
            }

            // Wait for any playing number/letter voice to finish so dialogue does not interrupt or overlap it
            if (KidGame.Audio.AudioManager.Instance != null)
            {
                while (KidGame.Audio.AudioManager.Instance.IsVoicePlaying)
                {
                    yield return null;
                }
            }

            if (dialoguePanel != null)
            {
                dialoguePanel.transform.DOKill();
                dialoguePanel.transform.localScale = Vector3.zero;
                dialoguePanel.SetActive(true);
                dialoguePanel.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
            }

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                _activeDialogueLineIndex = i;
                _skipDialogueDelay = false;
                _lineDisplayStartTime = Time.time;

                // Play dialogue pop SFX on every line change in the sequence
                KidGame.Audio.AudioManager.Instance?.PlayDialoguePopSfx();

                // 1. Set up mascot animation and flip
                if (dialogueMascotAnimator != null)
                {
                    if (!string.IsNullOrEmpty(line.mascotAnimationTrigger))
                    {
                        string triggerName = line.mascotAnimationTrigger;
                        if (triggerName.Equals("Hi", System.StringComparison.OrdinalIgnoreCase))
                        {
                            triggerName = "isHi";
                        }
                        else if (triggerName.Equals("Idle", System.StringComparison.OrdinalIgnoreCase))
                        {
                            triggerName = "isIdle";
                        }
                        dialogueMascotAnimator.SetTrigger(triggerName);
                    }
                    else
                    {
                        dialogueMascotAnimator.SetTrigger("isIdle");
                    }
                }

                if (dialogueMascotSpriteRenderer != null)
                {
                    dialogueMascotSpriteRenderer.flipX = false;
                }

                // Pop up only the message bubble/box on every new line
                if (dialogueMessageBox != null)
                {
                    dialogueMessageBox.transform.DOKill();
                    dialogueMessageBox.transform.localScale = Vector3.zero;
                    dialogueMessageBox.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
                }

                // 2. Format and typewrite text
                string playerName = PlayerPrefs.GetString("SingleWordName", "Kid");
                _currentFullText = line.text.Replace("{PLAYERNAME}", playerName).Replace("{playername}", playerName);

                _isTyping = true;
                if (_typewriterCoroutine != null) StopCoroutine(_typewriterCoroutine);
                _typewriterCoroutine = StartCoroutine(TypewriteText(_currentFullText));

                // Wait until typing is finished
                yield return new WaitUntil(() => !_isTyping);

                // 3. Wait for the required duration (10 seconds for all lines)
                float delay = 10.0f;
                float elapsed = 0f;
                while (elapsed < delay && !_skipDialogueDelay)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }

            // Close dialogue with scale down tween
            if (dialoguePanel != null)
            {
                bool isClosed = false;
                dialoguePanel.transform.DOKill();
                dialoguePanel.transform.DOScale(Vector3.zero, 0.25f).SetEase(Ease.InBack).OnComplete(() => {
                    dialoguePanel.SetActive(false);
                    isClosed = true;
                });
                yield return new WaitUntil(() => isClosed);
            }

            // Trigger isIdle on closed
            if (dialogueMascotAnimator != null)
            {
                dialogueMascotAnimator.SetTrigger("isIdle");
            }
            if (dialogueMascotSpriteRenderer != null)
            {
                dialogueMascotSpriteRenderer.flipX = false;
            }

            onSequenceComplete?.Invoke();
        }

        private IEnumerator TypewriteText(string text)
        {
            if (dialogueText != null)
            {
                dialogueText.text = text;
                dialogueText.maxVisibleCharacters = 0;

                for (int i = 0; i <= text.Length; i++)
                {
                    dialogueText.maxVisibleCharacters = i;
                    yield return new WaitForSeconds(0.01f); // Slower, more readable typing speed
                }
            }
            _isTyping = false;
        }

        public void RestartCurrentLevel()
        {
            Debug.Log("[GameFlowManager] Restarting Current Level...");
            if (SceneTransitionManager.Instance != null)
            {
                string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                SceneTransitionManager.Instance.LoadSceneWithTransition(currentScene);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            }
        }

        public void QuitCurrentLevelAndGoHome()
        {
            Debug.Log("[GameFlowManager] Quitting to Home...");
            KidGame.Audio.AudioManager.Instance?.PlayMainMenuBgm();
            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.LoadSceneWithTransition("Level");
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Level");
            }
        }
    }
}