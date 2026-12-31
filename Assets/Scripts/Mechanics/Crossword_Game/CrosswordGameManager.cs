using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Interface;

namespace KidGame.Mechanics.Crossword
{
    public class CrosswordGameManager : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private GameObject wordSlotPrefab;

        [Header("Containers")]
        [SerializeField] private Transform wordsContainer;
        [SerializeField] private Transform gridContainer;

        [Header("Shared")]
        [SerializeField] private Button nextButton;

        [Header("Grid Config")]
        [SerializeField] private int gridRows = 9;
        [SerializeField] private int gridColumns = 9;
        [SerializeField] private bool allowDiagonals = false;
        [SerializeField] private bool allowBackwards = false;
        [SerializeField] private List<string> defaultWords = new List<string> { "CAT", "DOG", "SUN", "STAR", "BALL" };

        [Header("Colors")]
        [SerializeField] private Color defaultTileColor = new Color(0.757f, 0.094f, 0.094f, 1f);
        [SerializeField] private Color selectedTileColor = new Color(0.98f, 0.76f, 0.14f, 1f);
        [SerializeField] private Color[] foundWordColors = new Color[]
        {
            new Color(0.15f, 0.68f, 0.38f, 1f), // Green
            new Color(0.20f, 0.60f, 0.86f, 1f), // Blue
            new Color(0.61f, 0.35f, 0.71f, 1f), // Purple
            new Color(0.95f, 0.55f, 0.10f, 1f), // Orange
            new Color(0.10f, 0.74f, 0.61f, 1f), // Teal
            new Color(0.87f, 0.24f, 0.55f, 1f), // Pink
        };

        private CrosswordTile[,] _grid;
        private readonly List<CrosswordWordSlot> _wordSlots = new List<CrosswordWordSlot>();
        private readonly List<CrosswordTile> _currentSelection = new List<CrosswordTile>();
        private CrosswordTile _startTile;
        private bool _isSelecting;
        private int _foundCount;
        private bool _isConfigured;
        private bool _needsBuild;
        private List<string> _activeWords;

        public Button NextButton => nextButton;

        public ScrollRect SlotsScrollRect
        {
            get
            {
                if (wordsContainer == null) return null;
                var sr = wordsContainer.GetComponentInParent<ScrollRect>();
                return (sr != null && sr.vertical) ? sr : null;
            }
        }

        private Color _effectiveSelectedColor;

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

        public void Configure(List<string> words, int rows, int cols, bool diagonals, bool backwards)
        {
            _activeWords = words != null ? new List<string>(words) : new List<string>();
            gridRows = Mathf.Clamp(rows, 4, 14);
            gridColumns = Mathf.Clamp(cols, 4, 14);
            allowDiagonals = diagonals;
            allowBackwards = backwards;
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
            return _wordSlots.Count > 0 && _foundCount >= _wordSlots.Count;
        }

        private void BuildRound()
        {
            ClearContainer(wordsContainer);
            ClearContainer(gridContainer);
            _wordSlots.Clear();
            _currentSelection.Clear();
            _startTile = null;
            _isSelecting = false;
            _foundCount = 0;

            #if UNITY_EDITOR
            if (tilePrefab == null)
            {
                tilePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Crossword Game/Tiles.prefab");
            }
            if (wordSlotPrefab == null)
            {
                wordSlotPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Crossword Game/Text Box.prefab");
            }
            #endif

            if (tilePrefab == null || wordSlotPrefab == null || gridContainer == null || wordsContainer == null)
            {
                Debug.LogError("[CrosswordGameManager] Missing prefab or container references!");
                return;
            }

            if (GameFlowManager.Instance != null)
            {
                Color themeColor = GameFlowManager.Instance.GetActiveThemeColor();
                if (themeColor.a > 0.05f) defaultTileColor = themeColor;
            }

            _effectiveSelectedColor = ResolveContrastingSelectionColor(defaultTileColor, selectedTileColor);

            var gridLayout = gridContainer.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
            {
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = gridColumns;
            }

            // 1. Clean & prepare words
            List<string> sourceWords = (_activeWords != null && _activeWords.Count > 0) ? _activeWords : defaultWords;
            var cleanWords = new List<string>();
            int maxLen = Mathf.Max(gridRows, gridColumns);

            foreach (string raw in sourceWords)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string cleaned = raw.Trim().Replace(" ", "").ToUpperInvariant();
                if (cleaned.Length >= 2 && cleaned.Length <= maxLen && !cleanWords.Contains(cleaned))
                {
                    cleanWords.Add(cleaned);
                }
            }

            // Sort longest words first for better placement success
            cleanWords.Sort((a, b) => b.Length.CompareTo(a.Length));

            // 2. Place words into char board
            char[,] board = new char[gridRows, gridColumns];
            var placedWords = new List<string>();
            List<(int dr, int dc)> directions = GetAllowedDirections();

