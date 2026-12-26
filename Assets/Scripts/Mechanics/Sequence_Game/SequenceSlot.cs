using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MPUIKIT;
using KidGame.Interface;

namespace KidGame.Mechanics.Sequence
{
    public class SequenceSlot : MonoBehaviour
    {
        [Tooltip("Ordered Pattern Parent transforms (auto-discovered if empty).")]
        [SerializeField] private List<Transform> patternParents = new List<Transform>();

        [Tooltip("The Answer Pattern drop zone at the end of the row.")]
        [SerializeField] private SequenceDropZone dropZone;

        public bool IsAnswered => dropZone != null && dropZone.IsAnswered;

        private void Awake()
        {
            AutoDiscoverChildren();
        }

        private void AutoDiscoverChildren()
        {
            if (patternParents == null || patternParents.Count == 0)
            {
                patternParents = new List<Transform>();
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform child = transform.GetChild(i);
                    if (child.name.IndexOf("Pattern Parent", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        patternParents.Add(child);
                    }
                }
            }

            if (dropZone == null)
            {
                dropZone = GetComponentInChildren<SequenceDropZone>(true);
                if (dropZone == null)
                {
                    Transform ansTf = transform.Find("Answer Pattern");
                    if (ansTf != null)
                    {
                        dropZone = ansTf.gameObject.AddComponent<SequenceDropZone>();
                    }
                }
            }
        }

        public void Setup(Color[] sequenceColors, int expectedColorIndex, Color expectedColor, GameObject patternItemPrefab, Action onAnswered)
        {
            AutoDiscoverChildren();

            for (int i = 0; i < patternParents.Count; i++)
            {
                Transform parent = patternParents[i];
                if (parent == null || sequenceColors == null || i >= sequenceColors.Length) continue;

                Image img = GetOrCreatePatternImage(parent, patternItemPrefab);
                if (img != null)
                {
                    if (img is MPImage mpImg) mpImg.StrokeWidth = 0f;
                    img.color = sequenceColors[i];

                    var binder = img.GetComponentInParent<ThemeColorBinder>();
                    if (binder != null && binder.gameObject == img.gameObject) binder.enabled = false;

                    var txt = img.GetComponentInChildren<TMP_Text>(true);
                    if (txt != null) txt.gameObject.SetActive(false);
                }
            }

            if (dropZone != null)
            {
                dropZone.Setup(expectedColorIndex, expectedColor, onAnswered);
            }
        }

        public void SetupNumber(int[] sequenceNumbers, Color[] sequenceColors, int expectedNumber, Color expectedColor, GameObject patternItemPrefab, Action onAnswered)
        {
            AutoDiscoverChildren();

            for (int i = 0; i < patternParents.Count; i++)
            {
                Transform parent = patternParents[i];
                if (parent == null || sequenceNumbers == null || i >= sequenceNumbers.Length) continue;

                Color itemColor = (sequenceColors != null && i < sequenceColors.Length) ? sequenceColors[i] : expectedColor;

                Image img = GetOrCreatePatternImage(parent, patternItemPrefab);
                if (img != null)
                {
                    var binder = img.GetComponent<ThemeColorBinder>();
                    if (binder != null) binder.enabled = false;

                    if (img is MPImage mpImg) mpImg.StrokeWidth = 5f;
                    img.color = itemColor;

                    var txt = img.GetComponentInChildren<TMP_Text>(true);
                    if (txt != null)
                    {
                        txt.gameObject.SetActive(true);
                        txt.text = sequenceNumbers[i].ToString();
                        txt.color = itemColor;
                    }
                }
            }

            if (dropZone != null)
            {
                dropZone.SetupNumber(expectedNumber, expectedColor, onAnswered);
            }
        }

        private static Image GetOrCreatePatternImage(Transform parent, GameObject patternItemPrefab)
        {
            Image img = parent.GetComponentInChildren<Image>(true);
            if (img == null && patternItemPrefab != null)
            {
                GameObject itemGo = Instantiate(patternItemPrefab, parent);
                itemGo.name = patternItemPrefab.name;
                itemGo.transform.localScale = Vector3.one;

                var rt = itemGo.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;

                img = itemGo.GetComponent<Image>();
                if (img == null) img = itemGo.GetComponentInChildren<Image>(true);
            }
            return img;
        }
    }
}
