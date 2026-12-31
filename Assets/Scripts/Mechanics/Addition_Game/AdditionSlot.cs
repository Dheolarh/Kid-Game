using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using KidGame.Mechanics.Counting;  

namespace KidGame.Mechanics.Addition
{
    public class AdditionSlot : MonoBehaviour
    {
        [Tooltip("Parent for the LEFT group of objects (GridLayoutGroup).")]
        [SerializeField] private Transform leftGrid;

        [Tooltip("Parent for the RIGHT group of objects (GridLayoutGroup).")]
        [SerializeField] private Transform rightGrid;

        [Tooltip("The answer drop target for this slot.")]
        [SerializeField] private AnswerDropZone dropZone;

        [Tooltip("The left sub-answer drop target (optional).")]
        [SerializeField] private AnswerDropZone leftDropZone;

        [Tooltip("The right sub-answer drop target (optional).")]
        [SerializeField] private AnswerDropZone rightDropZone;

        [Tooltip("The operator Image (+ or -) inside Object box. Auto-found if left empty.")]
        [SerializeField] private Image operatorImage;

        private Sprite _defaultPlusSprite;
        private bool _cachedDefaultSprite;

        public int CorrectSum { get; private set; }

        private void Awake()
        {
            EnsureOperatorImageCached();
        }

        private void EnsureOperatorImageCached()
        {
            if (operatorImage == null)
            {
                Transform opTf = transform.Find("Object box/Plus");
                if (opTf == null) opTf = transform.Find("Plus");
                if (opTf != null) operatorImage = opTf.GetComponent<Image>();
            }

            if (!_cachedDefaultSprite && operatorImage != null)
            {
                _defaultPlusSprite = operatorImage.sprite;
                _cachedDefaultSprite = true;
            }
        }

        private void ApplyOperatorVisual(bool isSubtraction, AdditionGameManager manager)
        {
            EnsureOperatorImageCached();
            if (operatorImage == null) return;

            if (isSubtraction && manager != null && manager.MinusOperatorSprite != null)
            {
                operatorImage.sprite = manager.MinusOperatorSprite;
            }
            else if (!isSubtraction && _defaultPlusSprite != null)
            {
                operatorImage.sprite = _defaultPlusSprite;
            }

            var opText = operatorImage.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (opText != null)
            {
                opText.text = isSubtraction ? "-" : "+";
            }
        }

        private Transform ActualLeftGrid => (leftGrid != null && leftGrid.Find("Objects") != null) ? leftGrid.Find("Objects") : leftGrid;
        private Transform ActualRightGrid => (rightGrid != null && rightGrid.Find("Objects") != null) ? rightGrid.Find("Objects") : rightGrid;

        /// <param name="leftPrefab">Object icon for the left grid.</param>
        /// <param name="leftCount">How many left objects to spawn (1–12).</param>
        /// <param name="rightPrefab">Object icon for the right grid.</param>
        /// <param name="rightCount">How many right objects to spawn (1–12).</param>
        /// <param name="manager">Owning manager — notified on correct answer.</param>
        private void ConfigureGrid(Transform gridTransform, float cellWidth = 100f, float cellHeight = 100f)
        {
            if (gridTransform == null) return;
            var gridComp = gridTransform.GetComponent<GridLayoutGroup>();
            if (gridComp != null)
            {
                gridComp.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridComp.constraintCount = 2; // Max 2 objects per row
                gridComp.cellSize = new Vector2(cellWidth, cellHeight);
            }
        }

