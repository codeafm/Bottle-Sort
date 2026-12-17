using TMPro;
using UnityEditor;
using UnityEngine;

namespace BottleSort.UI.Editor
{
    // Шапки «Магазин» и «Рейтинг» — длинная висящая табличка через весь верх экрана, а не короткий язычок.
    public static class WideHeaderSetup
    {
        const string ScreensDir = "Assets/_Game/Prefabs/UI/Screens/";

        [MenuItem("BottleSort/UI/Wide Headers")]
        public static void Apply()
        {
            Widen("ShopScreen");
            Widen("RatingScreen");
            Widen("ProfileScreen");
            Debug.Log("[WideHeader] applied");
        }

        // Палочки таблички тянутся вверх до края экрана, будто она подвешена.
        // На картинке палочки в 46 px от краёв, толщина 13 px, сверху у таблички (размеры картинки 354×168).
        static void HangFromTop(RectTransform header, float multiplier)
        {
            foreach (string old in new[] { "Rod Left", "Rod Right" })
            {
                var existing = header.Find(old);
                if (existing != null)
                    Object.DestroyImmediate(existing.gameObject);
            }
            float x = 46f / multiplier;
            float width = 15f / multiplier;
            foreach (bool left in new[] { true, false })
            {
                // Тёмный контур, внутри светлее — как палочки на самой картинке
                var rod = UiKit.Image(header, left ? "Rod Left" : "Rod Right", "rounded", UiKit.Hex("#2E0A6E"));
                rod.type = UnityEngine.UI.Image.Type.Sliced;
                rod.pixelsPerUnitMultiplier = 8f;
                var rect = rod.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(left ? x : -x, -10f / multiplier);
                rect.sizeDelta = new Vector2(width + 6f, 500f);
                rect.SetAsFirstSibling();
                var fill = UiKit.Image(rod.transform, "Fill", "rounded", UiKit.Hex("#5125B3"));
                fill.type = UnityEngine.UI.Image.Type.Sliced;
                fill.pixelsPerUnitMultiplier = 8f;
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = Vector2.one;
                fill.rectTransform.offsetMin = new Vector2(3f, 0f);
                fill.rectTransform.offsetMax = new Vector2(-3f, 0f);
            }
        }

        static void Widen(string screen)
        {
            string path = ScreensDir + screen + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var content = root.transform.Find("Content");
                var header = (RectTransform)content.Find("Header");
                header.anchorMin = new Vector2(0f, 1f);
                header.anchorMax = new Vector2(1f, 1f);
                header.pivot = new Vector2(0.5f, 1f);
                var plate = header.GetComponent<UnityEngine.UI.Image>();
                plate.type = UnityEngine.UI.Image.Type.Sliced;
                // Тело таблички 150 по высоте, палочки сверху картинки (45 px) идут сверх этого
                float rods = 45f / plate.pixelsPerUnitMultiplier;
                header.offsetMin = new Vector2(14f, -150f + 28f);
                header.offsetMax = new Vector2(-14f, 28f + rods);
                HangFromTop(header, plate.pixelsPerUnitMultiplier);

                var title = header.Find("Title").GetComponent<TMP_Text>();
                var titleRect = title.rectTransform;
                titleRect.anchorMin = Vector2.zero;
                titleRect.anchorMax = Vector2.one;
                // Тело таблички ниже верёвок: текст по центру тела
                titleRect.offsetMin = new Vector2(180f, 18f);
                titleRect.offsetMax = new Vector2(-180f, -rods - 12f);
                title.enableAutoSizing = true;
                title.fontSizeMin = 40f;
                title.fontSizeMax = 76f;

                // Монеты магазина лежат на левом краю таблички, поверх неё
                var coins = content.Find("Coins") as RectTransform;
                if (coins != null)
                {
                    coins.SetSiblingIndex(header.GetSiblingIndex() + 1);
                    coins.anchoredPosition = new Vector2(40f, -8f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
