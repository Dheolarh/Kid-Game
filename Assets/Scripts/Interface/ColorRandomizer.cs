using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MPUIKIT;

namespace KidGame.Interface
{
    /// <summary>
    /// Selects a random color from a preset palette and applies it to registered Outline holders,
    /// specific Outlines, or Images.
    /// Overrides and disables ThemeColorBinder if both scripts are attached to the same GameObject.
    /// </summary>
    public class ColorRandomizer : MonoBehaviour
    {
        [Header("Target Slots (Same as Theme Color Binder)")]
        [Tooltip("GameObjects whose Outline components (including children) should be tinted with a random preset color.")]
        [SerializeField] private GameObject[] outlineHolders;

        [Tooltip("Specific Outline components to tint with a random preset color.")]
        [SerializeField] private Outline[] specificOutlines;

        [Tooltip("Specific MPImage components whose OutlineColor should be tinted with a random preset color.")]
        [SerializeField] private MPImage[] mpImageOutlines;

        [Tooltip("Image (or MPImage) components whose fill color should be tinted with a random preset color.")]
        [SerializeField] private Image[] images;

        [Tooltip("TextMeshPro text components whose color should be tinted with a random preset color.")]
        [SerializeField] private TMP_Text[] texts;

        [Header("Color Preset Palette")]
        [Tooltip("List of preset colors to pick randomly from.")]
        [SerializeField] private Color[] colorPresets = new Color[]
        {
            new Color(0.988f, 0.455f, 0.000f), // Orange
            new Color(0.584f, 0.337f, 1.000f), // Purple
            new Color(0.231f, 0.719f, 1.000f), // Blue
            new Color(0.322f, 0.839f, 0.463f), // Green
            new Color(0.868f, 0.143f, 0.636f), // Pink
            new Color(0.067f, 0.804f, 0.737f), // Teal
            new Color(0.950f, 0.300f, 0.250f), // Coral Red
            new Color(0.960f, 0.720f, 0.100f)  // Golden Yellow
        };

        [Header("Settings")]
        [Tooltip("If true, picks a new random color every time this GameObject is enabled.")]
        [SerializeField] private bool randomizeOnEnable = true;

        [Tooltip("If true, disables any ThemeColorBinder attached to this GameObject so it does not overwrite the random color.")]
        [SerializeField] private bool overrideThemeBinder = true;

        public Color CurrentColor => _currentColor;
        private Color _currentColor = Color.white;
        private Coroutine _flashCoroutine;

        private void Awake()
        {
            CheckAndOverrideThemeBinder();
        }

        private void OnEnable()
        {
            CheckAndOverrideThemeBinder();
            if (randomizeOnEnable)
            {
                ApplyRandomColor();
            }
        }

        private void Start()
        {
            CheckAndOverrideThemeBinder();
            ApplyRandomColor();
        }

        /// <summary>
        /// Disables ThemeColorBinder on the same GameObject if present.
        /// </summary>
        public void CheckAndOverrideThemeBinder()
        {
            if (!overrideThemeBinder) return;

            var binder = GetComponent<ThemeColorBinder>();
            if (binder != null && binder.enabled)
            {
                binder.enabled = false;
                Debug.Log($"[ColorRandomizer] Disabled ThemeColorBinder on '{gameObject.name}' to override theme color with random preset color.");
            }
        }

        /// <summary>
        /// Selects a random color from colorPresets and applies it to outlineHolders, specificOutlines, and images.
        /// </summary>
        public void ApplyRandomColor()
        {
            if (colorPresets == null || colorPresets.Length == 0) return;

            Color chosenColor = colorPresets[Random.Range(0, colorPresets.Length)];
            ApplyColor(chosenColor);
        }