        public void Setup(GameObject leftPrefab,  int leftCount,
                          GameObject rightPrefab, int rightCount,
                          AdditionGameManager manager,
                          bool isSubtraction = false,
                          Sprite leftSpriteOverride = null,
                          Sprite rightSpriteOverride = null)
        {
            CorrectSum = isSubtraction ? (leftCount - rightCount) : (leftCount + rightCount);
            ApplyOperatorVisual(isSubtraction, manager);
            ConfigureGrid(ActualLeftGrid, 100f);
            ConfigureGrid(ActualRightGrid, 100f);

            for (int i = 0; i < leftCount; i++)
            {
                var obj = ObjectCategoryThemeUtility.InstantiateItem(new ThemeObjectItem(leftPrefab, leftSpriteOverride), ActualLeftGrid);
                ForceSize(obj, 100f);
                var countingObj = obj.GetComponent<CountingObject>();
                if (countingObj == null) countingObj = obj.AddComponent<CountingObject>();
                countingObj.SetCountValue(0);
            }

            for (int i = 0; i < rightCount; i++)
            {
                var obj = ObjectCategoryThemeUtility.InstantiateItem(new ThemeObjectItem(rightPrefab, rightSpriteOverride), ActualRightGrid);
                ForceSize(obj, 100f);
                var countingObj = obj.GetComponent<CountingObject>();
                if (countingObj == null) countingObj = obj.AddComponent<CountingObject>();
                countingObj.SetCountValue(0);
            }

            bool countAddMode = manager.CountAddMode && leftDropZone != null && rightDropZone != null;
            if (countAddMode)
            {
                leftDropZone.gameObject.SetActive(true);
                rightDropZone.gameObject.SetActive(true);
                leftDropZone.Setup(leftCount, () => CheckAllAnswers(manager));
                rightDropZone.Setup(rightCount, () => CheckAllAnswers(manager));
            }
            else
            {
                if (leftDropZone != null) leftDropZone.gameObject.SetActive(false);
                if (rightDropZone != null) rightDropZone.gameObject.SetActive(false);
            }

            dropZone.Setup(CorrectSum, () => CheckAllAnswers(manager), () => {
                bool leftOk = leftDropZone == null || !leftDropZone.gameObject.activeSelf || leftDropZone.IsAnswered;
                bool rightOk = rightDropZone == null || !rightDropZone.gameObject.activeSelf || rightDropZone.IsAnswered;
                return leftOk && rightOk;
            });
            _leftCount = leftCount;
            _rightCount = rightCount;
            _countAddMode = countAddMode;
            _isSetup = true;

            AdjustHeights(leftCount, rightCount, countAddMode);
        }

        public void Setup(List<GameObject> leftDicePrefabs,
                          List<GameObject> rightDicePrefabs,
                          int leftSum, int rightSum,
                          AdditionGameManager manager,
                          bool isSubtraction = false)
        {
            Setup(leftDicePrefabs, rightDicePrefabs, null, null, leftSum, rightSum, manager, isSubtraction);
        }

        public void Setup(List<GameObject> leftDicePrefabs,
                          List<GameObject> rightDicePrefabs,
                          List<int> leftValues,
                          List<int> rightValues,
                          int leftSum, int rightSum,
                          AdditionGameManager manager,
                          bool isSubtraction = false)
        {
            var leftItems = new List<ThemeObjectItem>(leftDicePrefabs != null ? leftDicePrefabs.Count : 0);
            if (leftDicePrefabs != null)
            {
                foreach (var p in leftDicePrefabs) leftItems.Add(new ThemeObjectItem(p, null));
            }
            var rightItems = new List<ThemeObjectItem>(rightDicePrefabs != null ? rightDicePrefabs.Count : 0);
            if (rightDicePrefabs != null)
            {
                foreach (var p in rightDicePrefabs) rightItems.Add(new ThemeObjectItem(p, null));
            }
            Setup(leftItems, rightItems, leftValues, rightValues, leftSum, rightSum, manager, isSubtraction, false);
        }

