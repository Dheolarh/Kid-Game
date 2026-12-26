using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Mechanics.Counting;
using KidGame.Interface;

namespace KidGame.Mechanics.Addition
{
    public class AdditionGameManager : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────

        [Header("Prefabs")]
        [Tooltip("Object icon prefabs — need at least 2 (left/right use different ones per slot).")]
        [SerializeField] private GameObject[] objectCategoryPrefabs;
        [Tooltip("The AdditionSlot row prefab (normal mode).")]
        [SerializeField] private GameObject slotPrefab;
        [Tooltip("The AdditionSlot row prefab (count-add mode).")]
        [SerializeField] private GameObject countAddSlotPrefab;
        [Tooltip("The AdditionSlot row prefab (numbers-only mode).")]
        [SerializeField] private GameObject numbersOnlySlotPrefab;
        [Tooltip("The MinusCountSlot row prefab (Minus Count Slots.prefab).")]
        [SerializeField] private GameObject minusCountSlotPrefab;
        [Tooltip("The tappable item prefab for Minus Count mode (objects minused.prefab).")]
        [SerializeField] private GameObject minusCountItemPrefab;
        [Tooltip("The AnswerCard draggable prefab (same as counting game).")]
        [SerializeField] private GameObject answerCardPrefab;

        [Header("Containers")]
        [SerializeField] private Transform slotsContainer;
        [SerializeField] private Transform answersContainer;

        [Header("Shared")]
        [SerializeField] private Button nextButton;

        [Header("Config")]
        [Tooltip("Number of slot rows per round.")]
        [SerializeField] private int slotCount = 5;
        [Tooltip("Minimum number of objects per grid side.")]
        [SerializeField] private int minPerGrid = 1;
        [Tooltip("Maximum number of objects per grid side.")]
        [SerializeField] private int maxPerGrid = 12;

        [Header("Dice Mode")]
        [Tooltip("If true, spawns dice prefabs for counting instead of regular prefabs.")]
        [SerializeField] private bool diceMode;
        [Tooltip("Dice prefabs for face values 1 to 6 (index 0 = face 1, index 1 = face 2, ..., index 5 = face 6).")]
        [SerializeField] private GameObject[] dicePrefabs;

        [Header("Fingers Mode")]
        [Tooltip("If true, spawns finger prefabs for counting.")]
        [SerializeField] private bool fingerMode;
        [Tooltip("Finger prefabs for values 1 to 5 (index 0 = 1 finger, ..., index 4 = 5 fingers).")]
        [SerializeField] private GameObject[] fingerPrefabs;

        [Header("Mode Configuration")]
        [SerializeField] private ArithmeticOperation operation = ArithmeticOperation.Addition;
        [Tooltip("If true, requires counting the left/right groups as sub-answers before adding/subtracting them.")]
        [SerializeField] private bool countAddMode;
        [Tooltip("If true, spawns objects of one type and the player taps to cross out/subtract until the threshold.")]
        [SerializeField] private bool minusCountMode;

        public bool CountAddMode => countAddMode;
        public bool MinusCountMode => minusCountMode;

        [Header("Numbers Only Mode")]
        [SerializeField] private bool numbersOnlyMode;
        [Tooltip("Minimum number of operands in the addition equation.")]
        [SerializeField, Range(2, 5)] private int minOperandCount = 2;
        [Tooltip("Maximum number of operands in the addition equation.")]
        [SerializeField, Range(2, 5)] private int maxOperandCount = 3;
        [Tooltip("Minimum value of generated numbers in the addition equation.")]
        [SerializeField] private int minNumberValue = 1;
        [Tooltip("Maximum value of generated numbers in the addition equation.")]
        [SerializeField] private int maxNumberValue = 50;
        [SerializeField] private GameObject numberBoxPrefab;
        [SerializeField] private GameObject plusSymbolPrefab;
        [SerializeField] private GameObject minusSymbolPrefab;
        [SerializeField] private GameObject equalsSymbolPrefab;
        [Tooltip("Optional sprite override for the minus operator in object-based slots (auto-read from Minus Symbol Prefab if empty).")]
        [SerializeField] private Sprite minusOperatorSprite;

