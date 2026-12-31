using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Interface;
using KidGame.Mechanics.Counting;

namespace KidGame.Mechanics.HowMany
{
    [System.Serializable]
    public class HowManySpriteTheme
    {
        public string themeName;
        public Sprite[] sprites;
    }

    public class HowManyGameManager : MonoBehaviour
    {
        [Header("Prefabs")]
        [Tooltip("Single template prefab (with an Image component) used to spawn each object.")]
        [SerializeField] private GameObject objectPrefab;
        [Tooltip("Sprites to spawn inside Object Prefab (e.g., bulb, chair, clock, etc.).")]
        [SerializeField] private Sprite[] objectSprites;
        [Tooltip("The HowManySlot prefab (Assets/Prefabs/How Many Game/Slot.prefab).")]
        [SerializeField] private GameObject slotPrefab;
        [Tooltip("The draggable AnswerCard prefab (Assets/Prefabs/Counting Game/Answer number.prefab).")]
        [SerializeField] private GameObject answerCardPrefab;

        [Header("Containers")]
        [Tooltip("Content transform inside Objects Area where mixed objects spawn.")]
        [SerializeField] private Transform objectsContainer;
        [Tooltip("Content transform inside Slots Area where HowManySlot items spawn.")]
        [SerializeField] private Transform slotsContainer;
        [Tooltip("Answer grid transform inside Footer Area where draggable number cards spawn.")]
        [SerializeField] private Transform answersContainer;

        [Header("Shared")]
        [SerializeField] private Button nextButton;

        [Header("Config")]
        [SerializeField] private int slotCount = 4;
        [SerializeField] private int minCount = 1;
        [SerializeField] private int maxCount = 6;
        [SerializeField] private int distractorCount = 0;
        [SerializeField] private Vector2 spawnedObjectSize = new Vector2(200f, 200f);
        [Tooltip("Maximum random Z-axis tilt (degrees) for scattered objects.")]
        [SerializeField] private float maxRandomTiltAngle = 15f;
        [Tooltip("Extra padding (px) between scattered objects to avoid overlap.")]
        [SerializeField] private float scatterPadding = 8f;

        [Header("Sprite Themes (Optional)")]
        [Tooltip("Optional themed collections of sprites. Leave empty to always use Object Sprites.")]
        [SerializeField] private List<HowManySpriteTheme> themes = new List<HowManySpriteTheme>();

        private static readonly Color[] Palette =
        {
            new Color(0.91f, 0.30f, 0.24f),   // red
            new Color(0.20f, 0.60f, 0.86f),   // blue
            new Color(0.95f, 0.61f, 0.07f),   // orange
            new Color(0.15f, 0.68f, 0.38f),   // green
            new Color(0.61f, 0.35f, 0.71f),   // purple
            new Color(0.10f, 0.74f, 0.61f),   // teal
        };

        private readonly List<HowManySlot> _slots = new List<HowManySlot>();
        private readonly List<AnswerCard> _cards = new List<AnswerCard>();
        private int _answeredCount;
        private string _activeThemeName;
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

        private Coroutine _buildRoutine;

        private void OnEnable()
        {
            if (_needsBuild)
            {
                _needsBuild = false;
                StartBuildRound();
            }
        }

        private void Start()
        {
            if (!_isConfigured)
            {
                StartBuildRound();
            }
        }

        public void Configure(int newSlotCount, int newMinCount, int newMaxCount, int newDistractorCount, string activeThemeName = null)
        {
            slotCount = Mathf.Max(1, newSlotCount);
            minCount = Mathf.Max(1, newMinCount);
            maxCount = Mathf.Max(minCount, newMaxCount);
            distractorCount = Mathf.Max(0, newDistractorCount);
            _activeThemeName = activeThemeName;
            _isConfigured = true;
            _needsBuild = true;

            if (gameObject.activeInHierarchy)
            {
                _needsBuild = false;
                StartBuildRound();
            }
        }

        private void StartBuildRound()
        {
            if (_buildRoutine != null) StopCoroutine(_buildRoutine);
            _buildRoutine = StartCoroutine(BuildRoundRoutine());
        }

        public bool IsRoundCompleted()
        {
            return _slots.Count > 0 && _answeredCount >= _slots.Count;
        }