        public void Setup(List<ThemeObjectItem> leftItems,
                          List<ThemeObjectItem> rightItems,
                          List<int> leftValues,
                          List<int> rightValues,
                          int leftSum, int rightSum,
                          AdditionGameManager manager,
                          bool isSubtraction = false,
                          bool isFingerMode = false)
        {
            CorrectSum = isSubtraction ? (leftSum - rightSum) : (leftSum + rightSum);
            ApplyOperatorVisual(isSubtraction, manager);
            bool isFinger = isFingerMode ||
                            (leftItems != null && leftItems.Count > 0 && leftItems[0].prefab != null &&
                             leftItems[0].prefab.name.IndexOf("finger", System.StringComparison.OrdinalIgnoreCase) >= 0) ||
                            (rightItems != null && rightItems.Count > 0 && rightItems[0].prefab != null &&
                             rightItems[0].prefab.name.IndexOf("finger", System.StringComparison.OrdinalIgnoreCase) >= 0);

            float cellWidth = isFinger ? 135f : 160f;
            float cellHeight = isFinger ? 210f : 160f;

            ConfigureGrid(ActualLeftGrid, cellWidth, cellHeight);
            ConfigureGrid(ActualRightGrid, cellWidth, cellHeight);

            for (int i = 0; i < leftItems.Count; i++)
            {
                var obj = ObjectCategoryThemeUtility.InstantiateItem(leftItems[i], ActualLeftGrid);
                ForceSize(obj, cellWidth, cellHeight);
                var countingObj = obj.GetComponent<CountingObject>();
                if (countingObj == null) countingObj = obj.AddComponent<CountingObject>();
                countingObj.SetCountValue(0);
            }

            for (int i = 0; i < rightItems.Count; i++)
            {
                var obj = ObjectCategoryThemeUtility.InstantiateItem(rightItems[i], ActualRightGrid);
                ForceSize(obj, cellWidth, cellHeight);
                var countingObj = obj.GetComponent<CountingObject>();
                if (countingObj == null) countingObj = obj.AddComponent<CountingObject>();
                countingObj.SetCountValue(0);
            }

            bool countAddMode = manager.CountAddMode && leftDropZone != null && rightDropZone != null;
            if (countAddMode)
            {
                leftDropZone.gameObject.SetActive(true);
                rightDropZone.gameObject.SetActive(true);
                leftDropZone.Setup(leftSum, () => CheckAllAnswers(manager));
                rightDropZone.Setup(rightSum, () => CheckAllAnswers(manager));
            }
            else
            {
                if (leftDropZone != null) leftDropZone.gameObject.SetActive(false);
                if (rightDropZone != null) rightDropZone.gameObject.SetActive(false);
            }

            dropZone.Setup(CorrectSum, () => CheckAllAnswers(manager), () => {
                bool leftOk = leftDropZone == null || !leftDropZone.gameObject.activeSelf || leftDropZone.IsAnswered;
                bool rightOk = rightDropZone == null || !rightDropZone.gameObject.activeSelf || rightDropZone.IsAnswered;
                return leftOk && rightOk;
            });
            _leftCount = leftItems.Count;
            _rightCount = rightItems.Count;
            _countAddMode = countAddMode;
            _isSetup = true;

            AdjustHeights(leftItems.Count, rightItems.Count, countAddMode);
        }

        private void CheckAllAnswers(AdditionGameManager manager)
        {
            bool leftOk = leftDropZone == null || !leftDropZone.gameObject.activeSelf || leftDropZone.IsAnswered;
            bool rightOk = rightDropZone == null || !rightDropZone.gameObject.activeSelf || rightDropZone.IsAnswered;
            bool finalOk = dropZone.IsAnswered;

            if (leftOk && rightOk && finalOk)
            {
                manager.OnSlotAnswered();
            }
        }

        private int _leftCount = -1;
        private int _rightCount = -1;
        private bool _countAddMode;
        private bool _isSetup = false;
        private float _lastParentWidth = -1f;

        private float _initialSlotHeight = -1f;
        private float _initialObjectBoxHeight = -1f;

        private bool _isAdjusting;

        private void OnRectTransformDimensionsChange()
        {
            if (!_isSetup || _leftCount < 0 || _rightCount < 0 || _isAdjusting) return;
            if (!isActiveAndEnabled) return;

            var parentRt = transform.parent as RectTransform;
            if (parentRt == null) return;

            float parentWidth = parentRt.rect.width;
            if (parentWidth > 0f && Mathf.Abs(parentWidth - _lastParentWidth) > 0.1f)
            {
                _lastParentWidth = parentWidth;
                AdjustHeights(_leftCount, _rightCount, _countAddMode);
            }
        }

        private void CacheInitialHeights()
        {
            if (_initialSlotHeight < 0f)
            {
                var slotRt = transform as RectTransform;
                float rectHeight = slotRt != null ? slotRt.rect.height : 0f;

                var le = GetComponent<UnityEngine.UI.LayoutElement>();
                float leHeight = le != null ? le.preferredHeight : 0f;

                if (rectHeight > 0f) _initialSlotHeight = rectHeight;
                else if (leHeight > 0f) _initialSlotHeight = leHeight;
                else _initialSlotHeight = 190f; // fallback design height

                // The Object box base height should correspond to the slot height.
                // Since the prefab has a mismatched height of 438.892f, we force it to match the slot height.
                _initialObjectBoxHeight = _initialSlotHeight;
            }
        }