        public Sprite MinusOperatorSprite
        {
            get
            {
                if (minusOperatorSprite != null) return minusOperatorSprite;
                GameObject prefab = minusSymbolPrefab;
                #if UNITY_EDITOR
                if (prefab == null)
                {
                    prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arithmetic Game/minus.prefab");
                }
                #endif
                if (prefab != null)
                {
                    var img = prefab.GetComponentInChildren<Image>(true);
                    if (img != null && img.sprite != null) return img.sprite;
                }
                return null;
            }
        }

        public bool NumbersOnlyMode => numbersOnlyMode;
        public Color GetColorForIndex(int idx) => Palette[idx % Palette.Length];

        [Header("Object Category Themes")]
        [Tooltip("Define themed collections of object prefabs (e.g., Ocean, Animals). Enable one to restrict spawning to that collection.")]
        [SerializeField] private List<ObjectCategoryTheme> themes;


        private static readonly Color[] Palette =
        {
            new Color(0.91f, 0.30f, 0.24f),   // red
            new Color(0.20f, 0.60f, 0.86f),   // blue
            new Color(0.95f, 0.61f, 0.07f),   // orange
            new Color(0.15f, 0.68f, 0.38f),   // green
            new Color(0.61f, 0.35f, 0.71f),   // purple
            new Color(0.10f, 0.74f, 0.61f),   // teal
        };

        // ── Runtime state ─────────────────────────────────────────────────────

        private readonly List<MonoBehaviour> _slots = new List<MonoBehaviour>();
        private readonly List<AnswerCard>   _cards = new List<AnswerCard>();
        private int _answeredCount;

        // ── Orientation ─────────────────────────────────────────────────────

        public Button NextButton => nextButton;

