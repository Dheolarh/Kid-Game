using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;
using KidGame.Interface;

namespace KidGame.Mechanics.Spelling
{
    public class SpellingGameManager : MonoBehaviour
    {
        [Header("UI References (Optional - Auto-found by name if left empty)")]
        [SerializeField] private TMP_Text numberToWriteText;
        [SerializeField] private TMP_Text outputBoxText;
        [SerializeField] private Transform keyboardContainer;
        [SerializeField] private Button nextButton;

        [Header("Config")]
        [SerializeField] private int minNumber = 1;
        [SerializeField] private int maxNumber = 100;
        [SerializeField] private int questionCount = 1;
        [SerializeField] private List<int> customNumbers = new List<int>();
        [SerializeField] private bool hintMode = false;
        [Range(0.05f, 0.8f)]
        [SerializeField] private float hintFadeAlpha = 0.25f;
        [SerializeField] private string emptyPlaceholder = "";

        [Header("Colors")]
        [SerializeField] private Color wrongLetterColor = new Color(0.95f, 0.55f, 0.05f, 1f);
        [SerializeField] private Color correctOutputColor = new Color(0.15f, 0.68f, 0.38f, 1f);

        [Header("Animation & Cursor")]
        [SerializeField] private float cursorBlinkInterval = 0.5f;
        [SerializeField] private float buttonPopStrength = 0.15f;
        [SerializeField] private float buttonPopDuration = 0.16f;
        [SerializeField] private float letterEnterPopStrength = 0.06f;
        [SerializeField] private float letterEnterPopDuration = 0.14f;

        private readonly List<int> _targets = new List<int>();
        private readonly StringBuilder _typed = new StringBuilder();
        private readonly Dictionary<char, (Transform tf, Vector3 baseScale)> _letterButtons = new Dictionary<char, (Transform tf, Vector3 baseScale)>();
        private (Transform tf, Vector3 baseScale) _spaceButton;
        private (Transform tf, Vector3 baseScale) _backspaceButton;
        private int _currentIndex;
        private int _answeredCount;
        private bool _isConfigured;
        private bool _needsBuild;
        private bool _keyboardWired;
        private bool _inputLocked;
        private bool _cursorVisible = true;
        private Vector3 _outputBaseScale = Vector3.one;
        private bool _hasOutputBaseScale;
        private Coroutine _advanceRoutine;
        private Coroutine _cursorRoutine;

        public Button NextButton => nextButton;

        private void Awake()
        {
            AutoWireReferences();
            WireKeyboard();
        }

        private void OnEnable()
        {
            if (_needsBuild)
            {
                _needsBuild = false;
                BuildRound();
            }
            StartCursorBlink();
        }

        private void OnDisable()
        {
            if (_cursorRoutine != null)
            {
                StopCoroutine(_cursorRoutine);
                _cursorRoutine = null;
            }
        }

        private void Start()
        {
            if (!_isConfigured)
            {
                BuildRound();
            }
        }

        public void Configure(int newMinNumber, int newMaxNumber, int newQuestionCount, List<int> newCustomNumbers = null, bool newHintMode = false)
        {
            minNumber = Mathf.Max(0, newMinNumber);
            maxNumber = Mathf.Max(minNumber, newMaxNumber);
            questionCount = Mathf.Max(1, newQuestionCount);
            customNumbers = (newCustomNumbers != null && newCustomNumbers.Count > 0)
                ? new List<int>(newCustomNumbers)
                : new List<int>();
            hintMode = newHintMode;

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
            return _targets.Count > 0 && _answeredCount >= _targets.Count;
        }

        private void AutoWireReferences()
        {
            if (numberToWriteText == null)
            {
                Transform t = FindChildRecursive(transform, "Number to Write");
                if (t != null) numberToWriteText = t.GetComponentInChildren<TMP_Text>(true);
            }

            if (outputBoxText == null)
            {
                Transform t = FindChildRecursive(transform, "Output Box");
                if (t != null) outputBoxText = t.GetComponentInChildren<TMP_Text>(true);
            }

            if (outputBoxText != null && !_hasOutputBaseScale)
            {
                _outputBaseScale = outputBoxText.transform.localScale;
                _hasOutputBaseScale = true;
            }

            if (keyboardContainer == null)
            {
                keyboardContainer = FindChildRecursive(transform, "Keyboard Area");
            }

            if (nextButton == null)
            {
                Transform cont = FindChildRecursive(transform, "Continue");
                if (cont != null) nextButton = cont.GetComponent<Button>();
            }
        }