        private float GetColumnHeight(float maxGridHeight, bool countAddMode, AnswerDropZone dropZone)
        {
            if (countAddMode && dropZone != null && dropZone.gameObject.activeSelf)
            {
                var colLayout = dropZone.transform.parent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                float spacing = colLayout != null ? colLayout.spacing : 0f;
                float padding = colLayout != null ? (colLayout.padding.top + colLayout.padding.bottom) : 0f;
                
                var dropRt = dropZone.transform as RectTransform;
                float dropHeight = dropRt != null ? dropRt.rect.height : 70f;
                if (dropHeight <= 0f) dropHeight = 70f;
                
                return maxGridHeight + spacing + padding + dropHeight;
            }
            return maxGridHeight;
        }

        private void AdjustHeights(int leftCount, int rightCount, bool countAddMode)
        {
            _isAdjusting = true;
            try
            {
            var parentRt = transform.parent as RectTransform;
            if (parentRt != null)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
            }

            CacheInitialHeights();

            var aLeft = ActualLeftGrid;
            var aRight = ActualRightGrid;

            bool hasColumns = aLeft.parent != aRight.parent;

            // Force layout rebuild on parent container FIRST to resolve current widths immediately
            var rtObjectBox = (hasColumns ? aLeft.parent.parent : aLeft.parent) as RectTransform;
            if (rtObjectBox != null)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rtObjectBox);
            }

            float leftGridHeight = GetGridCalculatedHeight(aLeft, leftCount);
            float rightGridHeight = GetGridCalculatedHeight(aRight, rightCount);
            float maxGridHeight = Mathf.Max(leftGridHeight, rightGridHeight);

            float leftColHeight = hasColumns ? GetColumnHeight(maxGridHeight, countAddMode, leftDropZone) : maxGridHeight;
            float rightColHeight = hasColumns ? GetColumnHeight(maxGridHeight, countAddMode, rightDropZone) : maxGridHeight;
            float maxColHeight = Mathf.Max(leftColHeight, rightColHeight);

