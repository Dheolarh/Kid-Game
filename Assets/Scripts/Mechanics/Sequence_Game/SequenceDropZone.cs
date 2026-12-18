using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace KidGame.Mechanics.Sequence
{
    public class SequenceDropZone : MonoBehaviour
    {
        [SerializeField] private Image targetImage;

        private int _expectedColorIndex;
        private Color _expectedColor;
        private Action _onCorrect;
        private Color _initialColor;
        private bool _cachedInitialColor;

        public bool IsAnswered { get; private set; }

        private void Awake()
        {
            CacheTargetImage();
        }

        private void CacheTargetImage()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
                if (targetImage == null) targetImage = GetComponentInChildren<Image>(true);
            }

            if (!_cachedInitialColor && targetImage != null)
            {
                _initialColor = targetImage.color;
                _cachedInitialColor = true;
            }
        }

        public void Setup(int expectedColorIndex, Color expectedColor, Action onCorrect)
        {
            CacheTargetImage();
            _expectedColorIndex = expectedColorIndex;
            _expectedColor = expectedColor;
            _onCorrect = onCorrect;
            IsAnswered = false;

            if (targetImage != null)
            {
                targetImage.color = _initialColor;
            }
        }

        public bool TryAccept(SequenceAnswerCard card)
        {
            if (card == null || IsAnswered) return false;

            if (card.ColorIndex == _expectedColorIndex || ColorsApproximatelyEqual(card.CardColor, _expectedColor))
            {
                IsAnswered = true;

                if (targetImage != null)
                {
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

        private static bool ColorsApproximatelyEqual(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.02f &&
                   Mathf.Abs(a.g - b.g) < 0.02f &&
                   Mathf.Abs(a.b - b.b) < 0.02f &&
                   Mathf.Abs(a.a - b.a) < 0.02f;
        }
    }
}
