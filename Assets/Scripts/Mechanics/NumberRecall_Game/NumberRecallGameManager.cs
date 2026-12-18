using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Mechanics.Counting;

namespace KidGame.Mechanics.NumberRecall
{
    public class NumberRecallGameManager : MonoBehaviour
    {
        // ── Inspector ────────────────────────────────────────────────────────

        [Header("Prefabs")]
        [Tooltip("The NumberRecallSlot sequence container prefab.")]
        [SerializeField] private GameObject slotPrefab;
        [Tooltip("The AnswerCard draggable card prefab.")]
        [SerializeField] private GameObject answerCardPrefab;

        [Header("Containers")]
        [SerializeField] private Transform slotsContainer;
        [Tooltip("Separate container transform configured specifically for Premade Recall Slots (Optional). If null, uses slotsContainer.")]
        [SerializeField] private Transform premadeSlotsContainer;
        [SerializeField] private Transform answersContainer;

        [Header("Shared")]
        [SerializeField] private Button nextButton;

        [Header("Sequence Config")]
        [Tooltip("Number of slots (sequences) to spawn per round.")]
        [SerializeField] private int slotCount = 4;
        [Tooltip("Minimum number of items in the sequence.")]
        [SerializeField] private int minSequenceLength = 5;
        [Tooltip("Maximum number of items in the sequence.")]
        [SerializeField] private int maxSequenceLength = 10;
        [Tooltip("The minimum starting number of the sequence.")]
        [SerializeField] private int minStartValue = 1;
        [Tooltip("The maximum starting number of the sequence.")]
        [SerializeField] private int maxStartValue = 20;
        [Tooltip("The step difference between consecutive numbers in the sequence.")]
        [SerializeField] private int step = 1;
        [Tooltip("If true, sequences count backwards instead of forwards.")]
        [SerializeField] private bool countBackwards;

        [Header("Interval Config")]
        [Tooltip("Minimum consecutive revealed numbers.")]
        [SerializeField] private int minConsecutiveRevealed = 1;
        [Tooltip("Maximum consecutive revealed numbers.")]
        [SerializeField] private int maxConsecutiveRevealed = 2;
        [Tooltip("Minimum consecutive hidden answers.")]
        [SerializeField] private int minConsecutiveHidden = 1;
        [Tooltip("Maximum consecutive hidden answers.")]
        [SerializeField] private int maxConsecutiveHidden = 2;

        [Header("Learning Mode Config")]
        [Tooltip("If true, hints are displayed in empty answer slots (Learning Mode). If false, slots are empty (Normal Mode).")]
        [SerializeField] private bool isLearningMode = true;
        [SerializeField] private bool colorizeTextInsteadOfBox = false;
        [SerializeField] private bool scaleDownCardOnDrag = false;

        [Header("Sequence Fill Mode Config")]
        [Tooltip("If true, only 1 container grid spawns spanning minStartValue (Slot 1) to maxStartValue (Slot X), with all middle numbers missing.")]
        [SerializeField] private bool isSequenceFillMode = false;

        [Header("Premade Level Config")]
        [Tooltip("Optional premade recall slot prefab. If assigned, spawns this pre-designed layout instead of procedural generation.")]
        [SerializeField] private GameObject premadeSlotPrefab;
        [SerializeField] private KidGame.Interface.PremadeSlotData premadeSlotData;

        public GameObject PremadeSlotPrefab { get => premadeSlotPrefab; set => premadeSlotPrefab = value; }
        public KidGame.Interface.PremadeSlotData PremadeSlotData { get => premadeSlotData; set => premadeSlotData = value; }
        public bool ColorizeTextInsteadOfBox { get => colorizeTextInsteadOfBox; set => colorizeTextInsteadOfBox = value; }
        public bool ScaleDownCardOnDrag { get => scaleDownCardOnDrag; set => scaleDownCardOnDrag = value; }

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

        private readonly List<NumberRecallSlot> _slots = new List<NumberRecallSlot>();
        private readonly List<AnswerCard>       _cards = new List<AnswerCard>();
        private int _answeredCount;

        // ── Orientation ───────────────────────────────────────────────────────

        public Button NextButton => nextButton;

