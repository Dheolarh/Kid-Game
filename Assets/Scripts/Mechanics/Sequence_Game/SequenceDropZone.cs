using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MPUIKIT;

namespace KidGame.Mechanics.Sequence
{
    public class SequenceDropZone : MonoBehaviour
    {
        [SerializeField] private Image targetImage;
        [SerializeField] private TMP_Text numberText;

        private bool _isNumberMode;
        private int _expectedColorIndex;
        private Color _expectedColor;
        private int _expectedNumber;
        private Action _onCorrect;
        private Color _initialColor;
        private float _initialOutlineWidth;
        private bool _cachedInitialColor;

        public bool IsAnswered { get; private set; }

        private void Awake()
        {
            CacheReferences();
        }

        private void CacheReferences()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
                if (targetImage == null) targetImage = GetComponentInChildren<Image>(true);
            }

            if (numberText == null)
            {
                numberText = GetComponentInChildren<TMP_Text>(true);
            }

            if (!_cachedInitialColor && targetImage != null)
            {
                _initialColor = targetImage.color;
                if (targetImage is MPImage mp) _initialOutlineWidth = mp.OutlineWidth;
                _cachedInitialColor = true;
            }
        }

        public void Setup(int expectedColorIndex, Color expectedColor, Action onCorrect)
        {
            CacheReferences();
            _isNumberMode = false;
            _expectedColorIndex = expectedColorIndex;
            _expectedColor = expectedColor;
            _onCorrect = onCorrect;
            IsAnswered = false;

            if (targetImage != null)
            {
                targetImage.color = _initialColor;
                if (targetImage is MPImage mp)
                {
                    mp.StrokeWidth = 0f;
                    mp.OutlineWidth = _initialOutlineWidth;
                }
            }

            if (numberText != null)
            {
                numberText.gameObject.SetActive(false);
            }
        }

        public void SetupNumber(int expectedNumber, Color sequenceColor, Action onCorrect)
        {
            CacheReferences();
            _isNumberMode = true;
            _expectedNumber = expectedNumber;
            _expectedColor = sequenceColor;
            _onCorrect = onCorrect;
            IsAnswered = false;

            if (targetImage != null)
            {
                targetImage.color = _initialColor;
                if (targetImage is MPImage mp)
                {
                    mp.StrokeWidth = 0f;
                    mp.OutlineWidth = _initialOutlineWidth;
                }
            }

            if (numberText != null)
            {
                numberText.gameObject.SetActive(false);
            }
        }

        public bool TryAccept(SequenceAnswerCard card)
        {
            if (card == null || IsAnswered) return false;

            bool isMatch = _isNumberMode
                ? (card.IsNumberMode && card.NumberValue == _expectedNumber)
                : (!card.IsNumberMode && (card.ColorIndex == _expectedColorIndex || ColorsApproximatelyEqual(card.CardColor, _expectedColor)));

            if (isMatch)
            {
                IsAnswered = true;

                if (_isNumberMode)
                {
                    if (targetImage is MPImage mpImg)
                    {
                        mpImg.StrokeWidth = 5f;
                        mpImg.OutlineWidth = 0f;
                    }
                    if (targetImage != null)
                    {
                        targetImage.color = _expectedColor;
                    }

                    EnsureNumberText(card.LabelText);
                    if (numberText != null)
                    {
                        numberText.gameObject.SetActive(true);
                        numberText.text = _expectedNumber.ToString();
                        numberText.color = _expectedColor;
                    }
                }
                else if (targetImage != null)
                {
                    if (targetImage is MPImage mpImg)
                    {
                        mpImg.OutlineWidth = 0f;
                    }
                    targetImage.color = _expectedColor;
                }

                DOTween.Kill(transform);
                transform.localScale = Vector3.one;
                transform.DOPunchScale(Vector3.one * 0.2f, 0.25f, 6, 0.5f);

                KidGame.Audio.AudioManager.Instance?.PlayAnswerDropSfx();
                if (KidGame.Interface.GameFlowManager.Instance != null)
                {
                    KidGame.Interface.GameFlowManager.Instance.RegisterCorrectAnswer();
                }

                _onCorrect?.Invoke();
                return true;
            }
            else
            {
                if (KidGame.Interface.GameFlowManager.Instance != null)
                {
                    KidGame.Interface.GameFlowManager.Instance.RegisterMistake();
                }

                DOTween.Kill(transform);
                transform.DOShakePosition(0.3f, new Vector3(8f, 0f, 0f), 16, 90f, false, true);
                return false;
            }
        }

        private void EnsureNumberText(TMP_Text template)
        {
            if (numberText != null) return;

            GameObject txtGo = new GameObject("NumberText", typeof(RectTransform));
            txtGo.transform.SetParent(transform, false);
            var rt = txtGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = template != null ? template.fontSize : 64f;
            if (template != null && template.font != null) tmp.font = template.font;
            tmp.fontStyle = template != null ? template.fontStyle : FontStyles.Bold;
            tmp.raycastTarget = false;
            numberText = tmp;
        }

        private static bool ColorsApproximatelyEqual(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.02f &&
                   Mathf.Abs(a.g - b.g) < 0.02f &&
                   Mathf.Abs(a.b - b.b) < 0.02f &&
                   Mathf.Abs(a.a - b.a) < 0.02f;
        }
    }
}
