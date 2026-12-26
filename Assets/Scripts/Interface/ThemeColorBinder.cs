using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MPUIKIT;

namespace KidGame.Interface
{
    /// <summary>
    /// Attach this component to any UI prefabs (like answer slots, buttons, or frames)
    /// to dynamically colorize them with the active theme color when they are spawned.
    /// </summary>
    public class ThemeColorBinder : MonoBehaviour
    {
        [Tooltip("GameObjects whose Outline components or outlined MPImage components (including children) should be tinted with the active theme color.")]
        [SerializeField] private GameObject[] outlineHolders;

        [Tooltip("Specific Outline components to tint with the active theme color.")]
        [SerializeField] private Outline[] specificOutlines;

        [Tooltip("Specific MPImage components whose OutlineColor should be tinted with the active theme color.")]
        [SerializeField] private MPImage[] mpImageOutlines;

        [Tooltip("Image (or MPImage) components whose fill color should be tinted with the active theme color.")]
        [SerializeField] private Image[] images;

        [Tooltip("TextMeshPro text components whose color should be tinted with the active theme color.")]
        [SerializeField] private TMP_Text[] texts;

        private void OnEnable()
        {
            ApplyThemeColor();
        }

        private void Start()
        {
            ApplyThemeColor();
        }

        /// <summary>
        /// Retrieves the active theme color from GameFlowManager and applies it.
        /// </summary>
        public void ApplyThemeColor()
        {
            if (GameFlowManager.Instance == null) return;

            Color themeColor = GameFlowManager.Instance.GetActiveThemeColor();

            // 1. Tint outlines inside registered GameObjects/children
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
                                outline.effectColor = themeColor;
                            }
                        }

                        var foundMpImages = holder.GetComponentsInChildren<MPImage>(true);
                        foreach (var mpImg in foundMpImages)
                        {
                            if (mpImg != null && mpImg.OutlineWidth > 0f)
                            {
                                mpImg.OutlineColor = themeColor;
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
                        outline.effectColor = themeColor;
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
                        mpImg.OutlineColor = themeColor;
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
                        img.color = themeColor;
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
                        txt.color = themeColor;
                    }
                }
            }
        }
    }
}
