using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace KidGame.Mechanics.Addition
{
    [RequireComponent(typeof(RectTransform))]
    public class MinusCountItem : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private Image objectImage;
        [SerializeField] private GameObject minusedOverlay;

        private Func<bool> _canCrossOut;
        private Action _onCrossedOut;

        public bool IsCrossedOut { get; private set; }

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
            if (objectImage == null)
            {
                objectImage = GetComponent<Image>();
                if (objectImage == null) objectImage = GetComponentInChildren<Image>(true);
            }

            if (minusedOverlay == null)
            {
                Transform minTf = transform.Find("minused");
                if (minTf != null) minusedOverlay = minTf.gameObject;
            }
        }

        public void Setup(Sprite sprite, Func<bool> canCrossOut, Action onCrossedOut)
        {
            CacheReferences();
            _canCrossOut = canCrossOut;
            _onCrossedOut = onCrossedOut;
            IsCrossedOut = false;

            if (objectImage != null)
            {
                if (sprite != null) objectImage.sprite = sprite;
                Color c = objectImage.color;
                c.a = 1f;
                objectImage.color = c;
                objectImage.preserveAspect = true;
                objectImage.raycastTarget = true;
            }

            if (minusedOverlay != null)
            {
                minusedOverlay.SetActive(false);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            DOTween.Kill(transform);
            transform.localScale = Vector3.one;
            transform.DOPunchScale(Vector3.one * 0.25f, 0.22f, 6, 0.5f);
            KidGame.Audio.AudioManager.Instance?.PlayCountObjectSfx();

            if (!IsCrossedOut && _canCrossOut != null && _canCrossOut())
            {
                IsCrossedOut = true;
                if (objectImage != null)
                {
                    Color c = objectImage.color;
                    c.a = 0.41f;
                    objectImage.color = c;
                }
                if (minusedOverlay != null)
                {
                    minusedOverlay.SetActive(true);
                    minusedOverlay.transform.localScale = Vector3.zero;
                    minusedOverlay.transform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack);
                }
                _onCrossedOut?.Invoke();
            }
        }
    }
}
