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
        [SerializeField] private bool numberMode = false;
        [SerializeField] private bool numberRepeatMode = false;
        [SerializeField] private int slotCount = 6;
        [SerializeField, Range(2, 6)] private int colorCount = 2;

        [Header("Number Sequence Config")]
        [SerializeField] private int minStartNumber = 1;
        [SerializeField] private int maxStartNumber = 20;
        [SerializeField] private int minStep = 1;
        [SerializeField] private int maxStep = 5;
        [SerializeField] private bool allowBackwards = false;

        [Tooltip("Color palette used for patterns. Needs at least 2 distinct colors.")]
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

        public void Configure(
            int newSlotCount,
            int newColorCount,
            bool isNumberMode = false,
            int newMinStart = 1,
            int newMaxStart = 20,
            int newMinStep = 1,
            int newMaxStep = 5,
            bool newAllowBackwards = false,
            bool isNumberRepeatMode = false)
        {
            slotCount = Mathf.Max(1, newSlotCount);
            colorCount = Mathf.Clamp(newColorCount, 2, 6);
            numberMode = isNumberMode;
            numberRepeatMode = isNumberRepeatMode;
            minStartNumber = newMinStart;
            maxStartNumber = Mathf.Max(minStartNumber, newMaxStart);
            minStep = Mathf.Max(1, newMinStep);
            maxStep = Mathf.Max(minStep, newMaxStep);
            allowBackwards = newAllowBackwards;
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

            if (numberMode)
            {
                BuildNumberRound();
            }
            else
            {
                BuildColorRound();
            }
        }

        private void BuildNumberRound()
        {
            var usedAnswers = new HashSet<int>();
            var answerValues = new List<int>(slotCount);
            var numberColorMap = new Dictionary<int, Color>();

            var colorOrder = new List<int>();
            for (int c = 0; c < colorPool.Length; c++) colorOrder.Add(c);
            Shuffle(colorOrder);
            int nextColorIdx = 0;

            Color GetColorForNumber(int num)
            {
                if (!numberColorMap.TryGetValue(num, out Color col))
                {
                    col = colorPool[colorOrder[nextColorIdx % colorOrder.Count]];
                    nextColorIdx++;
                    numberColorMap[num] = col;
                }
                return col;
            }

            for (int s = 0; s < slotCount; s++)
            {
                int[] seqNumbers;
                int expected;

                if (numberRepeatMode)
                {
                    int numA = minStartNumber;
                    int numB = minStartNumber;
                    int tries = 200;
                    while (tries-- > 0)
                    {
                        numA = Random.Range(minStartNumber, maxStartNumber + 1);
                        numB = Random.Range(minStartNumber, maxStartNumber + 1);
                        if (maxStartNumber > minStartNumber && numB == numA) continue;
                        if (!usedAnswers.Contains(numA))
                        {
                            usedAnswers.Add(numA);
                            break;
                        }
                    }
                    if (maxStartNumber > minStartNumber && numB == numA)
                    {
                        numB = (numA < maxStartNumber) ? numA + 1 : numA - 1;
                    }

                    seqNumbers = new int[] { numA, numB, numA, numB };
                    expected = numA;
                }
                else
                {
                    int start = minStartNumber;
                    int step = minStep;
                    bool backwards = false;
                    expected = start + 4 * step;

                    int tries = 200;
                    while (tries-- > 0)
                    {
                        step = Random.Range(minStep, maxStep + 1);
                        backwards = allowBackwards && Random.value < 0.5f;

                        if (backwards)
                        {
                            int minAllowedStart = Mathf.Max(minStartNumber, 4 * step);
                            if (minAllowedStart > maxStartNumber)
                            {
                                backwards = false;
                                start = Random.Range(minStartNumber, maxStartNumber + 1);
                            }
                            else
                            {
                                start = Random.Range(minAllowedStart, maxStartNumber + 1);
                            }
                        }
                        else
                        {
                            start = Random.Range(minStartNumber, maxStartNumber + 1);
                        }

                        int delta = backwards ? -step : step;
                        expected = start + 4 * delta;
                        if (expected >= 0 && !usedAnswers.Contains(expected))
                        {
                            usedAnswers.Add(expected);
                            break;
                        }
                    }

                    int d = backwards ? -step : step;
                    seqNumbers = new int[] { start, start + d, start + 2 * d, start + 3 * d };
                }

                Color[] seqColors = new Color[seqNumbers.Length];
                for (int k = 0; k < seqNumbers.Length; k++)
                {
                    seqColors[k] = GetColorForNumber(seqNumbers[k]);
                }
                Color expectedColor = GetColorForNumber(expected);

                GameObject slotGo = Instantiate(slotPrefab, slotsContainer);
                slotGo.transform.localScale = Vector3.one;

                SequenceSlot slot = slotGo.GetComponent<SequenceSlot>();
                if (slot == null) slot = slotGo.AddComponent<SequenceSlot>();

                slot.SetupNumber(seqNumbers, seqColors, expected, expectedColor, patternItemPrefab, OnSlotAnswered);
                _slots.Add(slot);
                answerValues.Add(expected);
            }

            Shuffle(answerValues);
            foreach (int val in answerValues)
            {
                GameObject cardGo = Instantiate(answerCardPrefab, answersContainer);
                cardGo.transform.localScale = Vector3.one;

                SequenceAnswerCard card = cardGo.GetComponent<SequenceAnswerCard>();
                if (card == null) card = cardGo.AddComponent<SequenceAnswerCard>();

                card.SetupNumber(val);
                _cards.Add(card);
            }
        }

        private void BuildColorRound()
        {
            var colorDeck = new List<int>();
            var answerUseCounts = new Dictionary<int, int>();
            var trayColorIndices = new List<int>();
            int lastIdxA = -1;
            int lastIdxB = -1;

            for (int s = 0; s < slotCount; s++)
            {
                if (colorDeck.Count < 2)
                {
                    colorDeck.Clear();
                    for (int c = 0; c < colorPool.Length; c++) colorDeck.Add(c);
                    Shuffle(colorDeck);

                    if (colorPool.Length >= 3 && (colorDeck[0] == lastIdxA || colorDeck[0] == lastIdxB))
                    {
                        int swapIdx = colorDeck.FindIndex(c => c != lastIdxA && c != lastIdxB);
                        if (swapIdx > 0) (colorDeck[0], colorDeck[swapIdx]) = (colorDeck[swapIdx], colorDeck[0]);
                    }
                }

                int idxA = colorDeck[0];
                colorDeck.RemoveAt(0);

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

                if (!answerUseCounts.ContainsKey(idxA))
                {
                    answerUseCounts[idxA] = 0;
                    trayColorIndices.Add(idxA);
                }
                answerUseCounts[idxA]++;

                Color colA = colorPool[idxA];
                Color colB = colorPool[idxB];

                Color[] seqColors = new Color[] { colA, colB, colA, colB };

                GameObject slotGo = Instantiate(slotPrefab, slotsContainer);
                slotGo.transform.localScale = Vector3.one;

                SequenceSlot slot = slotGo.GetComponent<SequenceSlot>();
                if (slot == null) slot = slotGo.AddComponent<SequenceSlot>();

                slot.Setup(seqColors, idxA, colA, patternItemPrefab, OnSlotAnswered);
                _slots.Add(slot);
            }

            Shuffle(trayColorIndices);
            foreach (int colorIdx in trayColorIndices)
            {
                GameObject cardGo = Instantiate(answerCardPrefab, answersContainer);
                cardGo.transform.localScale = Vector3.one;

                SequenceAnswerCard card = cardGo.GetComponent<SequenceAnswerCard>();
                if (card == null) card = cardGo.AddComponent<SequenceAnswerCard>();

                card.Setup(colorIdx, colorPool[colorIdx], answerUseCounts[colorIdx]);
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