        private void WireKeyboard()
        {
            if (_keyboardWired) return;
            if (keyboardContainer == null) return;

            var buttons = keyboardContainer.GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                if (btn == null) continue;
                string objName = btn.gameObject.name.Trim();
                var label = btn.GetComponentInChildren<TMP_Text>(true);
                string labelText = label != null ? label.text.Trim() : "";

                Vector3 baseScale = btn.transform.localScale;

                if (objName.Length == 1 && char.IsLetter(objName[0]))
                {
                    char c = char.ToUpperInvariant(objName[0]);
                    _letterButtons[c] = (btn.transform, baseScale);
                    btn.onClick.AddListener(() => { PopButton(btn.transform, baseScale); OnLetterPressed(c); });
                }
                else if (labelText.Length == 1 && char.IsLetter(labelText[0]))
                {
                    char c = char.ToUpperInvariant(labelText[0]);
                    _letterButtons[c] = (btn.transform, baseScale);
                    btn.onClick.AddListener(() => { PopButton(btn.transform, baseScale); OnLetterPressed(c); });
                }
                else if (objName.Equals("SPACE", System.StringComparison.OrdinalIgnoreCase) ||
                         labelText.Equals("SPACE", System.StringComparison.OrdinalIgnoreCase))
                {
                    _spaceButton = (btn.transform, baseScale);
                    btn.onClick.AddListener(() => { PopButton(btn.transform, baseScale); OnSpacePressed(); });
                }
                else if (objName.IndexOf("back", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                         objName.IndexOf("del", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                         objName.IndexOf("erase", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                         (btn.transform.parent != null && btn.transform.parent.name.IndexOf("Row 3", System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    _backspaceButton = (btn.transform, baseScale);
                    btn.onClick.AddListener(() => { PopButton(btn.transform, baseScale); OnBackspacePressed(); });
                }
            }

            _keyboardWired = true;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (IsRoundCompleted())
            {
                if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) &&
                    nextButton != null && nextButton.interactable)
                {
                    nextButton.onClick.Invoke();
                }
                return;
            }

            if (_inputLocked) return;

            for (int k = 0; k < 26; k++)
            {
                if (kb[(Key)((int)Key.A + k)].wasPressedThisFrame)
                {
                    char c = (char)('A' + k);
                    if (_letterButtons.TryGetValue(c, out var info))
                        PopButton(info.tf, info.baseScale);
                    OnLetterPressed(c);
                }
            }

            if (kb.spaceKey.wasPressedThisFrame)
            {
                PopButton(_spaceButton.tf, _spaceButton.baseScale);
                OnSpacePressed();
            }

            if (kb.backspaceKey.wasPressedThisFrame)
            {
                PopButton(_backspaceButton.tf, _backspaceButton.baseScale);
                OnBackspacePressed();
            }
        }

        private void BuildRound()
        {
            AutoWireReferences();
            WireKeyboard();

            if (_advanceRoutine != null)
            {
                StopCoroutine(_advanceRoutine);
                _advanceRoutine = null;
            }

            _targets.Clear();
            _currentIndex = 0;
            _answeredCount = 0;
            _inputLocked = false;

            if (customNumbers != null && customNumbers.Count > 0)
            {
                _targets.AddRange(customNumbers);
            }
            else
            {
                var pool = new List<int>();
                for (int n = minNumber; n <= maxNumber; n++)
                {
                    pool.Add(n);
                }
                Shuffle(pool);

                int count = Mathf.Min(questionCount, pool.Count);
                for (int i = 0; i < count; i++)
                {
                    _targets.Add(pool[i]);
                }
            }

            SetNextButtonInteractable(false);
            StartCursorBlink();
            ShowCurrentTarget();
        }

        private void StartCursorBlink()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_cursorRoutine != null) StopCoroutine(_cursorRoutine);
            _cursorVisible = true;
            _cursorRoutine = StartCoroutine(BlinkCursorRoutine());
        }

