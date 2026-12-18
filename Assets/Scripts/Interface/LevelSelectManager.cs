using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace KidGame.Interface
{
    [ExecuteAlways]
    public class LevelSelectManager : MonoBehaviour
    {
        [Header("Scroll References")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform viewportRt;
        [SerializeField] private RectTransform contentRt;

        [Header("Prefabs")]
        [SerializeField] private GameObject levelButtonPrefab;

        [Header("Navigation Buttons")]
        [SerializeField] private Button leftButton;
        [SerializeField] private Button rightButton;
        [SerializeField] private TMP_Text pageIndicatorText;

        [Header("Dynamic Database Settings")]
        [SerializeField] private LevelDatabase levelDatabase; // Age 3-5 LevelDatabase asset
        [SerializeField] private LevelDatabase age6To8Database; // Age 6-8 LevelDatabase asset
        [SerializeField] private LevelDatabase age9To10Database; // Age 9-10 LevelDatabase asset
        [SerializeField] private ThemeDatabase themeDatabase; // Drop your ThemeDatabase asset here!
        [SerializeField] private int levelsPerPage = 9;
        [SerializeField] private float transitionDuration = 0.4f;
        [SerializeField] private Ease transitionEase = Ease.OutQuad;

        [Header("Grid Layout Settings for Pages")]
        [SerializeField] private Vector2 cellSize = new Vector2(100f, 100f);
        [SerializeField] private Vector2 spacing = new Vector2(30f, 30f);
        [SerializeField] private int gridConstraintCount = 3; // 3 columns

        private int _currentPage = 0;
        private int _totalPages = 1;
        private Tween _scrollTween;
        private Vector2 _lastViewportSize;

        private void Start()
        {
            OrientationManager.LockToPortrait();
            InitializeLevelSelect();
        }

        private void Update()
        {
            // Dynamically handle screen resolution/viewport size changes
            if (viewportRt != null && viewportRt.rect.size != _lastViewportSize)
            {
                _lastViewportSize = viewportRt.rect.size;
                UpdatePageSizes();
            }
        }

        public void InitializeLevelSelect()
        {
            if (scrollRect == null || contentRt == null || viewportRt == null)
            {
                Debug.LogError("[LevelSelectManager] Missing critical scroll references!");
                return;
            }

            // Clean up existing page containers cleanly
            for (int i = contentRt.childCount - 1; i >= 0; i--)
            {
                Transform child = contentRt.GetChild(i);
                child.SetParent(null);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            AgeGroup activeAgeGroup = AgeGroupUtility.GetActiveAgeGroup();
            LevelDatabase activeDatabase = GetDatabaseForAgeGroup(activeAgeGroup);
            if (activeDatabase == null || activeDatabase.allLevels.Count == 0)
            {
                Debug.LogWarning($"[LevelSelectManager] LevelDatabase for {activeAgeGroup} is empty or unassigned.");
                _totalPages = 1;
                _currentPage = 0;
                UpdateNavigationUI();
                return;
            }

            var filteredLevels = activeDatabase.GetLevelsForAgeGroup(activeAgeGroup);
            if (filteredLevels.Count == 0)
            {
                Debug.LogWarning($"[LevelSelectManager] No levels found in LevelDatabase for age group {activeAgeGroup}.");
                _totalPages = 1;
                _currentPage = 0;
                UpdateNavigationUI();
                return;
            }

            int totalLevels = filteredLevels.Count;
            _totalPages = Mathf.CeilToInt((float)totalLevels / levelsPerPage);
            if (_totalPages < 1) _totalPages = 1;

            ConfigureContentLayout();

            // Spawn dynamic pages and buttons based on filtered Database entry counts
            int spawnedLevels = 0;
            for (int p = 0; p < _totalPages; p++)
            {
                GameObject pageGo = new GameObject($"Page_{p + 1}", typeof(RectTransform));
                RectTransform pageRt = pageGo.GetComponent<RectTransform>();
                pageRt.SetParent(contentRt, false);

                // Page setup
                LayoutElement le = pageGo.AddComponent<LayoutElement>();
                le.preferredWidth = viewportRt.rect.width;
                le.preferredHeight = viewportRt.rect.height;

                GridLayoutGroup grid = pageGo.AddComponent<GridLayoutGroup>();
                grid.cellSize = cellSize;
                grid.spacing = spacing;
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                grid.childAlignment = TextAnchor.UpperCenter;
                grid.padding = new RectOffset(20, 20, 30, 30);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = gridConstraintCount;

                int levelsOnThisPage = Mathf.Min(levelsPerPage, totalLevels - spawnedLevels);
                for (int i = 0; i < levelsOnThisPage; i++)
                {
                    LevelData data = filteredLevels[spawnedLevels];
                    spawnedLevels++;
                    if (data == null) continue;

                    if (levelButtonPrefab != null)
                    {
                        GameObject btnGo = Instantiate(levelButtonPrefab, pageRt);
                        btnGo.name = $"Level_{data.levelNumber} - {data.levelName}";

                        // 1. Update text label dynamically with level number
                        TMP_Text label = btnGo.GetComponentInChildren<TMP_Text>();
                        if (label != null)
                        {
                            label.text = data.levelNumber.ToString();
                        }

                        // 2. Setup progression state (unlocked state check using per-age-group key)
                        string unlockedKey = AgeGroupUtility.GetUnlockedKey(activeAgeGroup, data.levelNumber);
                        bool isUnlocked = PlayerPrefs.GetInt(unlockedKey, (data.isUnlockedByDefault || data.levelNumber == 1) ? 1 : 0) == 1;

                        // 3. Style level button and stars
                        var levelUI = btnGo.GetComponent<LevelButtonUI>();
                        int starsCount = PlayerPrefs.GetInt(AgeGroupUtility.GetStarsKey(activeAgeGroup, data.levelNumber), 0);
                        if (levelUI != null)
                        {
                            if (levelUI.buttonBackground != null)
                            {
                                Color normalColor = data.levelThemeColor;
                                if (themeDatabase != null && !string.IsNullOrEmpty(data.themePresetName))
                                {
                                    var preset = themeDatabase.GetPreset(data.themePresetName);
                                    if (preset != null)
                                    {
                                        normalColor = preset.themeColor;
                                    }
                                }
                                normalColor.a = 1f;

                                // Keep normal color for locked levels (Unity's disabled button state will desaturate/blur it naturally)
                                levelUI.buttonBackground.color = normalColor;
                            }

                            for (int s = 0; s < levelUI.stars.Length; s++)
                            {
                                if (levelUI.stars[s] != null)
                                {
                                    if (s < starsCount)
                                    {
                                        levelUI.stars[s].color = levelUI.activeStarColor;
                                    }
                                    else
                                    {
                                        // Default star color is white, with a higher opacity if the level is unlocked
                                        float alpha = isUnlocked ? 0.5f : 0.25f;
                                        levelUI.stars[s].color = new Color(1f, 1f, 1f, alpha);
                                    }
                                }
                            }
                        }

                        Button btn = btnGo.GetComponent<Button>();
                        if (btn != null)
                        {
                            btn.interactable = isUnlocked;

                            if (Application.isPlaying)
                            {
                                int currentLevelIndex = spawnedLevels;
                                btn.onClick.AddListener(() => OnLevelSelected(data, currentLevelIndex));
                            }
                        }
                    }
                }
            }

            if (leftButton != null && Application.isPlaying)
            {
                leftButton.onClick.RemoveAllListeners();
                leftButton.onClick.AddListener(PreviousPage);
            }

            if (rightButton != null && Application.isPlaying)
            {
                rightButton.onClick.RemoveAllListeners();
                rightButton.onClick.AddListener(NextPage);
            }

            Canvas.ForceUpdateCanvases();

            // Auto-navigate to the page containing the current active/unlocked level
            int targetListIndex = 0;
            if (GameFlowManager.ActiveLevel != null && GameFlowManager.ActiveLevel.targetAgeGroup == activeAgeGroup)
            {
                int foundIndex = filteredLevels.FindIndex(l => l.levelNumber == GameFlowManager.ActiveLevel.levelNumber);
                if (foundIndex >= 0) targetListIndex = foundIndex;
            }
            else
            {
                // Find highest unlocked level in this age group
                for (int i = 0; i < filteredLevels.Count; i++)
                {
                    LevelData lvl = filteredLevels[i];
                    string unlockedKey = AgeGroupUtility.GetUnlockedKey(activeAgeGroup, lvl.levelNumber);
                    bool isUnlocked = PlayerPrefs.GetInt(unlockedKey, (lvl.isUnlockedByDefault || lvl.levelNumber == 1) ? 1 : 0) == 1;
                    if (isUnlocked)
                    {
                        targetListIndex = i;
                    }
                }
            }

            int targetPageIndex = targetListIndex / levelsPerPage;
            _currentPage = Mathf.Clamp(targetPageIndex, 0, _totalPages - 1);
            float normalizedPos = (_totalPages > 1) ? (float)_currentPage / (_totalPages - 1) : 0f;
            scrollRect.horizontalNormalizedPosition = normalizedPos;

            UpdateNavigationUI();
            UpdatePageSizes();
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

        private void ConfigureContentLayout()
        {
            // Configure ScrollRect
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            // Ensure Content has HorizontalLayoutGroup and ContentSizeFitter configured correctly
            HorizontalLayoutGroup hlg = contentRt.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = contentRt.gameObject.AddComponent<HorizontalLayoutGroup>();

            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.spacing = 0f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            ContentSizeFitter csf = contentRt.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = contentRt.gameObject.AddComponent<ContentSizeFitter>();

            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        }

        private void UpdatePageSizes()
        {
            if (contentRt == null || viewportRt == null) return;

            float w = viewportRt.rect.width;
            float h = viewportRt.rect.height;

            // Calculate dynamic cell size based on viewport dimensions
            int cols = gridConstraintCount;
            int rows = Mathf.CeilToInt((float)levelsPerPage / cols);
            if (cols < 1) cols = 1;
            if (rows < 1) rows = 1;

            // Dynamic padding & spacing that scales with viewport height to maximize button space on short/tablet screens
            float paddingTop = Mathf.Clamp(h * 0.08f, 10f, 35f);
            float paddingBottom = Mathf.Clamp(h * 0.08f, 10f, 35f);
            float paddingLeft = Mathf.Clamp(w * 0.06f, 10f, 30f);
            float paddingRight = Mathf.Clamp(w * 0.06f, 10f, 30f);

            float dynamicSpacingX = Mathf.Clamp(w * 0.06f, 10f, 25f);
            float dynamicSpacingY = Mathf.Clamp(h * 0.06f, 10f, 25f);

            float availW = w - paddingLeft - paddingRight - dynamicSpacingX * (cols - 1);
            float cellW = cols > 0 ? (availW / cols) : 90f;

            float availH = h - paddingTop - paddingBottom - dynamicSpacingY * (rows - 1);
            float cellH = rows > 0 ? (availH / rows) : 90f;

            // Maintain perfectly square buttons scaled to fit the whiteboard area, extending minimum clamp down to 35f for short screens
            float optimalSize = Mathf.Min(cellW, cellH);
            optimalSize = Mathf.Clamp(optimalSize, 35f, 150f);

            Vector2 dynamicCellSize = new Vector2(optimalSize, optimalSize);

            foreach (Transform child in contentRt)
            {
                LayoutElement le = child.GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.preferredWidth = w;
                    le.preferredHeight = h;
                }

                GridLayoutGroup grid = child.GetComponent<GridLayoutGroup>();
                if (grid != null)
                {
                    grid.padding = new RectOffset((int)paddingLeft, (int)paddingRight, (int)paddingTop, (int)paddingBottom);
                    grid.cellSize = dynamicCellSize;
                    grid.spacing = new Vector2(dynamicSpacingX, dynamicSpacingY);
                }
            }

            // Dynamically scale and position the bottom navigation panel components relative to screen size
            float navBtnSize = Mathf.Clamp(optimalSize * 0.65f, 50f, 75f); // Scale nav buttons proportionally to level buttons
            float navOffset = Mathf.Clamp(w * 0.32f, 95f, 150f);            // Space out arrows based on board width

            if (leftButton != null)
            {
                RectTransform leftRt = leftButton.GetComponent<RectTransform>();
                if (leftRt != null)
                {
                    leftRt.sizeDelta = new Vector2(navBtnSize, navBtnSize);
                    leftRt.anchoredPosition = new Vector2(-navOffset, 15f);
                }
            }

            if (rightButton != null)
            {
                RectTransform rightRt = rightButton.GetComponent<RectTransform>();
                if (rightRt != null)
                {
                    rightRt.sizeDelta = new Vector2(navBtnSize, navBtnSize);
                    rightRt.anchoredPosition = new Vector2(navOffset, 15f);
                }
            }

            if (pageIndicatorText != null)
            {
                RectTransform indicatorRt = pageIndicatorText.GetComponent<RectTransform>();
                if (indicatorRt != null)
                {
                    // Slightly adjust height and vertical position to align with larger/smaller arrows
                    indicatorRt.anchoredPosition = new Vector2(0f, 15f + (navBtnSize - 35f) * 0.5f);
                    pageIndicatorText.fontSize = Mathf.Clamp(optimalSize * 0.28f, 18f, 26f); // Scale font size proportionally
                }
            }

            // Update ScrollRect positions smoothly on size change
            if (Application.isPlaying)
            {
                ScrollToPage(_currentPage);
            }
            else
            {
                Canvas.ForceUpdateCanvases();
                float targetNormalizedPos = _totalPages > 1 ? (float)_currentPage / (_totalPages - 1) : 0f;
                scrollRect.horizontalNormalizedPosition = targetNormalizedPos;
            }
        }

        public void NextPage()
        {
            if (_currentPage < _totalPages - 1)
            {
                ScrollToPage(_currentPage + 1);
            }
        }

        public void PreviousPage()
        {
            if (_currentPage > 0)
            {
                ScrollToPage(_currentPage - 1);
            }
        }

        private void ScrollToPage(int pageIndex)
        {
            _currentPage = Mathf.Clamp(pageIndex, 0, _totalPages - 1);

            float targetNormalizedPos = _totalPages > 1 ? (float)_currentPage / (_totalPages - 1) : 0f;

            // Kill any active tween to prevent conflicts
            if (_scrollTween != null && _scrollTween.IsActive())
            {
                _scrollTween.Kill();
            }

            // Smoothly tween the horizontal normalized position
            _scrollTween = scrollRect.DONormalizedPos(new Vector2(targetNormalizedPos, 0f), transitionDuration)
                .SetEase(transitionEase)
                .OnComplete(UpdateNavigationUI);

            UpdateNavigationUI();
        }

        private void UpdateNavigationUI()
        {
            if (leftButton != null)
            {
                leftButton.interactable = _currentPage > 0;
            }

            if (rightButton != null)
            {
                rightButton.interactable = _currentPage < _totalPages - 1;
            }

            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = $"{_currentPage + 1}/{_totalPages}";
            }
        }

        private void OnLevelSelected(LevelData data, int levelIndex)
        {
            if (data == null) return;

            int actualLevelNumber = data.levelNumber > 0 ? data.levelNumber : levelIndex;
            string lessonHeaderText = $"LESSON {actualLevelNumber}";
            string lessonTitleText = !string.IsNullOrEmpty(data.levelName) ? data.levelName : lessonHeaderText;
            string lessonSubtitleText = data.levelSubtitle;

            Debug.Log($"[LevelSelectManager] Loading scriptable Level: {data.levelName} (Lesson {actualLevelNumber})");
            
            // Assign active level details so GameFlowManager can access it
            KidGame.Interface.GameFlowManager.ActiveLevel = data;

            // All dynamic scriptable levels run inside the unified "Game" scene
            string sceneToLoad = "Game";

            if (SceneTransitionManager.Instance != null)
            {
                Color themeColor = data.levelThemeColor;
                if (themeDatabase != null && !string.IsNullOrEmpty(data.themePresetName))
                {
                    var preset = themeDatabase.GetPreset(data.themePresetName);
                    if (preset != null)
                    {
                        themeColor = preset.themeColor;
                    }
                }
                themeColor.a = 1f;

                SceneTransitionManager.Instance.LoadLevelWithTransition(
                    sceneToLoad,
                    lessonHeaderText,
                    lessonTitleText,
                    lessonSubtitleText,
                    themeColor
                );
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneToLoad);
            }
        }
    }
}