            // 1. Resize Object box (the parent container) FIRST
            if (rtObjectBox != null)
            {
                rtObjectBox.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, maxColHeight);
                var leObjectBox = rtObjectBox.GetComponent<UnityEngine.UI.LayoutElement>();
                if (leObjectBox == null) leObjectBox = rtObjectBox.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                leObjectBox.preferredHeight = maxColHeight;
            }

            // 2. Resize Grid Child Elements to the SAME maxGridHeight (aligns sub-answer drop zones)
            var rtLeft = aLeft as RectTransform;
            if (rtLeft != null) rtLeft.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, maxGridHeight);
            var leLeft = aLeft.GetComponent<UnityEngine.UI.LayoutElement>();
            if (leLeft == null) leLeft = aLeft.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            leLeft.preferredHeight = maxGridHeight;

            var rtRight = aRight as RectTransform;
            if (rtRight != null) rtRight.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, maxGridHeight);
            var leRight = aRight.GetComponent<UnityEngine.UI.LayoutElement>();
            if (leRight == null) leRight = aRight.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            leRight.preferredHeight = maxGridHeight;

            // 3. Resize Columns (if they exist)
            if (hasColumns)
            {
                var rtLeftCol = aLeft.parent as RectTransform;
                if (rtLeftCol != null) rtLeftCol.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, leftColHeight);
                var leLeftCol = aLeft.parent.GetComponent<UnityEngine.UI.LayoutElement>();
                if (leLeftCol == null) leLeftCol = aLeft.parent.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                leLeftCol.preferredHeight = leftColHeight;

                var rtRightCol = aRight.parent as RectTransform;
                if (rtRightCol != null) rtRightCol.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rightColHeight);
                var leRightCol = aRight.parent.GetComponent<UnityEngine.UI.LayoutElement>();
                if (leRightCol == null) leRightCol = aRight.parent.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                leRightCol.preferredHeight = rightColHeight;
            }

            // 4. Center and scale Plus symbol vertically
            Transform parentOfPlus = hasColumns ? aLeft.parent.parent : aLeft.parent;
            var plusTransform = parentOfPlus.Find("Plus") as RectTransform;
            if (plusTransform != null)
            {
                var min = plusTransform.anchorMin;
                var max = plusTransform.anchorMax;
                min.y = 0.5f;
                max.y = 0.5f;
                plusTransform.anchorMin = min;
                plusTransform.anchorMax = max;

                plusTransform.sizeDelta = new Vector2(plusTransform.sizeDelta.x, 80f);
                plusTransform.anchoredPosition = new Vector2(plusTransform.anchoredPosition.x, 0f);
            }

            // 5. Resize Slot Row
            var leSlot = GetComponent<UnityEngine.UI.LayoutElement>();
            if (leSlot == null) leSlot = gameObject.AddComponent<UnityEngine.UI.LayoutElement>();

            var layoutGroup = GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            float verticalPadding = layoutGroup != null ? (layoutGroup.padding.top + layoutGroup.padding.bottom) : 0f;

            float newSlotHeight = Mathf.Max(190f + verticalPadding, maxColHeight + verticalPadding);

            leSlot.preferredHeight = newSlotHeight;

            var slotRt = transform as RectTransform;
            if (slotRt != null)
            {
                slotRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, newSlotHeight);
            }
            }
            finally
            {
                _isAdjusting = false;
            }
        }

        private float GetGridCalculatedHeight(Transform gridTransform, int itemCount)
        {
            if (gridTransform == null) return 0f;
            var grid = gridTransform.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            if (grid == null) return 0f;

            int columns = 1;
            if (grid.constraint == UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount)
            {
                columns = grid.constraintCount;
            }
            else
            {
                var rectTransform = gridTransform as RectTransform;
                if (rectTransform != null)
                {
                    float width = rectTransform.rect.width;
                    if (width <= 0)
                    {
                        var current = rectTransform.parent as RectTransform;
                        while (current != null && current.rect.width <= 0)
                        {
                            current = current.parent as RectTransform;
                        }
                        if (current != null)
                        {
                            width = current.rect.width;
                            var parentLayout = rectTransform.parent.GetComponent<LayoutGroup>();
                            if (parentLayout != null)
                            {
                                width -= (parentLayout.padding.left + parentLayout.padding.right);
                            }
                        }
                    }
                    if (width <= 0)
                    {
                        width = UnityEngine.UI.LayoutUtility.GetPreferredWidth(rectTransform);
                        if (width <= 0) width = UnityEngine.UI.LayoutUtility.GetMinWidth(rectTransform);
                        if (width <= 0) width = 310f; // safe design fallback for new prefab variant
                    }
                    if (width > 0)
                    {
                        columns = Mathf.FloorToInt((width - grid.padding.horizontal + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x));
                    }
                }
            }
            if (columns < 1) columns = 1;

            int rows = Mathf.CeilToInt((float)itemCount / columns);
            if (rows < 1) rows = 1;

            return grid.padding.vertical + (rows * grid.cellSize.y) + ((rows - 1) * grid.spacing.y);
        }

        private static void SpawnObjects(GameObject prefab, int count, Transform parent)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnObject(prefab, parent);
            }
        }

        private static void SpawnObject(GameObject prefab, Transform parent)
        {
            var obj = Object.Instantiate(prefab, parent);

            var grid = parent != null ? parent.GetComponent<GridLayoutGroup>() : null;
            if (grid != null)
            {
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;
                grid.cellSize = new Vector2(150f, 150f);
            }

            ForceSize100(obj);

            // Tap animation — added automatically, no prefab changes needed
            var tapObj = obj.GetComponent<CountingObject>();
            if (tapObj == null) tapObj = obj.AddComponent<CountingObject>();
            tapObj.SetCountValue(0);
        }

        private static void ForceSize(GameObject obj, float width = 100f, float height = -1f)
        {
            if (obj == null) return;
            if (height < 0f) height = width;
            var rt = obj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(width, height);
            }
            var le = obj.GetComponent<LayoutElement>();
            if (le == null) le = obj.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            le.minWidth = width;
            le.minHeight = height;
        }

        private static void ForceSize100(GameObject obj)
        {
            ForceSize(obj, 100f);
        }
    }
}
