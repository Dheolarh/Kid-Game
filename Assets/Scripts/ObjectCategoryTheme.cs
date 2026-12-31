using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KidGame
{
    [System.Serializable]
    public class ObjectCategoryTheme
    {
        [Tooltip("The name of this themed category (e.g. Ocean, Animals).")]
        public string themeName;

        [Tooltip("Toggle to enable this category. If multiple are enabled, the first active one will be used.")]
        public bool isEnabled;

        [Tooltip("Optional single template prefab (with an Image) used when spawning from Sprites below.")]
        public GameObject templatePrefab;

        [Tooltip("Sprites belonging to this theme. If populated, spawns Template Prefab with each sprite instead of needing separate prefabs.")]
        public Sprite[] sprites;

        [Tooltip("Legacy: individual object prefabs belonging to this theme collection.")]
        public GameObject[] prefabs;
    }

    public struct ThemeObjectItem
    {
        public GameObject prefab;
        public Sprite spriteOverride;

        public ThemeObjectItem(GameObject prefab, Sprite spriteOverride = null)
        {
            this.prefab = prefab;
            this.spriteOverride = spriteOverride;
        }
    }

    public static class ObjectCategoryThemeUtility
    {
        public static List<ThemeObjectItem> ResolveItems(
            List<ObjectCategoryTheme> themes,
            GameObject[] fallbackPrefabs,
            GameObject defaultTemplatePrefab)
        {
            var items = new List<ThemeObjectItem>();

            if (themes != null)
            {
                foreach (var theme in themes)
                {
                    if (theme == null || !theme.isEnabled) continue;

                    if (theme.sprites != null && theme.sprites.Length > 0)
                    {
                        GameObject tpl = theme.templatePrefab != null ? theme.templatePrefab : defaultTemplatePrefab;
                        if (tpl == null && fallbackPrefabs != null && fallbackPrefabs.Length > 0)
                        {
                            tpl = fallbackPrefabs[0];
                        }

                        if (tpl != null)
                        {
                            foreach (var s in theme.sprites)
                            {
                                if (s != null) items.Add(new ThemeObjectItem(tpl, s));
                            }
                            if (items.Count > 0) return items;
                        }
                    }

                    if (theme.prefabs != null && theme.prefabs.Length > 0)
                    {
                        foreach (var p in theme.prefabs)
                        {
                            if (p != null) items.Add(new ThemeObjectItem(p, null));
                        }
                        if (items.Count > 0) return items;
                    }
                }
            }

            if (fallbackPrefabs != null)
            {
                foreach (var p in fallbackPrefabs)
                {
                    if (p != null) items.Add(new ThemeObjectItem(p, null));
                }
            }

            return items;
        }

        public static GameObject InstantiateItem(ThemeObjectItem item, Transform parent)
        {
            if (item.prefab == null) return null;
            GameObject go = Object.Instantiate(item.prefab, parent);
            if (item.spriteOverride != null)
            {
                go.name = item.spriteOverride.name;
                var img = go.GetComponentInChildren<Image>(true);
                if (img != null)
                {
                    img.sprite = item.spriteOverride;
                    img.preserveAspect = true;
                }
            }
            return go;
        }

        public static Sprite ExtractSprite(ThemeObjectItem item)
        {
            if (item.spriteOverride != null) return item.spriteOverride;
            if (item.prefab == null) return null;
            var img = item.prefab.GetComponentInChildren<Image>(true);
            return img != null ? img.sprite : null;
        }

        /// <summary>
        /// Resolves an ordered, fixed-length collection (such as 6 dice faces or 5 finger counts)
        /// from either sprites + templatePrefab, or legacy fallbackPrefabs.
        /// </summary>
        public static bool TryResolveIndexedItems(
            Sprite[] sprites,
            GameObject[] fallbackPrefabs,
            GameObject templatePrefab,
            int expectedCount,
            string modeLabel,
            string logTag,
            out ThemeObjectItem[] resolved)
        {
            resolved = null;

            if (sprites != null && sprites.Length > 0)
            {
                if (sprites.Length != expectedCount)
                {
                    Debug.LogError($"{logTag} {modeLabel} Mode is enabled, but {modeLabel} Sprites array does not have exactly {expectedCount} elements.");
                    return false;
                }
                if (templatePrefab == null)
                {
                    Debug.LogError($"{logTag} {modeLabel} Sprites are assigned, but Default Object Template Prefab is not assigned.");
                    return false;
                }
                resolved = new ThemeObjectItem[expectedCount];
                for (int i = 0; i < expectedCount; i++)
                {
                    if (sprites[i] == null)
                    {
                        Debug.LogError($"{logTag} {modeLabel} Sprite at index {i} is not assigned.");
                        return false;
                    }
                    resolved[i] = new ThemeObjectItem(templatePrefab, sprites[i]);
                }
                return true;
            }

            if (fallbackPrefabs == null || fallbackPrefabs.Length != expectedCount)
            {
                Debug.LogError($"{logTag} {modeLabel} Mode is enabled, but {modeLabel} Prefabs/Sprites array does not have exactly {expectedCount} elements.");
                return false;
            }
            resolved = new ThemeObjectItem[expectedCount];
            for (int i = 0; i < expectedCount; i++)
            {
                if (fallbackPrefabs[i] == null)
                {
                    Debug.LogError($"{logTag} {modeLabel} Prefab at index {i} is not assigned.");
                    return false;
                }
                resolved[i] = new ThemeObjectItem(fallbackPrefabs[i], null);
            }
            return true;
        }
    }
}