        private IEnumerator BlinkCursorRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(cursorBlinkInterval);
                if (!_inputLocked && !IsRoundCompleted())
                {
                    _cursorVisible = !_cursorVisible;
                    RefreshOutputDisplay();
                }
            }
        }

        private void PopButton(Transform btnTransform, Vector3 baseScale)
        {
            if (btnTransform == null) return;
            btnTransform.DOKill();
            btnTransform.localScale = baseScale;
            btnTransform.DOPunchScale(Vector3.one * buttonPopStrength, buttonPopDuration, 1, 0.5f);
        }

        private void AnimateLetterEnter()
        {
            if (outputBoxText == null) return;
            Transform t = outputBoxText.transform;
            t.DOKill();
            t.localScale = _outputBaseScale;
            t.DOPunchScale(Vector3.one * letterEnterPopStrength, letterEnterPopDuration, 1, 0.5f);
        }

        private void ShowCurrentTarget()
        {
            _typed.Clear();
            _inputLocked = false;
            _cursorVisible = true;

            if (_currentIndex < _targets.Count && numberToWriteText != null)
            {
                numberToWriteText.text = _targets[_currentIndex].ToString();
            }

            RefreshOutputDisplay();
        }

        private void OnLetterPressed(char c)
        {
            if (_inputLocked || IsRoundCompleted()) return;

            _typed.Append(c);
            _cursorVisible = true;
            AnimateLetterEnter();
            RefreshOutputAndCheck();
        }

        private void OnSpacePressed()
        {
            if (_inputLocked || IsRoundCompleted()) return;
            if (_typed.Length == 0 || _typed[_typed.Length - 1] == ' ') return;

            _typed.Append(' ');
            _cursorVisible = true;
            AnimateLetterEnter();
            RefreshOutputAndCheck();
        }

        private void OnBackspacePressed()
        {
            if (_inputLocked || IsRoundCompleted()) return;
            if (_typed.Length == 0) return;

            _typed.Length -= 1;
            _cursorVisible = true;
            RefreshOutputAndCheck();
        }

        private void RefreshOutputAndCheck()
        {
            RefreshOutputDisplay();

            if (_currentIndex >= _targets.Count) return;

            int targetNum = _targets[_currentIndex];
            if (IsMatch(_typed.ToString(), targetNum))
            {
                HandleTargetCompleted();
            }
        }

        private void RefreshOutputDisplay()
        {
            if (outputBoxText == null) return;

            outputBoxText.richText = true;
            Color themeColor = outputBoxText.color;
            Color wrongColor = GetContrastingWrongColor(themeColor);
            string themeHex = ColorUtility.ToHtmlStringRGB(themeColor);
            string wrongHex = ColorUtility.ToHtmlStringRGB(wrongColor);

            string typedStr = _typed.ToString();

            if (_currentIndex >= _targets.Count)
            {
                outputBoxText.text = typedStr.Length > 0 ? typedStr : emptyPlaceholder;
                return;
            }

            int targetNum = _targets[_currentIndex];
            string canonical = NumberToWords(targetNum, includeAnd: true);
            string alt = NumberToWords(targetNum, includeAnd: false);

            int prefixWithAnd = GetMatchingPrefixLength(typedStr, canonical);
            int prefixNoAnd = GetMatchingPrefixLength(typedStr, alt);
            bool useAlt = prefixNoAnd > prefixWithAnd;
            string activeTarget = useAlt ? alt : canonical;
            int matchedLen = Mathf.Max(prefixWithAnd, prefixNoAnd);

            bool showCursor = !_inputLocked && !IsRoundCompleted() && _cursorVisible;
            bool includeCursorSlot = !_inputLocked && !IsRoundCompleted();
            string cursorStr = includeCursorSlot
                ? (showCursor ? $"<color=#{themeHex}>|</color>" : $"<color=#{themeHex}00>|</color>")
                : "";

            if (hintMode)
            {
                byte fadedAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(hintFadeAlpha * 255f), 10, 230);
                string fadedHex = $"{themeHex}{fadedAlpha:X2}";

                var sb = new StringBuilder();
                if (matchedLen > 0)
                {
                    sb.Append($"<color=#{themeHex}>{activeTarget.Substring(0, matchedLen)}</color>");
                }
                if (typedStr.Length > matchedLen)
                {
                    sb.Append($"<color=#{wrongHex}>{typedStr.Substring(matchedLen)}</color>");
                }
                sb.Append(cursorStr);
                if (matchedLen < activeTarget.Length)
                {
                    sb.Append($"<color=#{fadedHex}>{activeTarget.Substring(matchedLen)}</color>");
                }
                outputBoxText.text = sb.ToString();
            }
            else
            {
                if (typedStr.Length == 0)
                {
                    outputBoxText.text = cursorStr;
                    return;
                }

                if (matchedLen >= typedStr.Length)
                {
                    outputBoxText.text = typedStr + cursorStr;
                }
                else
                {
                    string goodPart = typedStr.Substring(0, matchedLen);
                    string wrongPart = typedStr.Substring(matchedLen);
                    outputBoxText.text = $"{goodPart}<color=#{wrongHex}>{wrongPart}</color>{cursorStr}";
                }
            }
        }

        private Color GetContrastingWrongColor(Color themeColor)
        {
            float dist = Vector3.Distance(
                new Vector3(themeColor.r, themeColor.g, themeColor.b),
                new Vector3(wrongLetterColor.r, wrongLetterColor.g, wrongLetterColor.b));

            if (dist >= 0.45f) return wrongLetterColor;

            // Theme color is close to wrongLetterColor; pick a clearly distinct contrasting color
            Color blueAlt = new Color(0.12f, 0.53f, 0.90f, 1f);
            Color redAlt = new Color(0.90f, 0.22f, 0.21f, 1f);
            float blueDist = Vector3.Distance(new Vector3(themeColor.r, themeColor.g, themeColor.b), new Vector3(blueAlt.r, blueAlt.g, blueAlt.b));
            float redDist = Vector3.Distance(new Vector3(themeColor.r, themeColor.g, themeColor.b), new Vector3(redAlt.r, redAlt.g, redAlt.b));
            return blueDist >= redDist ? blueAlt : redAlt;
        }

        private static int GetMatchingPrefixLength(string typed, string target)
        {
            int len = Mathf.Min(typed.Length, target.Length);
            int matched = 0;
            for (int i = 0; i < len; i++)
            {
                if (char.ToUpperInvariant(typed[i]) == char.ToUpperInvariant(target[i]))
                    matched++;
                else
                    break;
            }
            return matched;
        }

        private void HandleTargetCompleted()
        {
            _inputLocked = true;
            _answeredCount++;

            if (outputBoxText != null && _currentIndex < _targets.Count)
            {
                string greenHex = ColorUtility.ToHtmlStringRGB(correctOutputColor);
                outputBoxText.text = $"<color=#{greenHex}>{_typed}</color>";
            }

            KidGame.Audio.AudioManager.Instance?.PlayAnswerDropSfx();
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.RegisterCorrectAnswer();
            }

            if (_answeredCount >= _targets.Count)
            {
                SetNextButtonInteractable(true);
                _advanceRoutine = StartCoroutine(AutoTriggerContinueRoutine());
            }
            else
            {
                _advanceRoutine = StartCoroutine(AdvanceToNextRoutine());
            }
        }

        private IEnumerator AutoTriggerContinueRoutine()
        {
            yield return new WaitForSeconds(0.5f);
            if (nextButton != null && nextButton.interactable)
            {
                nextButton.onClick.Invoke();
            }
            _advanceRoutine = null;
        }

        private IEnumerator AdvanceToNextRoutine()
        {
            yield return new WaitForSeconds(0.6f);
            _currentIndex++;
            ShowCurrentTarget();
            _advanceRoutine = null;
        }

        private void SetNextButtonInteractable(bool interactable)
        {
            if (nextButton != null)
            {
                nextButton.interactable = interactable;
            }
        }

        private static bool IsMatch(string input, int number)
        {
            string normalizedInput = NormalizeSpacing(input);
            if (string.IsNullOrEmpty(normalizedInput)) return false;

            string withAnd = NormalizeSpacing(NumberToWords(number, includeAnd: true));
            if (normalizedInput.Equals(withAnd, System.StringComparison.OrdinalIgnoreCase))
                return true;

            string withoutAnd = NormalizeSpacing(NumberToWords(number, includeAnd: false));
            return normalizedInput.Equals(withoutAnd, System.StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeSpacing(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var sb = new StringBuilder(s.Length);
            bool prevSpace = true;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == ' ' || ch == '-')
                {
                    if (!prevSpace)
                    {
                        sb.Append(' ');
                        prevSpace = true;
                    }
                }
                else
                {
                    sb.Append(char.ToUpperInvariant(ch));
                    prevSpace = false;
                }
            }
            if (sb.Length > 0 && sb[sb.Length - 1] == ' ')
                sb.Length -= 1;
            return sb.ToString();
        }

        public static string NumberToWords(int number, bool includeAnd = true)
        {
            if (number == 0) return "ZERO";
            if (number < 0) return "MINUS " + NumberToWords(Mathf.Abs(number), includeAnd);

            string words = "";

            if ((number / 1000000) > 0)
            {
                words += NumberToWords(number / 1000000, includeAnd) + " MILLION ";
                number %= 1000000;
            }

            if ((number / 1000) > 0)
            {
                words += NumberToWords(number / 1000, includeAnd) + " THOUSAND ";
                number %= 1000;
            }

            if ((number / 100) > 0)
            {
                words += NumberToWords(number / 100, includeAnd) + " HUNDRED ";
                number %= 100;
            }

            if (number > 0)
            {
                if (words != "" && includeAnd) words += "AND ";

                var unitsMap = new[]
                {
                    "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE",
                    "TEN", "ELEVEN", "TWELVE", "THIRTEEN", "FOURTEEN", "FIFTEEN", "SIXTEEN",
                    "SEVENTEEN", "EIGHTEEN", "NINETEEN"
                };
                var tensMap = new[]
                {
                    "ZERO", "TEN", "TWENTY", "THIRTY", "FORTY", "FIFTY", "SIXTY", "SEVENTY", "EIGHTY", "NINETY"
                };

                if (number < 20)
                {
                    words += unitsMap[number];
                }
                else
                {
                    words += tensMap[number / 10];
                    if ((number % 10) > 0)
                        words += " " + unitsMap[number % 10];
                }
            }

            return words.Trim();
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase))
                    return child;

                Transform nested = FindChildRecursive(child, targetName);
                if (nested != null) return nested;
            }
            return null;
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
