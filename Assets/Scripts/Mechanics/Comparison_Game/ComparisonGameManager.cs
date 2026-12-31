using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Mechanics.Counting;
using KidGame.Interface;

namespace KidGame.Mechanics.Comparison
{
    public class ComparisonGameManager : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private GameObject numbersOnlySlotPrefab;
        [SerializeField] private GameObject numberBoxPrefab;
        [SerializeField] private GameObject plusSymbolPrefab;
        [SerializeField] private GameObject comparisonDropZonePrefab;
        [SerializeField] private GameObject answerCardPrefab;

        [Header("Containers")]
        [SerializeField] private Transform slotsContainer;
        [SerializeField] private Transform answersContainer;

        [Header("Shared UI")]
        [SerializeField] private Button nextButton;

        [Header("Config")]
        [SerializeField] private int slotCount = 3;
        [SerializeField] private int minVal = 1;
        [SerializeField] private int maxVal = 10;
        [SerializeField] private bool mixAdditionEquations = true;

        [Header("Object Mode Config")]
        [SerializeField] private bool numbersOnlyMode = false;
        [SerializeField] private GameObject[] objectCategoryPrefabs;
        [Tooltip("Single template prefab used when a theme uses a Sprites array instead of individual Prefabs.")]
        [SerializeField] private GameObject defaultObjectTemplatePrefab;
        [SerializeField] private List<ObjectCategoryTheme> themes;

        [Header("Tray Colors")]
        [SerializeField] private Color lessThanColor = new Color(0.20f, 0.60f, 0.86f);   // blue
        [SerializeField] private Color equalToColor = new Color(0.15f, 0.68f, 0.38f);    // green
        [SerializeField] private Color greaterThanColor = new Color(0.95f, 0.61f, 0.07f); // orange

        private static readonly Color[] Palette =
        {
            new Color(0.91f, 0.30f, 0.24f),   // Red
            new Color(0.20f, 0.60f, 0.86f),   // Blue
            new Color(0.95f, 0.61f, 0.07f),   // Orange
            new Color(0.15f, 0.68f, 0.38f),   // Green
            new Color(0.61f, 0.35f, 0.71f),   // Purple
            new Color(0.10f, 0.74f, 0.61f),   // Teal
            new Color(0.90f, 0.49f, 0.13f),   // Pumpkin
            new Color(0.17f, 0.24f, 0.31f),   // Wet Asphalt
            new Color(0.52f, 0.73f, 0.40f),   // Light Green
            new Color(0.82f, 0.40f, 0.82f),   // Pinky Purple
            new Color(0.92f, 0.30f, 0.50f),   // Rose
            new Color(0.35f, 0.70f, 0.90f)    // Sky Blue
        };

        private readonly List<ComparisonSlot> _slots = new List<ComparisonSlot>();
        private readonly List<ComparisonCard> _cards = new List<ComparisonCard>();
        private List<Color> _shuffledColors = new List<Color>();
        private int _answeredCount;

        public bool NumbersOnlyMode => numbersOnlyMode;
        public GameObject LeftObjectPrefab { get; private set; }
        public GameObject RightObjectPrefab { get; private set; }
        public Button NextButton => nextButton;


