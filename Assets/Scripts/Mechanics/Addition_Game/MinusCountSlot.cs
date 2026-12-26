using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KidGame.Mechanics.Counting;

namespace KidGame.Mechanics.Addition
{
    public class MinusCountSlot : MonoBehaviour
    {
        [Tooltip("Grid container where objects minused items spawn (Question/Objects/Grid).")]
        [SerializeField] private Transform objectsGrid;

        [Tooltip("Text displaying the subtraction equation e.g. '5 - 3' (Question/Numbers/Text (TMP)).")]
        [SerializeField] private TMP_Text equationText;

        [Tooltip("Drop zone for the remaining count answer (Answer Area/Image).")]
        [SerializeField] private AnswerDropZone dropZone;

        private int _totalCount;
        private int _subtractCount;
        private int _crossedCount;
        private readonly List<MinusCountItem> _items = new List<MinusCountItem>();

        public int CorrectAnswer { get; private set; }

        private void Awake()
        {
            AutoDiscoverReferences();
        }

        private void AutoDiscoverReferences()
        {
            if (objectsGrid == null)
            {
                Transform tf = transform.Find("Question/Objects/Grid");
                if (tf != null) objectsGrid = tf;
            }

            if (equationText == null)
            {
                Transform tf = transform.Find("Question/Numbers/Text (TMP)");
                if (tf != null) equationText = tf.GetComponent<TMP_Text>();
                if (equationText == null) equationText = GetComponentInChildren<TMP_Text>(true);
            }

            if (dropZone == null)
            {
                Transform tf = transform.Find("Answer Area/Image");
                if (tf == null) tf = transform.Find("Answer Area");
                if (tf != null)
                {
                    dropZone = tf.GetComponent<AnswerDropZone>();
                    if (dropZone == null) dropZone = tf.gameObject.AddComponent<AnswerDropZone>();
                }
                else
                {
                    dropZone = GetComponentInChildren<AnswerDropZone>(true);
                }
            }
        }

        public void Setup(Sprite objectSprite, int totalCount, int subtractCount, GameObject itemPrefab, AdditionGameManager manager)
        {
            AutoDiscoverReferences();

            _totalCount = totalCount;
            _subtractCount = Mathf.Clamp(subtractCount, 0, totalCount);
            _crossedCount = 0;
            CorrectAnswer = _totalCount - _subtractCount;

            if (equationText != null)
            {
                equationText.text = $"{_totalCount} - {_subtractCount}";
            }

            if (objectsGrid != null)
            {
                for (int i = objectsGrid.childCount - 1; i >= 0; i--)
                {
                    Transform child = objectsGrid.GetChild(i);
                    child.SetParent(null);
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
            _items.Clear();

            if (itemPrefab != null && objectsGrid != null)
            {
                for (int i = 0; i < _totalCount; i++)
                {
                    GameObject go = Instantiate(itemPrefab, objectsGrid);
                    go.transform.localScale = Vector3.one;

                    var item = go.GetComponent<MinusCountItem>();
                    if (item == null) item = go.AddComponent<MinusCountItem>();
                    item.Setup(objectSprite, () => _crossedCount < _subtractCount, OnItemCrossedOut);
                    _items.Add(item);
                }
            }

            if (dropZone != null)
            {
                dropZone.Setup(CorrectAnswer, () => manager.OnSlotAnswered(), () => _crossedCount >= _subtractCount);
            }
        }

        private void OnItemCrossedOut()
        {
            _crossedCount++;
        }
    }
}