        public void Configure(int slotCount, int minPerGrid, int maxPerGrid, bool diceMode, bool fingerMode, bool countAddMode, bool numbersOnlyMode, int minOperandCount, int maxOperandCount, int minNumberValue, int maxNumberValue, string activeThemeName, ArithmeticOperation operation = ArithmeticOperation.Addition, bool minusCountMode = false)
        {
            this.slotCount = slotCount;
            this.minPerGrid = minPerGrid;
            this.maxPerGrid = maxPerGrid;
            this.diceMode = diceMode;
            this.fingerMode = fingerMode;
            this.countAddMode = countAddMode;
            this.minusCountMode = minusCountMode;
            this.numbersOnlyMode = numbersOnlyMode;
            this.minOperandCount = minOperandCount;
            this.maxOperandCount = maxOperandCount;
            this.minNumberValue = minNumberValue;
            this.maxNumberValue = maxNumberValue;
            this.operation = operation;

            if (themes != null)
            {
                foreach (var theme in themes)
                {
                    if (theme != null)
                    {
                        theme.isEnabled = (theme.themeName == activeThemeName);
                    }
                }
            }

            _slots.Clear();
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────

        private void OnEnable()
        {
            ConfigureNextButton(nextButton);
            SetNextButtonInteractable(false);

            if (KidGame.Interface.GameFlowManager.Instance == null)
            {
                if (nextButton != null) nextButton.onClick.AddListener(GenerateRound);
            }

            GenerateRound();
        }

        private void ConfigureNextButton(Button btn)
        {
            if (btn == null) return;
            var colors = btn.colors;
            var disabled = colors.normalColor;
            disabled.a = 0.6f;
            colors.disabledColor = disabled;
            btn.colors = colors;
        }

        private void SetNextButtonInteractable(bool interactable)
        {
            if (nextButton != null) nextButton.interactable = (KidGame.Interface.GameFlowManager.Instance != null) || interactable;
        }

        // ── Public API (called by AdditionSlot via lambda) ────────────────────

        /// <summary>Called once per correctly-answered slot.</summary>
        public void OnSlotAnswered()
        {
            _answeredCount++;
            if (_answeredCount >= _slots.Count)
                SetNextButtonInteractable(true);
            GameFlowManager.Instance?.NotifyRoundStateChanged();
        }

        // ── Round Management ──────────────────────────────────────────────────

        public void GenerateRound()
        {
            var activePrefabs = GetActiveThemePrefabs();
            if (activePrefabs == null || activePrefabs.Length == 0)
            {
                activePrefabs = objectCategoryPrefabs;
            }

            // ── Validate required Inspector references ────────────────────────
            if (diceMode)
            {
                if (dicePrefabs == null || dicePrefabs.Length != 6)
                {
                    Debug.LogError("[AdditionGame] Dice Mode is enabled, but Dice Prefabs array does not have exactly 6 elements.");
                    return;
                }
                for (int i = 0; i < 6; i++)
                {
                    if (dicePrefabs[i] == null)
                    {
                        Debug.LogError($"[AdditionGame] Dice Prefab at index {i} is not assigned.");
                        return;
                    }
                }
            }
            else if (fingerMode)
            {
                if (fingerPrefabs == null || fingerPrefabs.Length != 5)
                {
                    Debug.LogError("[AdditionGame] Finger Mode is enabled, but Finger Prefabs array does not have exactly 5 elements.");
                    return;
                }
                for (int i = 0; i < 5; i++)
                {
                    if (fingerPrefabs[i] == null)
                    {
                        Debug.LogError($"[AdditionGame] Finger Prefab at index {i} is not assigned.");
                        return;
                    }
                }
            }
            else
            {
                if (activePrefabs == null || activePrefabs.Length == 0)
                {
                    Debug.LogError("[AdditionGame] No object prefabs available. Assign default category prefabs or enable an object category theme.");
                    return;
                }
            }
            #if UNITY_EDITOR
            if (minusCountMode && minusCountSlotPrefab == null)
            {
                minusCountSlotPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arithmetic Game/Minus Count Slots.prefab");
            }
            if (minusCountMode && minusCountItemPrefab == null)
            {
                minusCountItemPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arithmetic Game/objects minused.prefab");
            }
            #endif

            var prefabToSpawn = minusCountMode
                ? minusCountSlotPrefab
                : ((countAddMode && !numbersOnlyMode) ? countAddSlotPrefab : (numbersOnlyMode ? numbersOnlySlotPrefab : slotPrefab));
            if (prefabToSpawn == null) prefabToSpawn = slotPrefab;

            if (prefabToSpawn == null)
            {
                Debug.LogError($"[AdditionGame] {(numbersOnlyMode ? "Numbers-Only" : (countAddMode ? "Count-Add" : "Normal"))} Slot Prefab is not assigned in the Inspector.");
                return;
            }
            if (answerCardPrefab == null)
            {
                Debug.LogError("[AdditionGame] Answer Card Prefab is not assigned in the Inspector.");
                return;
            }
            if (slotsContainer == null)
            {
                Debug.LogError("[AdditionGame] Slots Container for the current orientation is not assigned.");
                return;
            }
            if (answersContainer == null)
            {
                Debug.LogError("[AdditionGame] Answers Container for the current orientation is not assigned.");
                return;
            }
            // ─────────────────────────────────────────────────────────────────

            ClearPrevious();
            _answeredCount = 0;
            SetNextButtonInteractable(false);

            List<int> sums = new List<int>();
            List<bool> slotIsSubtraction = new List<bool>(slotCount);
            for (int s = 0; s < slotCount; s++)
            {
                bool isSub = minusCountMode ||
                             operation == ArithmeticOperation.Subtraction ||
                             (operation == ArithmeticOperation.Mixed && Random.value < 0.5f);
                slotIsSubtraction.Add(isSub);
            }

            var slotData = new List<(List<GameObject> leftPrefabs, List<GameObject> rightPrefabs, List<int> leftValues, List<int> rightValues, int leftSum, int rightSum)>();
            List<(int left, int right)> normalPairs = null;
            var equations = new List<List<int>>();

            if (numbersOnlyMode)
            {
                int minOp = Mathf.Max(2, minOperandCount);
                int maxOp = Mathf.Max(minOp, maxOperandCount);
                for (int s = 0; s < slotCount; s++)
                {
                    int opCount = Random.Range(minOp, maxOp + 1);
                    var eq = new List<int>();
                    bool isSub = slotIsSubtraction[s];

                    if (isSub)
                    {
                        int minStart = Mathf.Min(maxNumberValue, minNumberValue * (opCount - 1) + 1);
                        int first = Random.Range(Mathf.Max(minNumberValue, minStart), maxNumberValue + 1);
                        eq.Add(first);
                        int running = first;

                        for (int o = 1; o < opCount; o++)
                        {
                            int remainingOpsAfter = opCount - 1 - o;
                            int maxAllowed = Mathf.Max(minNumberValue, running - remainingOpsAfter * minNumberValue - 1);
                            maxAllowed = Mathf.Min(maxAllowed, maxNumberValue);
                            int val = Random.Range(minNumberValue, maxAllowed + 1);
                            if (val > running) val = running;
                            eq.Add(val);
                            running -= val;
                        }

                        equations.Add(eq);
                        sums.Add(running);
                    }
                    else
                    {
                        int sum = 0;
                        for (int o = 0; o < opCount; o++)
                        {
                            int val = Random.Range(minNumberValue, maxNumberValue + 1);
                            eq.Add(val);
                            sum += val;
                        }
                        equations.Add(eq);
                        sums.Add(sum);
                    }
                }
            }
            else if (diceMode || fingerMode)
            {
                int maxVal = diceMode ? 6 : 5;
                var rawPairs = GenerateDiceOrFingerPairs(slotCount, minPerGrid, maxPerGrid, maxVal, slotIsSubtraction);
                for (int s = 0; s < rawPairs.Count; s++)
                {
                    var pair = rawPairs[s];
                    bool isSub = slotIsSubtraction[s];
                    sums.Add(isSub ? (pair.leftSum - pair.rightSum) : (pair.leftSum + pair.rightSum));
                }

                slotData = new List<(List<GameObject> leftPrefabs, List<GameObject> rightPrefabs, List<int> leftValues, List<int> rightValues, int leftSum, int rightSum)>();
                foreach (var pair in rawPairs)
                {
                    var leftPrefabs = new List<GameObject>();
                    foreach (var val in pair.leftValues)
                        leftPrefabs.Add(diceMode ? dicePrefabs[val - 1] : fingerPrefabs[val - 1]);

                    var rightPrefabs = new List<GameObject>();
                    foreach (var val in pair.rightValues)
                        rightPrefabs.Add(diceMode ? dicePrefabs[val - 1] : fingerPrefabs[val - 1]);

                    slotData.Add((leftPrefabs, rightPrefabs, pair.leftValues, pair.rightValues, pair.leftSum, pair.rightSum));
                }
            }
            else
            {
                normalPairs = GenerateUniqueResultPairs(slotCount, minPerGrid, maxPerGrid, slotIsSubtraction);
                for (int s = 0; s < normalPairs.Count; s++)
                {
                    bool isSub = slotIsSubtraction[s];
                    sums.Add(isSub ? (normalPairs[s].left - normalPairs[s].right) : (normalPairs[s].left + normalPairs[s].right));
                }
            }

            // 4. Collect and shuffle answer values
            var answerValues = new List<int>();
            if (countAddMode && !numbersOnlyMode && !minusCountMode)
            {
                if (diceMode || fingerMode)
                {
                    for (int s = 0; s < slotData.Count; s++)
                    {
                        var data = slotData[s];
                        bool isSub = slotIsSubtraction[s];
                        answerValues.Add(data.leftSum);
                        answerValues.Add(data.rightSum);
                        answerValues.Add(isSub ? (data.leftSum - data.rightSum) : (data.leftSum + data.rightSum));
                    }
                }
                else
                {
                    for (int s = 0; s < normalPairs.Count; s++)
                    {
                        var pair = normalPairs[s];
                        bool isSub = slotIsSubtraction[s];
                        answerValues.Add(pair.left);
                        answerValues.Add(pair.right);
                        answerValues.Add(isSub ? (pair.left - pair.right) : (pair.left + pair.right));
                    }
                }
            }
            else
            {
                answerValues.AddRange(sums);
            }
            Shuffle(answerValues);

            // 3. Shuffle color palette (exactly matching the number of answers)
            var colors = new List<Color>();
            for (int i = 0; i < answerValues.Count; i++)
            {
                colors.Add(Palette[i % Palette.Length]);
            }
            Shuffle(colors);

            // 5. Spawn arithmetic slots
            int actualSlotCount = minusCountMode ? normalPairs.Count : (numbersOnlyMode ? equations.Count : ((diceMode || fingerMode) ? slotData.Count : normalPairs.Count));
            for (int i = 0; i < actualSlotCount; i++)
            {
                var go = Instantiate(prefabToSpawn, slotsContainer);
                bool isSub = slotIsSubtraction[i];

                if (minusCountMode)
                {
                    var slot = go.GetComponent<MinusCountSlot>();
                    if (slot == null) slot = go.AddComponent<MinusCountSlot>();

                    var chosenPrefab = activePrefabs[Random.Range(0, activePrefabs.Length)];
                    Sprite objSprite = null;
                    if (chosenPrefab != null)
                    {
                        var img = chosenPrefab.GetComponentInChildren<Image>(true);
                        if (img != null) objSprite = img.sprite;
                    }

                    slot.Setup(objSprite, normalPairs[i].left, normalPairs[i].right, minusCountItemPrefab, this);
                    _slots.Add(slot);
                }
                else if (numbersOnlyMode)
                {
                    var slot = go.GetComponent<NumbersOnlyAdditionSlot>();
                    slot.Setup(equations[i], this, numberBoxPrefab, plusSymbolPrefab, equalsSymbolPrefab, isSub, minusSymbolPrefab);
                    _slots.Add(slot);
                }
                else
                {
                    var slot = go.GetComponent<AdditionSlot>();
                    if (diceMode || fingerMode)
                    {
                        var data = slotData[i];
                        slot.Setup(data.leftPrefabs, data.rightPrefabs, data.leftValues, data.rightValues, data.leftSum, data.rightSum, this, isSub);
                    }
                    else
                    {
                        // Pick categories for this slot row; subtraction uses the same object type on both sides
                        var catOrder = Enumerable.Range(0, activePrefabs.Length).ToList();
                        Shuffle(catOrder);
                        var leftPrefab  = activePrefabs[catOrder[0]];
                        var rightPrefab = isSub ? leftPrefab : activePrefabs[catOrder.Count > 1 ? catOrder[1] : catOrder[0]];

                        slot.Setup(leftPrefab,  normalPairs[i].left,
                                   rightPrefab, normalPairs[i].right,
                                   this, isSub);
                    }
                    _slots.Add(slot);
                }
            }

            // Force layout to recalculate immediately after spawning all slots
            var rt = slotsContainer.GetComponent<RectTransform>();
            if (rt != null) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rt);



            // 6. Spawn answer cards into the active orientation's answer grid
            for (int i = 0; i < answerValues.Count; i++)
            {
                var go   = Instantiate(answerCardPrefab, answersContainer);
                var card = go.GetComponent<AnswerCard>();
                card.Setup(answerValues[i], colors[i], customAcceptedScaleMultiplier: 1.4f);
                _cards.Add(card);
            }
            UpdateScrollLocking();
        }

