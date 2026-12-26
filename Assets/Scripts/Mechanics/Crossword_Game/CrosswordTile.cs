using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;

namespace KidGame.Mechanics.Crossword
{
    public class CrosswordTile : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text letterText;

        private CrosswordGameManager _manager;
        private Color _defaultColor;
        private bool _isFound;
        private Color _foundColor;

        public int Row { get; private set; }
        public int Col { get; private set; }
        public char Letter { get; private set; }
        public bool IsFound => _isFound;

        private void Awake()
        {
            CacheReferences();
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
        }

        private void CacheReferences()
        {
            if (backgroundImage == null) backgroundImage = GetComponent<Image>();
            if (letterText == null) letterText = GetComponentInChildren<TMP_Text>(true);
        }

        public void Setup(int row, int col, char letter, Color defaultColor, CrosswordGameManager manager)
        {
            CacheReferences();
            Row = row;
            Col = col;
            Letter = letter;
            _defaultColor = defaultColor;
            _manager = manager;
            _isFound = false;

            if (letterText != null)
            {
                letterText.text = letter.ToString();
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = _defaultColor;
                backgroundImage.raycastTarget = true;
            }
        }

        public void SetSelected(bool selected, Color selectedColor)
        {
            if (backgroundImage == null) return;

            if (selected)
            {
                backgroundImage.color = selectedColor;
                DOTween.Kill(transform);
                transform.localScale = Vector3.one * 1.08f;
            }
            else
            {
                backgroundImage.color = _isFound ? _foundColor : _defaultColor;
                DOTween.Kill(transform);
                transform.localScale = Vector3.one;
            }
        }

        public void MarkFound(Color foundColor)
        {
            _isFound = true;
            _foundColor = foundColor;

            if (backgroundImage != null)
            {
                backgroundImage.color = foundColor;
            }

            DOTween.Kill(transform);
            transform.localScale = Vector3.one;
            transform.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.5f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _manager?.BeginSelection(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _manager?.UpdateSelection(this);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _manager?.EndSelection();
        }
    }
}
