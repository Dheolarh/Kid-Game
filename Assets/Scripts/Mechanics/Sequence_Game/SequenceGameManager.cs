using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Interface;

namespace KidGame.Mechanics.Sequence
{
    public class SequenceGameManager : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private GameObject patternItemPrefab;
        [SerializeField] private GameObject answerCardPrefab;

        [Header("Containers")]
        [SerializeField] private Transform slotsContainer;
        [SerializeField] private Transform answersContainer;

        [Header("Shared")]
        [SerializeField] private Button nextButton;

        [Header("Config")]
        [SerializeField] private int slotCount = 6;
        [SerializeField, Range(2, 6)] private int colorCount = 2;

        [Tooltip("Color palette used for ABAB patterns. Needs at least 2 distinct colors.")]
        [SerializeField] private Color[] colorPool = new Color[]
        {
            new Color(1.00f, 0.24f, 0.68f, 1f), // Hot Pink
            new Color(1.00f, 0.56f, 0.45f, 1f), // Peach / Coral
            new Color(0.20f, 0.60f, 0.96f, 1f), // Sky Blue
            new Color(0.22f, 0.80f, 0.46f, 1f), // Mint Green
            new Color(0.98f, 0.72f, 0.14f, 1f), // Golden Yellow
            new Color(0.64f, 0.36f, 0.92f, 1f), // Purple
        };

        private readonly List<SequenceSlot> _slots = new List<SequenceSlot>();
        private readonly List<SequenceAnswerCard> _cards = new List<SequenceAnswerCard>();
        private int _answeredCount;
        private bool _isConfigured;
        private bool _needsBuild;

        public Button NextButton => nextButton;

        public ScrollRect SlotsScrollRect
        {
            get
            {
                if (slotsContainer == null) return null;
                var sr = slotsContainer.GetComponentInParent<ScrollRect>();
                return (sr != null && sr.vertical) ? sr : null;
            }
        }

        private void OnEnable()
        {
            if (_needsBuild)
            {
                _needsBuild = false;
                BuildRound();
            }
        }

        private void Start()
        {
            if (!_isConfigured)
            {
                BuildRound();
            }
        }

        public void Configure(int newSlotCount, int newColorCount)
        {
            slotCount = Mathf.Max(1, newSlotCount);
            colorCount = Mathf.Clamp(newColorCount, 2, 6);
            _isConfigured = true;
            _needsBuild = true;

            if (gameObject.activeInHierarchy)
            {
                _needsBuild = false;
                BuildRound();
            }
        }

        public bool IsRoundCompleted()
        {
            return _slots.Count > 0 && _answeredCount >= _slots.Count;
        }

        private void BuildRound()
        {
            ClearContainer(slotsContainer);
            ClearContainer(answersContainer);
            _slots.Clear();
            _cards.Clear();
            _answeredCount = 0;

            if (slotPrefab == null || answerCardPrefab == null)
            {
                Debug.LogError("[SequenceGameManager] Missing slotPrefab or answerCardPrefab!");
                return;
            }

            #if UNITY_EDITOR
            if (patternItemPrefab == null)
            {
                patternItemPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Sequence Game/Color Circle.prefab");
            }
            #endif

            if (slotsContainer == null || answersContainer == null)
            {
                Debug.LogError("[SequenceGameManager] Missing slotsContainer or answersContainer!");
                return;
            }

            if (colorPool == null || colorPool.Length < 2)
            {
                Debug.LogError("[SequenceGameManager] Color Pool needs at least 2 colors!");
                return;
            }

            // 1. Build a shuffled deck from the full colorPool so rows don't repeat colors until all are used
            var colorDeck = new List<int>();
            var usedColorIndices = new HashSet<int>();
            var trayColorIndices = new List<int>();
            int lastIdxA = -1;
            int lastIdxB = -1;

            // 2. Spawn ABAB pattern rows
            for (int s = 0; s < slotCount; s++)
            {
                if (colorDeck.Count < 2)
                {
                    // Refill deck with all colors in colorPool, shuffled
                    colorDeck.Clear();
                    for (int c = 0; c < colorPool.Length; c++) colorDeck.Add(c);
                    Shuffle(colorDeck);

                    // Avoid repeating the exact same pair as the previous row if possible
                    if (colorPool.Length >= 3 && (colorDeck[0] == lastIdxA || colorDeck[0] == lastIdxB))
                    {
                        int swapIdx = colorDeck.FindIndex(c => c != lastIdxA && c != lastIdxB);
                        if (swapIdx > 0) (colorDeck[0], colorDeck[swapIdx]) = (colorDeck[swapIdx], colorDeck[0]);
                    }
                }

                int idxA = colorDeck[0];
                colorDeck.RemoveAt(0);

                // Ensure idxB != idxA
                int bPos = colorDeck.FindIndex(c => c != idxA);
                if (bPos < 0)
                {
                    for (int c = 0; c < colorPool.Length; c++)
                    {
                        if (c != idxA) colorDeck.Add(c);
                    }
                    Shuffle(colorDeck);
                    bPos = 0;
                }

                int idxB = colorDeck[bPos];
                colorDeck.RemoveAt(bPos);

                lastIdxA = idxA;
                lastIdxB = idxB;

                if (usedColorIndices.Add(idxA)) trayColorIndices.Add(idxA);
                if (usedColorIndices.Add(idxB)) trayColorIndices.Add(idxB);

                Color colA = colorPool[idxA];
                Color colB = colorPool[idxB];

                // 4-item ABAB sequence: A, B, A, B -> next item is A
                Color[] seqColors = new Color[] { colA, colB, colA, colB };

                GameObject slotGo = Instantiate(slotPrefab, slotsContainer);
                slotGo.transform.localScale = Vector3.one;

                SequenceSlot slot = slotGo.GetComponent<SequenceSlot>();
                if (slot == null) slot = slotGo.AddComponent<SequenceSlot>();

                slot.Setup(seqColors, idxA, colA, patternItemPrefab, OnSlotAnswered);
                _slots.Add(slot);
            }

            // 3. Spawn exactly ONE reusable answer card per color used in this round (shuffled)
            Shuffle(trayColorIndices);
            foreach (int colorIdx in trayColorIndices)
            {
                GameObject cardGo = Instantiate(answerCardPrefab, answersContainer);
                cardGo.transform.localScale = Vector3.one;

                SequenceAnswerCard card = cardGo.GetComponent<SequenceAnswerCard>();
                if (card == null) card = cardGo.AddComponent<SequenceAnswerCard>();

                card.Setup(colorIdx, colorPool[colorIdx]);
                _cards.Add(card);
            }
        }

        private void OnSlotAnswered()
        {
            _answeredCount++;
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.NotifyRoundStateChanged();
            }
        }

        private static void ClearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);
                child.SetParent(null);
                Destroy(child.gameObject);
            }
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