            foreach (string word in cleanWords)
            {
                if (TryPlaceWord(board, word, directions))
                {
                    placedWords.Add(word);
                }
                else
                {
                    Debug.LogWarning($"[CrosswordGameManager] Could not fit word '{word}' into {gridRows}x{gridColumns} grid.");
                }
            }

            // 3. Fill empty cells with random A-Z letters
            for (int r = 0; r < gridRows; r++)
            {
                for (int c = 0; c < gridColumns; c++)
                {
                    if (board[r, c] == '\0')
                    {
                        board[r, c] = (char)('A' + Random.Range(0, 26));
                    }
                }
            }

            // 4. Spawn tiles
            _grid = new CrosswordTile[gridRows, gridColumns];
            for (int r = 0; r < gridRows; r++)
            {
                for (int c = 0; c < gridColumns; c++)
                {
                    GameObject tileGo = Instantiate(tilePrefab, gridContainer);
                    tileGo.name = $"Tile_{r}_{c}_{board[r, c]}";
                    tileGo.transform.localScale = Vector3.one;

                    var tile = tileGo.GetComponent<CrosswordTile>();
                    if (tile == null) tile = tileGo.AddComponent<CrosswordTile>();
                    tile.Setup(r, c, board[r, c], defaultTileColor, this);
                    _grid[r, c] = tile;
                }
            }

            // 5. Spawn word slots
            foreach (string word in placedWords)
            {
                GameObject wordGo = Instantiate(wordSlotPrefab, wordsContainer);
                wordGo.name = $"Word_{word}";
                wordGo.transform.localScale = Vector3.one;

                var slot = wordGo.GetComponent<CrosswordWordSlot>();
                if (slot == null) slot = wordGo.AddComponent<CrosswordWordSlot>();
                slot.Setup(word);
                _wordSlots.Add(slot);
            }