        private void ClearPrevious()
        {
            if (slotsContainer != null)
            {
                for (int i = slotsContainer.childCount - 1; i >= 0; i--)
                {
                    var child = slotsContainer.GetChild(i);
                    child.gameObject.SetActive(false);
                    child.SetParent(null);
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
            if (answersContainer != null)
            {
                for (int i = answersContainer.childCount - 1; i >= 0; i--)
                {
                    var child = answersContainer.GetChild(i);
                    child.gameObject.SetActive(false);
                    child.SetParent(null);
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
            _slots.Clear();
            _cards.Clear();
        }

        private List<(List<int> leftValues, List<int> rightValues, int leftSum, int rightSum)> GenerateDiceOrFingerPairs(int count, int minPerGrid, int maxPerGrid, int maxValPerItem, List<bool> slotIsSubtraction)
        {
            var results = new List<(List<int>, List<int>, int, int)>();
            var normalPairs = GenerateUniqueResultPairs(count, minPerGrid, maxPerGrid, slotIsSubtraction);

            foreach (var pair in normalPairs)
            {
                var leftValues = BreakDownTargetSumIntoItems(pair.left, maxValPerItem);
                var rightValues = BreakDownTargetSumIntoItems(pair.right, maxValPerItem);
                results.Add((leftValues, rightValues, pair.left, pair.right));
            }

            return results;
        }

        private List<int> BreakDownTargetSumIntoItems(int targetSum, int maxValPerItem)
        {
            var items = new List<int>();
            int remaining = targetSum;

            if (remaining <= maxValPerItem)
            {
                items.Add(remaining);
                return items;
            }

            while (remaining > 0)
            {
                int chunk = Mathf.Min(maxValPerItem, remaining);
                items.Add(chunk);
                remaining -= chunk;
            }

            return items;
        }

        // ── Generation Helpers ────────────────────────────────────────────────

        private List<(int left, int right)> GenerateUniqueResultPairs(int count, int min, int max, List<bool> slotIsSubtraction)
        {
            var pairs = new List<(int, int)>();
            var usedResults = new HashSet<int>();

            for (int i = 0; i < count; i++)
            {
                bool isSub = (slotIsSubtraction != null && i < slotIsSubtraction.Count) && slotIsSubtraction[i];
                int chosenLeft = min;
                int chosenRight = min;
                bool foundUnique = false;

                int maxTries = 500;
                while (maxTries-- > 0)
                {
                    int left, right;
                    if (isSub)
                    {
                        if (max > min)
                        {
                            left = Random.Range(min + 1, max + 1);
                            right = Random.Range(min, left);
                        }
                        else
                        {
                            left = min;
                            right = min;
                        }
                    }
                    else
                    {
                        left = Random.Range(min, max + 1);
                        right = Random.Range(min, max + 1);
                    }

                    int result = isSub ? (left - right) : (left + right);
                    if (!usedResults.Contains(result))
                    {
                        chosenLeft = left;
                        chosenRight = right;
                        usedResults.Add(result);
                        foundUnique = true;
                        break;
                    }
                }

                if (!foundUnique)
                {
                    if (isSub && max > min)
                    {
                        chosenLeft = Random.Range(min + 1, max + 1);
                        chosenRight = Random.Range(min, chosenLeft);
                    }
                    else
                    {
                        chosenLeft = Random.Range(min, max + 1);
                        chosenRight = Random.Range(min, max + 1);
                    }
                }

                pairs.Add((chosenLeft, chosenRight));
            }

            return pairs;
        }

        private GameObject[] GetActiveThemePrefabs()
        {
            if (themes == null) return null;
            foreach (var theme in themes)
            {
                if (theme != null && theme.isEnabled && theme.prefabs != null && theme.prefabs.Length > 0)
                {
                    return theme.prefabs;
                }
            }
            return null;
        }

        private void UpdateScrollLocking()
        {
            UpdateScrollLockingInternal();
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(UpdateScrollLockingRoutine());
            }
        }

        private System.Collections.IEnumerator UpdateScrollLockingRoutine()
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            UpdateScrollLockingInternal();
        }

        private void UpdateScrollLockingInternal()
        {
            UpdateScrollLockForContainer(slotsContainer);
            UpdateScrollLockForContainer(answersContainer);
        }


        private void UpdateScrollLockForContainer(Transform container)
        {
            if (container == null) return;

            var scrollRect = container.GetComponentInParent<ScrollRect>();
            if (scrollRect == null) return;

            var contentRt = container as RectTransform;
            var viewportRt = scrollRect.viewport;
            if (viewportRt == null)
            {
                viewportRt = scrollRect.GetComponent<RectTransform>();
            }

            if (contentRt != null && viewportRt != null)
            {
                // Force-rebuild all nested child layouts recursively first, ensuring ContentSizeFitter / LayoutGroup
                // components have fully computed their actual size before the parent contentRt layout is rebuilt.
                RebuildLayoutsRecursive(contentRt);

                LayoutRebuilder.ForceRebuildLayoutImmediate(viewportRt);
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);

                // Portrait answers scroll horizontally, all other lists (slots and landscape answers) scroll vertically
                bool scrollVertical = (container != answersContainer);

                if (scrollVertical)
                {
                    float contentHeight = Mathf.Max(contentRt.rect.height, UnityEngine.UI.LayoutUtility.GetPreferredHeight(contentRt));
                    bool canScroll = (contentHeight > viewportRt.rect.height);
                    scrollRect.vertical = canScroll;
                    scrollRect.horizontal = false;

                    // Auto-resolve vertical scrollbar if placed in Scroll View
                    if (scrollRect.verticalScrollbar == null)
                    {
                        scrollRect.verticalScrollbar = scrollRect.GetComponentInChildren<Scrollbar>(true);
                    }

                    if (scrollRect.verticalScrollbar != null)
                    {
                        scrollRect.verticalScrollbar.onValueChanged.RemoveAllListeners();
                        scrollRect.verticalScrollbar.onValueChanged.AddListener((v) =>
                        {
                            scrollRect.verticalNormalizedPosition = v;
                        });
                        scrollRect.verticalScrollbar.gameObject.SetActive(canScroll);
                    }
                }
                else
                {
                    float contentWidth = Mathf.Max(contentRt.rect.width, UnityEngine.UI.LayoutUtility.GetPreferredWidth(contentRt));
                    bool canScroll = (contentWidth > viewportRt.rect.width);
                    scrollRect.horizontal = canScroll;
                    scrollRect.vertical = false;

                    // Auto-resolve horizontal scrollbar if placed in Scroll View
                    if (scrollRect.horizontalScrollbar == null)
                    {
                        scrollRect.horizontalScrollbar = scrollRect.GetComponentInChildren<Scrollbar>(true);
                    }

                    if (scrollRect.horizontalScrollbar != null)
                    {
                        scrollRect.horizontalScrollbar.onValueChanged.RemoveAllListeners();
                        scrollRect.horizontalScrollbar.onValueChanged.AddListener((v) =>
                        {
                            scrollRect.horizontalNormalizedPosition = v;
                        });
                        scrollRect.horizontalScrollbar.gameObject.SetActive(canScroll);
                    }
                }
            }
        }

        private void RebuildLayoutsRecursive(Transform t)
        {
            if (t == null) return;
            for (int i = 0; i < t.childCount; i++)
            {
                var child = t.GetChild(i);
                if (child != null)
                {
                    RebuildLayoutsRecursive(child);
                    var childRt = child as RectTransform;
                    if (childRt != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(childRt);
                    }
                }
            }
        }

        public bool IsRoundCompleted()
        {
            if (_slots == null || _slots.Count == 0) return false;
            return _answeredCount >= _slots.Count;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
