using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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

                Image img = parent.GetComponentInChildren<Image>(true);
                if (img == null && patternItemPrefab != null)
                {
                    GameObject itemGo = Instantiate(patternItemPrefab, parent);
                    itemGo.name = patternItemPrefab.name;
                    itemGo.transform.localScale = Vector3.one;

                    var rt = itemGo.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchoredPosition = Vector2.zero;
                    }

                    img = itemGo.GetComponent<Image>();
                    if (img == null) img = itemGo.GetComponentInChildren<Image>(true);
                }

                if (img != null)
                {
                    img.color = sequenceColors[i];
                }
            }

            if (dropZone != null)
            {
                dropZone.Setup(expectedColorIndex, expectedColor, onAnswered);
            }
        }
    }
}
