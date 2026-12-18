using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace KidGame.Mechanics.Sequence
{
    [RequireComponent(typeof(CanvasGroup))]
    public class SequenceAnswerCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image circleImage;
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

        public int ColorIndex { get; private set; }
        public Color CardColor { get; private set; }

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (circleImage == null)
            {
                circleImage = GetComponent<Image>();
                if (circleImage == null) circleImage = GetComponentInChildren<Image>(true);
            }
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
        }

        public void Setup(int colorIndex, Color color)
        {
            ColorIndex = colorIndex;
            CardColor = color;

            if (circleImage == null)
            {
                circleImage = GetComponent<Image>();
                if (circleImage == null) circleImage = GetComponentInChildren<Image>(true);
            }

            if (circleImage != null)
            {
                circleImage.color = color;
                circleImage.raycastTarget = true;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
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
            if (_isScrolling && _activeScrollRect != null)
            {
                _activeScrollRect.OnEndDrag(eventData);
                _isScrolling = false;
                _activeScrollRect = null;
                return;
            }

            float dragDistance = Vector2.Distance(eventData.position, eventData.pressPosition);
            if (dragDistance >= 40f)
            {
                var zone = FindDropZoneAtCardCenter();
                if (zone != null)
                {
                    zone.TryAccept(this);
                }
            }

            _canvasGroup.blocksRaycasts = true;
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

            // Exclude if card center is still inside the tray container
            if (_homeParent != null)
            {
                var homeRt = _homeParent as RectTransform;
                if (homeRt != null && RectTransformUtility.RectangleContainsScreenPoint(homeRt, screenPos, cam))
                {
                    return null;
                }
            }

            // 1. UI Raycast at card's visual center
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

            // 2. Fallback bounds check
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