        private System.Collections.IEnumerator BuildRoundRoutine()
        {
            ClearContainer(objectsContainer);
            ClearContainer(slotsContainer);
            ClearContainer(answersContainer);
            _slots.Clear();
            _cards.Clear();
            _answeredCount = 0;

            if (objectPrefab == null || slotPrefab == null || answerCardPrefab == null)
            {
                Debug.LogError("[HowManyGameManager] Missing objectPrefab, slotPrefab, or answerCardPrefab reference!");
                yield break;
            }

            if (objectsContainer == null || slotsContainer == null || answersContainer == null)
            {
                Debug.LogError("[HowManyGameManager] Missing one or more container references!");
                yield break;
            }

            // Wait 1 frame so Canvas layout computes the exact rect size of Objects Area
            yield return null;
            Canvas.ForceUpdateCanvases();

            BuildRound();
        }

        private void BuildRound()
        {

            Sprite[] pool = GetActiveSpritePool();
            if (pool == null || pool.Length == 0)
            {
                Debug.LogError("[HowManyGameManager] No sprites available in Object Sprites!");
                return;
            }

            List<Sprite> available = new List<Sprite>();
            foreach (var s in pool)
            {
                if (s != null) available.Add(s);
            }
            Shuffle(available);

            int actualSlotCount = Mathf.Min(slotCount, available.Count);
            if (actualSlotCount <= 0) return;

            // 1. Pick target sprites and their counts
            var targets = new List<(Sprite sprite, int count)>();
            var spritesToSpawn = new List<Sprite>();

            for (int i = 0; i < actualSlotCount; i++)
            {
                Sprite sprite = available[i];
                int count = Random.Range(minCount, maxCount + 1);
                targets.Add((sprite, count));

                for (int c = 0; c < count; c++)
                {
                    spritesToSpawn.Add(sprite);
                }
            }

            // 2. Add optional distractor sprites (not listed in bottom slots)
            int availableDistractors = Mathf.Min(distractorCount, available.Count - actualSlotCount);
            for (int d = 0; d < availableDistractors; d++)
            {
                Sprite distractor = available[actualSlotCount + d];
                int dCount = Random.Range(1, 3);
                for (int c = 0; c < dCount; c++)
                {
                    spritesToSpawn.Add(distractor);
                }
            }

            // 3. Shuffle and scatter all objects evenly + organically inside Objects Area (jittered grid)
            Shuffle(spritesToSpawn);
            DisableLayoutOnObjectsContainer();

            RectTransform containerRt = objectsContainer as RectTransform;
            RectTransform viewportRt = objectsContainer.parent as RectTransform;
            float areaWidth = (viewportRt != null && viewportRt.rect.width > 10f)
                ? viewportRt.rect.width
                : (containerRt != null && containerRt.rect.width > 10f ? containerRt.rect.width : 800f);
            float viewportHeight = (viewportRt != null && viewportRt.rect.height > 10f)
                ? viewportRt.rect.height
                : (containerRt != null && containerRt.rect.height > 10f ? containerRt.rect.height : 700f);

            int totalObjects = spritesToSpawn.Count;
            int cols = Mathf.Max(1, Mathf.FloorToInt((areaWidth - scatterPadding) / (spawnedObjectSize.x + scatterPadding)));
            int rows = Mathf.Max(1, Mathf.CeilToInt((float)totalObjects / cols));

            float minNeededHeight = rows * (spawnedObjectSize.y + scatterPadding) + scatterPadding;
            float areaHeight = Mathf.Max(viewportHeight, minNeededHeight);

            if (containerRt != null)
            {
                containerRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, areaHeight);
            }

            // Build jittered grid cells so objects never leave huge empty gaps
            float cellW = (areaWidth - scatterPadding * 2f) / cols;
            float cellH = (areaHeight - scatterPadding * 2f) / rows;
            float jitterX = Mathf.Max(0f, (cellW - spawnedObjectSize.x) * 0.45f);
            float jitterY = Mathf.Max(0f, (cellH - spawnedObjectSize.y) * 0.45f);

            // Child anchors are (0.5, 0.5) = geometric center of Content, so positions are relative to (0, 0) regardless of Content's pivot
            float startX = -(areaWidth - scatterPadding * 2f) * 0.5f + cellW * 0.5f;
            float startY = (areaHeight - scatterPadding * 2f) * 0.5f - cellH * 0.5f;