            NormalizeWordFontSizes();
        }

        private void NormalizeWordFontSizes()
        {
            if (_wordSlots.Count == 0) return;

            Canvas.ForceUpdateCanvases();

            float minFontSize = float.MaxValue;
            foreach (var slot in _wordSlots)
            {
                if (slot == null || slot.WordText == null) continue;
                slot.WordText.ForceMeshUpdate();
                if (slot.WordText.fontSize < minFontSize)
                {
                    minFontSize = slot.WordText.fontSize;
                }
            }

            if (minFontSize <= 0f || minFontSize == float.MaxValue) return;

            foreach (var slot in _wordSlots)
            {
                if (slot == null || slot.WordText == null) continue;
                slot.WordText.enableAutoSizing = false;
                slot.WordText.fontSize = minFontSize;
            }
        }

        private List<(int dr, int dc)> GetAllowedDirections()
        {
            var dirs = new List<(int dr, int dc)>
            {
                (0, 1),  // Right
                (1, 0),  // Down
            };

            if (allowDiagonals)
            {
                dirs.Add((1, 1));  // Down-Right
                dirs.Add((-1, 1)); // Up-Right
            }

            if (allowBackwards)
            {
                dirs.Add((0, -1)); // Left
                dirs.Add((-1, 0)); // Up
                if (allowDiagonals)
                {
                    dirs.Add((-1, -1)); // Up-Left
                    dirs.Add((1, -1));  // Down-Left
                }
            }

            return dirs;
        }

        private bool TryPlaceWord(char[,] board, string word, List<(int dr, int dc)> directions)
        {
            var candidates = new List<(int r, int c, int dr, int dc, int intersections)>();

            for (int r = 0; r < gridRows; r++)
            {
                for (int c = 0; c < gridColumns; c++)
                {
                    foreach (var dir in directions)
                    {
                        int endR = r + dir.dr * (word.Length - 1);
                        int endC = c + dir.dc * (word.Length - 1);
                        if (endR < 0 || endR >= gridRows || endC < 0 || endC >= gridColumns) continue;

                        bool fits = true;
                        int intersections = 0;
                        for (int i = 0; i < word.Length; i++)
                        {
                            char existing = board[r + dir.dr * i, c + dir.dc * i];
                            if (existing != '\0' && existing != word[i])
                            {
                                fits = false;
                                break;
                            }
                            if (existing == word[i]) intersections++;
                        }

                        if (fits)
                        {
                            candidates.Add((r, c, dir.dr, dir.dc, intersections));
                        }
                    }
                }
            }

            if (candidates.Count == 0) return false;

            // Prefer intersecting placements ~50% of the time if available, otherwise random valid placement
            var intersecting = candidates.FindAll(x => x.intersections > 0);
            var chosen = (intersecting.Count > 0 && Random.value < 0.6f)
                ? intersecting[Random.Range(0, intersecting.Count)]
                : candidates[Random.Range(0, candidates.Count)];

            for (int i = 0; i < word.Length; i++)
            {
                board[chosen.r + chosen.dr * i, chosen.c + chosen.dc * i] = word[i];
            }

            return true;
        }

        // ── Drag Selection ────────────────────────────────────────────────────

        public void BeginSelection(CrosswordTile tile)
        {
            if (tile == null) return;
            ClearSelectionVisuals();
            _isSelecting = true;
            _startTile = tile;
            _currentSelection.Add(tile);
            tile.SetSelected(true, _effectiveSelectedColor);
        }

        public void UpdateSelection(CrosswordTile hoveredTile)
        {
            if (!_isSelecting || _startTile == null || hoveredTile == null) return;

            int dr = hoveredTile.Row - _startTile.Row;
            int dc = hoveredTile.Col - _startTile.Col;

            int absR = Mathf.Abs(dr);
            int absC = Mathf.Abs(dc);

            // Snap to straight horizontal, vertical, or 45-degree diagonal line
            bool isStraight = (dr == 0 || dc == 0 || absR == absC);
            if (!isStraight) return;

            int stepR = dr == 0 ? 0 : (dr > 0 ? 1 : -1);
            int stepC = dc == 0 ? 0 : (dc > 0 ? 1 : -1);
            int steps = Mathf.Max(absR, absC);

            ClearSelectionVisuals();
            for (int i = 0; i <= steps; i++)
            {
                int r = _startTile.Row + stepR * i;
                int c = _startTile.Col + stepC * i;
                if (r >= 0 && r < gridRows && c >= 0 && c < gridColumns && _grid[r, c] != null)
                {
                    _currentSelection.Add(_grid[r, c]);
                    _grid[r, c].SetSelected(true, _effectiveSelectedColor);
                }
            }
        }

        public void EndSelection()
        {
            if (!_isSelecting) return;
            _isSelecting = false;

            if (_currentSelection.Count >= 2)
            {
                var sb = new StringBuilder(_currentSelection.Count);
                foreach (var t in _currentSelection) sb.Append(t.Letter);
                string forward = sb.ToString();

                char[] revChars = forward.ToCharArray();
                System.Array.Reverse(revChars);
                string backward = new string(revChars);

                CrosswordWordSlot matchedSlot = null;
                foreach (var slot in _wordSlots)
                {
                    if (slot != null && !slot.IsFound &&
                        (slot.Word == forward || slot.Word == backward))
                    {
                        matchedSlot = slot;
                        break;
                    }
                }

                if (matchedSlot != null)
                {
                    Color foundColor = GetNextDistinctFoundColor(_foundCount);
                    foreach (var t in _currentSelection)
                    {
                        t.MarkFound(foundColor);
                    }
                    _currentSelection.Clear();

                    matchedSlot.MarkFound(foundColor);
                    _foundCount++;

                    KidGame.Audio.AudioManager.Instance?.PlayAnswerDropSfx();
                    if (GameFlowManager.Instance != null)
                    {
                        GameFlowManager.Instance.RegisterCorrectAnswer();
                        GameFlowManager.Instance.NotifyRoundStateChanged();
                    }
                    return;
                }
            }

            ClearSelectionVisuals();
            _startTile = null;
        }

        private void ClearSelectionVisuals()
        {
            foreach (var t in _currentSelection)
            {
                if (t != null) t.SetSelected(false, _effectiveSelectedColor);
            }
            _currentSelection.Clear();
        }

        private static float ColorDistance(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }

        private static Color ResolveContrastingSelectionColor(Color baseColor, Color preferred)
        {
            if (ColorDistance(baseColor, preferred) >= 0.55f) return preferred;

            Color[] fallbacks =
            {
                new Color(0.12f, 0.82f, 0.98f, 1f), // Bright Cyan
                new Color(0.20f, 0.40f, 0.95f, 1f), // Royal Blue
                new Color(0.88f, 0.22f, 0.58f, 1f), // Magenta
            };

            Color best = fallbacks[0];
            float bestDist = -1f;
            foreach (var candidate in fallbacks)
            {
                float d = ColorDistance(baseColor, candidate);
                if (d > bestDist)
                {
                    bestDist = d;
                    best = candidate;
                }
            }
            return best;
        }

        private Color GetNextDistinctFoundColor(int index)
        {
            if (foundWordColors == null || foundWordColors.Length == 0) return Color.green;

            for (int offset = 0; offset < foundWordColors.Length; offset++)
            {
                Color c = foundWordColors[(index + offset) % foundWordColors.Length];
                if (ColorDistance(defaultTileColor, c) >= 0.45f)
                {
                    return c;
                }
            }

            return foundWordColors[index % foundWordColors.Length];
        }

        private static void ClearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);
                child.SetParent(null);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
    }
}