        public void Configure(int slotCount, int minVal, int maxVal, bool mixAdditionEquations, bool numbersOnlyMode, string activeThemeName)
        {
            this.slotCount = slotCount;
            this.minVal = minVal;
            this.maxVal = maxVal;
            this.mixAdditionEquations = mixAdditionEquations;
            this.numbersOnlyMode = numbersOnlyMode;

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

        private void OnEnable()
        {
            ConfigureNextButton(nextButton);

            ConfigureSlotsContainer(slotsContainer);
            SetNextButtonInteractable(false);

            if (KidGame.Interface.GameFlowManager.Instance == null)
            {
                if (nextButton != null) nextButton.onClick.AddListener(GenerateRound);
            }

            GenerateRound();
        }

        private void ConfigureSlotsContainer(Transform container)
        {
            if (container == null) return;
            var vlg = container.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 25f;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = false;
                vlg.childForceExpandHeight = false;
            }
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



        public void OnSlotAnswered()
        {
            _answeredCount++;
            if (_answeredCount >= _slots.Count)
            {
                SetNextButtonInteractable(true);
            }
            GameFlowManager.Instance?.NotifyRoundStateChanged();
        }

        public Color GetColorForIndex(int idx)
        {
            if (_shuffledColors == null || _shuffledColors.Count == 0)
            {
                return Palette[idx % Palette.Length];
            }
            return _shuffledColors[idx % _shuffledColors.Count];
        }

        public void GenerateRound()
        {
            // Validate required fields
            if ((numbersOnlyMode && numbersOnlySlotPrefab == null) ||
                (!numbersOnlyMode && slotPrefab == null) ||
                numberBoxPrefab == null || plusSymbolPrefab == null ||
                comparisonDropZonePrefab == null || answerCardPrefab == null)
            {
                Debug.LogError("[ComparisonGame] One or more required prefabs are not assigned in the Inspector.");
                return;
            }

            if (slotsContainer == null || answersContainer == null)
            {
                Debug.LogError("[ComparisonGame] Active slot or active answers container is not assigned.");
                return;
            }

            // Select active theme items (supports 1 template prefab + sprites[] or legacy prefabs[])
            List<ThemeObjectItem> itemPool = new List<ThemeObjectItem>();
            if (!numbersOnlyMode)
            {
                itemPool = ObjectCategoryThemeUtility.ResolveItems(themes, objectCategoryPrefabs, defaultObjectTemplatePrefab);

                if (itemPool.Count == 0)
                {
                    Debug.LogError("[ComparisonGame] No object prefabs or sprites assigned for Object Mode.");
                    return;
                }

                Shuffle(itemPool);

                // Set default properties for fallback/compatibility
                LeftObjectPrefab = itemPool[0].prefab;
                RightObjectPrefab = itemPool[itemPool.Count > 1 ? 1 : 0].prefab;
            }
            int poolIndex = 0;

            ClearPrevious();
            _answeredCount = 0;
            SetNextButtonInteractable(false);

            // Prepare shuffled colors for operand boxes
            _shuffledColors = new List<Color>(Palette);
            Shuffle(_shuffledColors);

            // Generate Slot Rows
            HashSet<string> generatedKeys = new HashSet<string>();
            int maxTries = 200;

            for (int i = 0; i < slotCount; i++)
            {
                List<int> left = null;
                List<int> right = null;
                string key = "";
                int tries = 0;

                do
                {
                    GenerateComparisonPair(out left, out right);
                    key = string.Join("+", left) + "_" + string.Join("+", right);
                    tries++;
                } while (generatedKeys.Contains(key) && tries < maxTries);

                generatedKeys.Add(key);

                ThemeObjectItem leftItem = default;
                ThemeObjectItem rightItem = default;

                if (!numbersOnlyMode && itemPool.Count > 0)
                {
                    if (itemPool.Count == 1)
                    {
                        leftItem = itemPool[0];
                        rightItem = itemPool[0];
                    }
                    else
                    {
                        if (poolIndex >= itemPool.Count - 1)
                        {
                            Shuffle(itemPool);
                            poolIndex = 0;
                        }

                        leftItem = itemPool[poolIndex++];
                        rightItem = itemPool[poolIndex++];

                        if (leftItem.prefab == rightItem.prefab && leftItem.spriteOverride == rightItem.spriteOverride)
                        {
                            int nextIdx = poolIndex % itemPool.Count;
                            rightItem = itemPool[nextIdx];
                        }
                    }
                }

                var slotPrefabToUse = numbersOnlyMode ? numbersOnlySlotPrefab : slotPrefab;
                var slotGo = Instantiate(slotPrefabToUse, slotsContainer);
                var slot = slotGo.GetComponent<ComparisonSlot>();
                if (slot == null) slot = slotGo.AddComponent<ComparisonSlot>();

                slot.Setup(left, right, this, numberBoxPrefab, plusSymbolPrefab, comparisonDropZonePrefab, leftItem.prefab, rightItem.prefab, leftItem.spriteOverride, rightItem.spriteOverride);
                _slots.Add(slot);
            }

            // Spawn the three permanent options in the tray
            SpawnAnswerCard(ComparisonSign.LessThan, lessThanColor);
            SpawnAnswerCard(ComparisonSign.EqualTo, equalToColor);
            SpawnAnswerCard(ComparisonSign.GreaterThan, greaterThanColor);

            // Rebuild layouts
            var rtSlots = slotsContainer.GetComponent<RectTransform>();
            if (rtSlots != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rtSlots);

            var rtAnswers = answersContainer.GetComponent<RectTransform>();
            if (rtAnswers != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rtAnswers);

            UpdateScrollLocking();
        }

        private void SpawnAnswerCard(ComparisonSign sign, Color color)
        {
            var cardGo = Instantiate(answerCardPrefab, answersContainer);
            var card = cardGo.GetComponent<ComparisonCard>();
            if (card == null) card = cardGo.AddComponent<ComparisonCard>();

            card.Setup(sign, color, isClone: false);
            _cards.Add(card);
        }

        private void GenerateComparisonPair(out List<int> leftNumbers, out List<int> rightNumbers)
        {
            leftNumbers = new List<int>();
            rightNumbers = new List<int>();

            bool useAdditionLeft = false;
            bool useAdditionRight = false;

            if (mixAdditionEquations && numbersOnlyMode)
            {
                int mode = Random.Range(0, 4);
                if (mode == 0) useAdditionLeft = true;
                else if (mode == 1) useAdditionRight = true;
                else if (mode == 2) { useAdditionLeft = true; useAdditionRight = true; }
            }

            // Decide relationship type: LessThan (0), EqualTo (1), GreaterThan (2) with equal probability
            int relation = Random.Range(0, 3);

            if (relation == 1) // Force EqualTo
            {
                int minSum = minVal;
                int maxSum = maxVal;

                if (useAdditionLeft && useAdditionRight)
                {
                    minSum = minVal * 2;
                    maxSum = maxVal * 2;
                }
                else if (useAdditionLeft || useAdditionRight)
                {
                    minSum = minVal * 2;
                    maxSum = maxVal;
                }

                // Safeguard against invalid ranges where addition cannot be split within a single value constraint
                if (minSum > maxSum)
                {
                    minSum = minVal;
                    maxSum = maxVal;
                    useAdditionLeft = false;
                    useAdditionRight = false;
                }

                int targetSum = Random.Range(minSum, maxSum + 1);

                // Populate left
                if (useAdditionLeft)
                {
                    int maxA = Mathf.Max(minVal, targetSum - minVal);
                    int a = (maxA > minVal) ? Random.Range(minVal, maxA + 1) : minVal;
                    int b = Mathf.Max(1, targetSum - a);
                    leftNumbers.Add(a);
                    leftNumbers.Add(b);
                }
                else
                {
                    leftNumbers.Add(targetSum);
                }

                // Populate right
                if (useAdditionRight)
                {
                    int maxC = Mathf.Max(minVal, targetSum - minVal);
                    int c = (maxC > minVal) ? Random.Range(minVal, maxC + 1) : minVal;
                    int d = Mathf.Max(1, targetSum - c);
                    rightNumbers.Add(c);
                    rightNumbers.Add(d);
                }
                else
                {
                    rightNumbers.Add(targetSum);
                }
            }
            else // Generate LessThan (0) or GreaterThan (2)
            {
                int tries = 0;
                do
                {
                    leftNumbers.Clear();
                    rightNumbers.Clear();

                    if (useAdditionLeft)
                    {
                        leftNumbers.Add(Random.Range(minVal, maxVal + 1));
                        leftNumbers.Add(Random.Range(minVal, maxVal + 1));
                    }
                    else
                    {
                        leftNumbers.Add(Random.Range(minVal, maxVal + 1));
                    }

                    if (useAdditionRight)
                    {
                        rightNumbers.Add(Random.Range(minVal, maxVal + 1));
                        rightNumbers.Add(Random.Range(minVal, maxVal + 1));
                    }
                    else
                    {
                        rightNumbers.Add(Random.Range(minVal, maxVal + 1));
                    }

                    int leftSum = GetSum(leftNumbers);
                    int rightSum = GetSum(rightNumbers);

                    if (relation == 0 && leftSum < rightSum) break;
                    if (relation == 2 && leftSum > rightSum) break;

                    tries++;
                } while (tries < 100);

                // Fallback guarantee if tries exhausted
                int lSum = GetSum(leftNumbers);
                int rSum = GetSum(rightNumbers);
                if (relation == 0 && lSum >= rSum)
                {
                    rightNumbers[rightNumbers.Count - 1] += (lSum - rSum + 1);
                }
                else if (relation == 2 && lSum <= rSum)
                {
                    leftNumbers[leftNumbers.Count - 1] += (rSum - lSum + 1);
                }
            }
        }

        private int GetSum(List<int> list)
        {
            int sum = 0;
            foreach (int n in list) sum += n;
            return sum;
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

        private void ClearTrayChildren(Transform tray)
        {
            if (tray == null) return;
            foreach (Transform child in tray)
            {
                Destroy(child.gameObject);
            }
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