            var cellPositions = new List<Vector2>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float cx = startX + c * cellW + Random.Range(-jitterX, jitterX);
                    float cy = startY - r * cellH + Random.Range(-jitterY, jitterY);
                    cellPositions.Add(new Vector2(cx, cy));
                }
            }
            Shuffle(cellPositions);

            for (int i = 0; i < totalObjects; i++)
            {
                Sprite sprite = spritesToSpawn[i];
                GameObject objGo = Instantiate(objectPrefab, objectsContainer);
                objGo.name = sprite.name;
                objGo.transform.localScale = Vector3.one;

                var img = objGo.GetComponentInChildren<Image>(true);
                if (img != null)
                {
                    img.sprite = sprite;
                    img.preserveAspect = true;
                    img.raycastTarget = true;
                }

                var rt = objGo.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = spawnedObjectSize;
                    rt.anchoredPosition = cellPositions[i];
                    rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-maxRandomTiltAngle, maxRandomTiltAngle));
                }

                // Pop animation + pop SFX on tap, with countValue = 0 so no number voice plays
                var countingObj = objGo.GetComponent<CountingObject>();
                if (countingObj == null) countingObj = objGo.AddComponent<CountingObject>();
                countingObj.SetCountValue(0);
            }

            var objectsScroll = objectsContainer.GetComponentInParent<ScrollRect>();
            if (objectsScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                objectsScroll.verticalNormalizedPosition = 1f;
            }

            // 4. Spawn target slots into Slots Area
            var answerValues = new List<int>();
            foreach (var target in targets)
            {
                GameObject slotGo = Instantiate(slotPrefab, slotsContainer);
                slotGo.transform.localScale = Vector3.one;

                HowManySlot slot = slotGo.GetComponent<HowManySlot>();
                if (slot == null) slot = slotGo.AddComponent<HowManySlot>();

                slot.Setup(target.sprite, target.count, OnSlotAnswered);
                _slots.Add(slot);
                answerValues.Add(target.count);
            }

            // 5. Spawn draggable number AnswerCards into Footer Answer Grid
            var cardColors = new List<Color>();
            for (int i = 0; i < answerValues.Count; i++)
            {
                cardColors.Add(Palette[i % Palette.Length]);
            }
            Shuffle(cardColors);
            Shuffle(answerValues);

            for (int i = 0; i < answerValues.Count; i++)
            {
                GameObject cardGo = Instantiate(answerCardPrefab, answersContainer);
                cardGo.transform.localScale = Vector3.one;

                var card = cardGo.GetComponent<AnswerCard>();
                if (card != null)
                {
                    card.Setup(answerValues[i], cardColors[i], customAcceptedScaleMultiplier: 1.2f);
                    _cards.Add(card);
                }
            }
        }

        private void OnSlotAnswered()
        {
            _answeredCount++;
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.RegisterCorrectAnswer();
                GameFlowManager.Instance.NotifyRoundStateChanged();
            }
        }

        private Sprite[] GetActiveSpritePool()
        {
            if (!string.IsNullOrEmpty(_activeThemeName) && themes != null)
            {
                foreach (var theme in themes)
                {
                    if (theme != null &&
                        string.Equals(theme.themeName, _activeThemeName, System.StringComparison.OrdinalIgnoreCase) &&
                        theme.sprites != null && theme.sprites.Length > 0)
                    {
                        return theme.sprites;
                    }
                }
            }

            if (objectSprites != null && objectSprites.Length > 0)
            {
                return objectSprites;
            }

            if (themes != null)
            {
                var combined = new List<Sprite>();
                foreach (var theme in themes)
                {
                    if (theme != null && theme.sprites != null)
                    {
                        foreach (var s in theme.sprites)
                        {
                            if (s != null && !combined.Contains(s)) combined.Add(s);
                        }
                    }
                }
                if (combined.Count > 0) return combined.ToArray();
            }

            return null;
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

        private void DisableLayoutOnObjectsContainer()
        {
            if (objectsContainer == null) return;
            var layoutGroup = objectsContainer.GetComponent<LayoutGroup>();
            if (layoutGroup != null) layoutGroup.enabled = false;

            var fitter = objectsContainer.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;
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