        public void Configure(int slotCount, int minSequenceLength, int maxSequenceLength, int minStartValue, int maxStartValue, int step, bool countBackwards, int minConsecutiveRevealed, int maxConsecutiveRevealed, int minConsecutiveHidden, int maxConsecutiveHidden, bool isLearningMode = true, bool isSequenceFillMode = false, GameObject premadeSlotPrefab = null, KidGame.Interface.PremadeSlotData premadeSlotData = null, bool colorizeTextInsteadOfBox = false, bool scaleDownCardOnDrag = false)
        {
            this.slotCount = slotCount;
            this.minSequenceLength = minSequenceLength;
            this.maxSequenceLength = maxSequenceLength;
            this.minStartValue = minStartValue;
            this.maxStartValue = maxStartValue;
            this.step = step;
            this.countBackwards = countBackwards;
            this.minConsecutiveRevealed = minConsecutiveRevealed;
            this.maxConsecutiveRevealed = maxConsecutiveRevealed;
            this.minConsecutiveHidden = minConsecutiveHidden;
            this.maxConsecutiveHidden = maxConsecutiveHidden;
            this.isLearningMode = isLearningMode;
            this.isSequenceFillMode = isSequenceFillMode;
            this.premadeSlotPrefab = premadeSlotPrefab;
            this.premadeSlotData = premadeSlotData;
            this.colorizeTextInsteadOfBox = colorizeTextInsteadOfBox;
            this.scaleDownCardOnDrag = scaleDownCardOnDrag;

            _slots.Clear();
            _cards.Clear();
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────

        private void OnEnable()
        {
            // Configure slots containers to not force expand height and control children height
            ConfigureContainerLayout(slotsContainer);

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

        private void ConfigureContainerLayout(Transform container)
        {
            if (container == null) return;
            var vg = container.GetComponent<VerticalLayoutGroup>();
            if (vg != null)
            {
                vg.childForceExpandHeight = false;
                vg.childControlHeight = true;
            }
        }

        // ── Round Generation ──────────────────────────────────────────────────

        public void GenerateRound()
        {
            // ── Validate Inspector References ────────────────────────────────
            if (slotPrefab == null)
            {
                Debug.LogError("[NumberRecall] Slot Prefab is not assigned in the Inspector.");
                return;
            }
            if (answerCardPrefab == null)
            {
                Debug.LogError("[NumberRecall] Answer Card Prefab is not assigned in the Inspector.");
                return;
            }
            if (slotsContainer == null || answersContainer == null)
            {
                Debug.LogError("[NumberRecall] Slots or Answers container is not assigned.");
                return;
            }
            // ─────────────────────────────────────────────────────────────────

            ClearPrevious();
            _answeredCount = 0;
            SetNextButtonInteractable(false);

            bool isPremade = (premadeSlotPrefab != null || premadeSlotData != null);

            Transform activeSlotsContainer = (isPremade && premadeSlotsContainer != null) 
                ? premadeSlotsContainer 
                : slotsContainer;

            if (premadeSlotsContainer != null && premadeSlotsContainer != slotsContainer)
            {
                premadeSlotsContainer.gameObject.SetActive(isPremade);
                slotsContainer.gameObject.SetActive(!isPremade);
            }

            var trayValues = new List<int>();

            if (isPremade)
            {
                // Premade Slot Mode: Spawn pre-designed level layout prefab or template from ScriptableObject
                GameObject targetPrefab = premadeSlotPrefab;
                if (targetPrefab == null && premadeSlotData != null)
                {
                    targetPrefab = premadeSlotData.templatePrefab;
                }

                if (targetPrefab == null)
                {
                    targetPrefab = Resources.Load<GameObject>("PremadeTemplate");
                }

#if UNITY_EDITOR
                if (targetPrefab == null)
                {
                    targetPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Levels/Age3To5/Levels Object/SharedLevels/1 - 20.prefab");
                }
#endif

                if (targetPrefab == null)
                {
                    Debug.LogError("[NumberRecallGameManager] No premade slot prefab or template assigned!");
                    return;
                }

                var slotGo = Instantiate(targetPrefab, activeSlotsContainer);
                var premadeSlot = slotGo.GetComponent<PremadeRecallSlot>();
                if (premadeSlot == null) premadeSlot = slotGo.AddComponent<PremadeRecallSlot>();

                if (premadeSlotData != null) premadeSlot.ApplySlotData(premadeSlotData);
                premadeSlot.colorizeTextInsteadOfBox = colorizeTextInsteadOfBox;
                trayValues = premadeSlot.Setup(OnSequenceCompleted, isLearningMode);
            }
            else if (isSequenceFillMode)
            {
                // Sequence Fill Mode: 1 container grid, Slot 1 = minStartValue (revealed), Slot X = maxStartValue (revealed), middle slots = missing hidden
                int effectiveStep = step <= 0 ? 1 : step;
                int actualStep = countBackwards ? -effectiveStep : effectiveStep;

                int startValue = countBackwards ? Mathf.Max(minStartValue, maxStartValue) : Mathf.Min(minStartValue, maxStartValue);
                int endValue = countBackwards ? Mathf.Min(minStartValue, maxStartValue) : Mathf.Max(minStartValue, maxStartValue);

                int sequenceLength = (Mathf.Abs(endValue - startValue) / effectiveStep) + 1;
                sequenceLength = Mathf.Max(3, sequenceLength);

                var hiddenIndices = new List<int>();
                // Hide all middle indices from 1 to sequenceLength - 2
                for (int i = 1; i < sequenceLength - 1; i++)
                {
                    hiddenIndices.Add(i);
                }

                var slotGo = Instantiate(slotPrefab, slotsContainer);
                var slot = slotGo.GetComponent<NumberRecallSlot>();
                if (slot == null) slot = slotGo.AddComponent<NumberRecallSlot>();

                slot.Setup(startValue, sequenceLength, actualStep, hiddenIndices, Palette, OnSequenceCompleted, isLearningMode, colorizeTextInsteadOfBox);
                _slots.Add(slot);

                // Collect missing values for answer tray (all middle numbers)
                for (int i = 1; i < sequenceLength - 1; i++)
                {
                    trayValues.Add(startValue + i * actualStep);
                }
            }
            else
            {
                // Normal Recall Mode: Spawn configured number of slots
                for (int sIdx = 0; sIdx < slotCount; sIdx++)
                {
                    // Choose a random sequence length for this slot
                    int sequenceLength = Random.Range(minSequenceLength, maxSequenceLength + 1);

                    // 1. Choose a random starting number for this sequence
                    int startValue;
                    int actualStep = countBackwards ? -step : step;
                    if (countBackwards)
                    {
                        int minStartVal = minStartValue + (sequenceLength - 1) * step;
                        int maxStartVal = Mathf.Max(minStartVal, maxStartValue);
                        startValue = Random.Range(minStartVal, maxStartVal + 1);
                    }
                    else
                    {
                        startValue = Random.Range(minStartValue, maxStartValue + 1);
                    }

                    // 2. Determine which indices to hide based on interval config
                    var hiddenIndices = new List<int>();
                    int minRev = Mathf.Max(1, minConsecutiveRevealed);
                    int maxRev = Mathf.Max(minRev, maxConsecutiveRevealed);
                    int minHid = Mathf.Max(1, minConsecutiveHidden);
                    int maxHid = Mathf.Max(minHid, maxConsecutiveHidden);

                    int currentIdx = 0;
                    bool currentlyHidden = false; // Start with revealed numbers
                    while (currentIdx < sequenceLength)
                    {
                        if (currentlyHidden)
                        {
                            int count = Random.Range(minHid, maxHid + 1);
                            for (int i = 0; i < count && currentIdx < sequenceLength; i++)
                            {
                                hiddenIndices.Add(currentIdx);
                                currentIdx++;
                            }
                            currentlyHidden = false;
                        }
                        else
                        {
                            int count = Random.Range(minRev, maxRev + 1);
                            currentIdx += count;
                            currentlyHidden = true;
                        }
                    }

                    // 3. Spawns the sequence container slot
                    var slotGo = Instantiate(slotPrefab, slotsContainer);
                    var slot = slotGo.GetComponent<NumberRecallSlot>();
                    if (slot == null) slot = slotGo.AddComponent<NumberRecallSlot>();

                    slot.Setup(startValue, sequenceLength, actualStep, hiddenIndices, Palette, OnSequenceCompleted, isLearningMode, colorizeTextInsteadOfBox);
                    _slots.Add(slot);

                    // Collect missing values for answer tray
                    for (int i = 0; i < sequenceLength; i++)
                    {
                        if (hiddenIndices.Contains(i))
                        {
                            trayValues.Add(startValue + i * actualStep);
                        }
                    }
                }
            }

            // 4. Generate answer tray cards for all gathered hidden values
            // Shuffle color palette to match count of answer cards
            var colors = new List<Color>();
            for (int i = 0; i < trayValues.Count; i++)
            {
                colors.Add(Palette[i % Palette.Length]);
            }
            Shuffle(colors);

            // Shuffles tray values so they aren't ordered in the tray
            var shuffledIndices = Enumerable.Range(0, trayValues.Count).ToList();
            Shuffle(shuffledIndices);

            for (int i = 0; i < trayValues.Count; i++)
            {
                int valIdx = shuffledIndices[i];
                var cardGo = Instantiate(answerCardPrefab, answersContainer);
                var card = cardGo.GetComponent<AnswerCard>();
                card.Setup(trayValues[valIdx], colors[i], customAcceptedScaleMultiplier: 1.1f);
                if (scaleDownCardOnDrag) card.DragScaleMultiplier = 0.5f;
                _cards.Add(card);
            }

            // Forces layout calculations immediate
            var rtSlots = slotsContainer.GetComponent<RectTransform>();
            if (rtSlots != null) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rtSlots);
            var rtAnswers = answersContainer.GetComponent<RectTransform>();
            if (rtAnswers != null) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rtAnswers);
 
            UpdateScrollLocking();
        }

        private void OnSequenceCompleted()
        {
            _answeredCount++;
            int targetCount = (premadeSlotPrefab != null || premadeSlotData != null) ? 1 : _slots.Count;
            if (_answeredCount >= targetCount)
            {
                SetNextButtonInteractable(true);
            }
            KidGame.Interface.GameFlowManager.Instance?.NotifyRoundStateChanged();
        }

        private void ClearPrevious()
        {
            ClearContainer(slotsContainer);
            if (premadeSlotsContainer != null && premadeSlotsContainer != slotsContainer)
            {
                ClearContainer(premadeSlotsContainer);
            }
            ClearContainer(answersContainer);
            ClearPreviousState();
        }

        private void ClearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        private void ClearPreviousState()
        {
            _slots.Clear();
            _cards.Clear();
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
            if (premadeSlotPrefab != null || premadeSlotData != null)
            {
                return _answeredCount >= 1;
            }
            if (_slots == null || _slots.Count == 0) return false;
            return _answeredCount >= _slots.Count;
        }

        private void Shuffle<T>(IList<T> list)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = Random.Range(0, n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
        }
    }
}
