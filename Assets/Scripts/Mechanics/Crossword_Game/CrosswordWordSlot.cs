using UnityEngine;
using TMPro;
using DG.Tweening;

namespace KidGame.Mechanics.Crossword
{
    public class CrosswordWordSlot : MonoBehaviour
    {
        [SerializeField] private TMP_Text wordText;

        public string Word { get; private set; }
        public bool IsFound { get; private set; }
        public TMP_Text WordText => wordText;

        private Color _defaultTextColor;
        private bool _cachedColor;

        private void Awake()
        {
            CacheText();
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
        }

        private void CacheText()
        {
            if (wordText == null) wordText = GetComponentInChildren<TMP_Text>(true);
            if (!_cachedColor && wordText != null)
            {
                _defaultTextColor = wordText.color;
                _cachedColor = true;
            }
        }

        public void Setup(string word)
        {
            CacheText();
            Word = word;
            IsFound = false;

            if (wordText != null)
            {
                wordText.text = word;
                wordText.fontStyle &= ~FontStyles.Strikethrough;
                wordText.color = _defaultTextColor;
            }
        }

        public void MarkFound(Color highlightColor)
        {
            if (IsFound) return;
            IsFound = true;

            if (wordText != null)
            {
                wordText.fontStyle |= FontStyles.Strikethrough;
                wordText.color = new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0.7f);
            }

            DOTween.Kill(transform);
            transform.localScale = Vector3.one;
            transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 6, 0.5f);
        }
    }
}
