using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using MPUIKIT;
using KidGame.Interface;

namespace KidGame.Mechanics.Sequence
{
    [RequireComponent(typeof(CanvasGroup))]
    public class SequenceAnswerCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image circleImage;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private float dragOffsetY = 40f;
        [SerializeField] private float dragScaleMultiplier = 1.08f;
        [SerializeField] private float returnDuration = 0.18f;

        private Canvas _cachedCanvas;
        private CanvasGroup _canvasGroup;
        private Transform _homeParent;
        private int _homeSiblingIndex;
        private Vector3 _homeWorldPosition;
        private Vector3 _initialLocalScale;
        private ScrollRect _activeScrollRect;
        private bool _isScrolling;
        private bool _isAccepted;

        private int _remainingUses = 1;

        public int ColorIndex { get; private set; }
        public Color CardColor { get; private set; }
        public int NumberValue { get; private set; }
        public bool IsNumberMode { get; private set; }
        public TMP_Text LabelText => labelText;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            CacheReferences();
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
        }

        private void CacheReferences()
        {
            if (circleImage == null)
            {
                circleImage = GetComponent<Image>();
                if (circleImage == null) circleImage = GetComponentInChildren<Image>(true);
            }

            if (labelText == null)
            {
                labelText = GetComponentInChildren<TMP_Text>(true);
            }
        }

        public void Setup(int colorIndex, Color color, int remainingUses = 1)
        {
            CacheReferences();
            IsNumberMode = false;
            _isAccepted = false;
            ColorIndex = colorIndex;
            CardColor = color;
            _remainingUses = Mathf.Max(1, remainingUses);

            // In Color Mode, prevent ColorRandomizer from overwriting the exact sequence color
            var randomizer = GetComponent<ColorRandomizer>();
            if (randomizer != null) randomizer.enabled = false;

            if (circleImage is MPImage mpImg)
            {
                mpImg.StrokeWidth = 0f;
            }

            if (circleImage != null)
            {
                circleImage.color = color;
                circleImage.raycastTarget = true;
            }

            if (labelText != null)
            {
                labelText.gameObject.SetActive(false);
            }
        }

        public void SetupNumber(int numberValue)
        {
            CacheReferences();
            IsNumberMode = true;
            _isAccepted = false;
            NumberValue = numberValue;

            if (circleImage is MPImage mpImg)
            {
                mpImg.StrokeWidth = 5f;
            }

            if (circleImage != null)
            {
                circleImage.raycastTarget = true;
            }

            if (labelText != null)
            {
                labelText.gameObject.SetActive(true);
                labelText.text = numberValue.ToString();
            }

            // Let ColorRandomizer pick a random color if attached
            var randomizer = GetComponent<ColorRandomizer>();
            if (randomizer != null)
            {
                randomizer.enabled = true;
                randomizer.ApplyRandomColor();
                CardColor = randomizer.CurrentColor;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_isAccepted) return;
            DOTween.Kill(transform);

            if (Mathf.Abs(eventData.delta.x) > Mathf.Abs(eventData.delta.y) * 1.2f)
            {
                var sr = GetComponentInParent<ScrollRect>();
                if (sr != null && sr.horizontal)
                {
                    _isScrolling = true;
                    _activeScrollRect = sr;
                    _activeScrollRect.OnBeginDrag(eventData);
                    return;
                }
            }

            _isScrolling = false;
            _homeParent = transform.parent;
            _homeSiblingIndex = transform.GetSiblingIndex();
            _homeWorldPosition = transform.position;
            _initialLocalScale = transform.localScale;

            if (_cachedCanvas == null)
            {
                _cachedCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            }

            Transform root = _cachedCanvas != null ? _cachedCanvas.transform : _homeParent;
            transform.SetParent(root, worldPositionStays: true);
            _canvasGroup.blocksRaycasts = false;
            transform.DOScale(_initialLocalScale * dragScaleMultiplier, 0.12f).SetEase(Ease.OutSine);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isAccepted) return;

            if (_isScrolling && _activeScrollRect != null)
            {
                _activeScrollRect.OnDrag(eventData);
                return;
            }

            if (_cachedCanvas == null)
            {
                _cachedCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            }

            Camera cam = (_cachedCanvas != null && _cachedCanvas.renderMode == RenderMode.ScreenSpaceCamera)
                ? _cachedCanvas.worldCamera : null;

            Vector2 screenPoint = new Vector2(eventData.position.x, eventData.position.y + dragOffsetY);
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                transform.parent as RectTransform, screenPoint, cam, out Vector3 worldPos))
            {
                transform.position = new Vector3(worldPos.x, worldPos.y, transform.position.z);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_isAccepted) return;

            if (_isScrolling && _activeScrollRect != null)
            {
                _activeScrollRect.OnEndDrag(eventData);
                _isScrolling = false;
                _activeScrollRect = null;
                return;
            }

            bool accepted = false;
            float dragDistance = Vector2.Distance(eventData.position, eventData.pressPosition);
            if (dragDistance >= 40f)
            {
                var zone = FindDropZoneAtCardCenter();
                if (zone != null)
                {
                    accepted = zone.TryAccept(this);
                }
            }

            _canvasGroup.blocksRaycasts = true;

            if (accepted)
            {
                _remainingUses--;
                if (IsNumberMode || _remainingUses <= 0)
                {
                    _isAccepted = true;
                    gameObject.SetActive(false);
                    return;
                }
            }

            ReturnHome();
        }

        private SequenceDropZone FindDropZoneAtCardCenter()
        {
            if (_cachedCanvas == null)
            {
                _cachedCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
            }

            Camera cam = (_cachedCanvas != null && _cachedCanvas.renderMode == RenderMode.ScreenSpaceCamera)
                ? _cachedCanvas.worldCamera : null;

            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(cam, transform.position);

            if (_homeParent != null)
            {
                var homeRt = _homeParent as RectTransform;
                if (homeRt != null && RectTransformUtility.RectangleContainsScreenPoint(homeRt, screenPos, cam))
                {
                    return null;
                }
            }

            var fakeEvent = new PointerEventData(EventSystem.current) { position = screenPos };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(fakeEvent, results);

            foreach (var r in results)
            {
                var zone = r.gameObject.GetComponent<SequenceDropZone>();
                if (zone == null) zone = r.gameObject.GetComponentInParent<SequenceDropZone>();
                if (zone != null && !zone.IsAnswered && zone.gameObject.activeInHierarchy)
                {
                    return zone;
                }
            }

            var allZones = FindObjectsByType<SequenceDropZone>(FindObjectsSortMode.None);
            foreach (var zone in allZones)
            {
                if (zone == null || zone.IsAnswered || !zone.gameObject.activeInHierarchy) continue;
                var zoneRt = zone.transform as RectTransform;
                if (zoneRt != null && RectTransformUtility.RectangleContainsScreenPoint(zoneRt, screenPos, cam))
                {
                    return zone;
                }
            }

            return null;
        }

        private void ReturnHome()
        {
            transform.DOScale(_initialLocalScale, returnDuration).SetEase(Ease.OutCubic);
            transform.DOMove(_homeWorldPosition, returnDuration)
                .SetEase(Ease.OutCubic)
                .OnComplete(() =>
                {
                    if (_homeParent != null)
                    {
                        transform.SetParent(_homeParent, worldPositionStays: false);
                        transform.SetSiblingIndex(_homeSiblingIndex);
                        transform.localScale = _initialLocalScale;
                    }
                });
        }
    }
}
