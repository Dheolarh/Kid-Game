using System;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Mechanics.Counting;

namespace KidGame.Mechanics.HowMany
{
    public class HowManySlot : MonoBehaviour
    {
        [Tooltip("The Image displaying the target object to count (Picture/Image).")]
        [SerializeField] private Image objectPreviewImage;

        [Tooltip("The AnswerDropZone where the player drops the count card.")]
        [SerializeField] private AnswerDropZone dropZone;

        public int CorrectCount { get; private set; }
        public bool IsAnswered { get; private set; }

        private void Awake()
        {
            if (objectPreviewImage == null)
            {
                Transform pic = transform.Find("Picture/Image");
                if (pic != null) objectPreviewImage = pic.GetComponent<Image>();
            }

            if (dropZone == null)
            {
                dropZone = GetComponentInChildren<AnswerDropZone>(true);
                if (dropZone == null)
                {
                    Transform ans = transform.Find("Answer/MPImage");
                    if (ans == null) ans = transform.Find("Answer");
                    if (ans != null)
                    {
                        dropZone = ans.gameObject.AddComponent<AnswerDropZone>();
                    }
                }
            }
        }

        public void Setup(Sprite previewSprite, int expectedCount, Action onAnswered)
        {
            CorrectCount = expectedCount;
            IsAnswered = false;

            if (objectPreviewImage != null)
            {
                objectPreviewImage.sprite = previewSprite;
                objectPreviewImage.preserveAspect = true;
                objectPreviewImage.enabled = (previewSprite != null);
            }

            if (dropZone != null)
            {
                dropZone.Setup(expectedCount, () =>
                {
                    IsAnswered = true;
                    onAnswered?.Invoke();
                }, showHint: false);
            }
        }
    }
}