        /// <summary>
        /// Applies a specific color to all assigned target slots.
        /// </summary>
        public void ApplyColor(Color targetColor)
        {
            _currentColor = targetColor;

            // 1. Tint outlines inside registered GameObjects / children
            if (outlineHolders != null)
            {
                foreach (var holder in outlineHolders)
                {
                    if (holder != null)
                    {
                        var foundOutlines = holder.GetComponentsInChildren<Outline>(true);
                        foreach (var outline in foundOutlines)
                        {
                            if (outline != null)
                            {
                                outline.effectColor = targetColor;
                            }
                        }

                        var foundMpImages = holder.GetComponentsInChildren<MPImage>(true);
                        foreach (var mpImg in foundMpImages)
                        {
                            if (mpImg != null && mpImg.OutlineWidth > 0f)
                            {
                                mpImg.OutlineColor = targetColor;
                            }
                        }
                    }
                }
            }

            // 2. Tint specific outlines
            if (specificOutlines != null)
            {
                foreach (var outline in specificOutlines)
                {
                    if (outline != null)
                    {
                        outline.effectColor = targetColor;
                    }
                }
            }

            // 2b. Tint specific MPImage outlines
            if (mpImageOutlines != null)
            {
                foreach (var mpImg in mpImageOutlines)
                {
                    if (mpImg != null)
                    {
                        mpImg.OutlineColor = targetColor;
                    }
                }
            }

            // 3. Tint images
            if (images != null)
            {
                foreach (var img in images)
                {
                    if (img != null)
                    {
                        img.color = targetColor;
                    }
                }
            }

            // 4. Tint texts
            if (texts != null)
            {
                foreach (var txt in texts)
                {
                    if (txt != null)
                    {
                        txt.color = targetColor;
                    }
                }
            }
        }

        /// <summary>
        /// Flashes the outlines red and vibrates/shakes the slot to give immediate visual feedback on a wrong drop.
        /// </summary>
        public void FlashWrongMismatch(float duration = 0.4f, float magnitude = 10f)
        {
            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
            }
            _flashCoroutine = StartCoroutine(FlashWrongCoroutine(duration, magnitude));
        }

        private System.Collections.IEnumerator FlashWrongCoroutine(float duration, float magnitude)
        {
            Color originalColor = _currentColor;
            Color redFlashColor = new Color(0.95f, 0.2f, 0.2f, 1f);

            ApplyOutlineColorOnly(redFlashColor);

            RectTransform rt = GetComponent<RectTransform>();
            Vector2 originalPos = rt != null ? rt.anchoredPosition : Vector2.zero;
            Vector3 originalLocalPos = transform.localPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float decay = 1f - (elapsed / duration);
                float xOffset = Random.Range(-1f, 1f) * magnitude * decay;
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(originalPos.x + xOffset, originalPos.y);
                }
                else
                {
                    transform.localPosition = new Vector3(originalLocalPos.x + xOffset, originalLocalPos.y, originalLocalPos.z);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (rt != null) rt.anchoredPosition = originalPos;
            else transform.localPosition = originalLocalPos;

            ApplyOutlineColorOnly(originalColor);
            _flashCoroutine = null;
        }

        private void ApplyOutlineColorOnly(Color targetColor)
        {
            if (outlineHolders != null)
            {
                foreach (var holder in outlineHolders)
                {
                    if (holder != null)
                    {
                        var foundOutlines = holder.GetComponentsInChildren<Outline>(true);
                        foreach (var outline in foundOutlines)
                        {
                            if (outline != null) outline.effectColor = targetColor;
                        }

                        var foundMpImages = holder.GetComponentsInChildren<MPImage>(true);
                        foreach (var mpImg in foundMpImages)
                        {
                            if (mpImg != null && mpImg.OutlineWidth > 0f) mpImg.OutlineColor = targetColor;
                        }
                    }
                }
            }

            if (specificOutlines != null)
            {
                foreach (var outline in specificOutlines)
                {
                    if (outline != null) outline.effectColor = targetColor;
                }
            }

            if (mpImageOutlines != null)
            {
                foreach (var mpImg in mpImageOutlines)
                {
                    if (mpImg != null) mpImg.OutlineColor = targetColor;
                }
            }

            var selfOutlines = GetComponentsInChildren<Outline>(true);
            foreach (var outline in selfOutlines)
            {
                if (outline != null) outline.effectColor = targetColor;
            }
        }
    }
}
