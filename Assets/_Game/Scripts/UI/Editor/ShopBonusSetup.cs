using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Магазин и бонус недели в стиле набора Art/UI/Kit: висящий заголовок, светлые карточки с объёмной рамкой,
    // монеты на светлой плашке. Логика экранов не меняется, только вид. Разовая сборка по префабам.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.ShopBonusSetup.Apply
    public static class ShopBonusSetup
    {
        const string ScreensDir = "Assets/_Game/Prefabs/UI/Screens";
        const string KitDir = "Assets/_Game/Art/UI/Kit";
        static readonly Color Ink = Hex("#14245C");
        static readonly Color Brown = Hex("#5B3417");

        static Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");

        [MenuItem("BottleSort/UI/Shop And Weekly Bonus (kit style)")]
        public static void Apply()
        {
            LoadFonts();
            Slice("popup_panel", new Vector4(80, 80, 80, 80));
            Slice("card_light", new Vector4(60, 60, 60, 60));
            Slice("card_blue", new Vector4(80, 70, 80, 70));
            Slice("ribbon", new Vector4(110, 0, 110, 0));
            Bonus();
            Shop();
            AssetDatabase.SaveAssets();
            Debug.Log("[ShopBonus] done");
        }

        static void Slice(string name, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{KitDir}/{name}.png");
            if (importer.spriteBorder == border)
                return;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        static void Bonus()
        {
            string path = $"{ScreensDir}/CalendarPopup.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var content = root.transform.Find("Content");

            // Это вкладка навигации: затемнение и крестик не нужны.
            var dimmer = content.Find("Dimmer").GetComponent<Image>();
            dimmer.color = Color.clear;
            dimmer.raycastTarget = false;
            var panel = (RectTransform)content.Find("Panel");
            panel.Find("Close").gameObject.SetActive(false);
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, panel.anchoredPosition.y + 40f);

            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = Kit("popup_panel");
            panelImage.type = UnityEngine.UI.Image.Type.Sliced;
            panelImage.color = Color.white;
            DisableGradient(panel);
            var border = panel.Find("Border");
            if (border != null)
                border.gameObject.SetActive(false);

            // Заголовок на ленте, свисающей над панелью.
            var ribbon = panel.Find("Ribbon") as RectTransform;
            if (ribbon == null)
            {
                var image = Image(panel, "Ribbon", null, Color.white);
                image.sprite = Kit("ribbon");
                image.type = UnityEngine.UI.Image.Type.Sliced;
                ribbon = image.rectTransform;
            }
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.pivot = new Vector2(0.5f, 0.5f);
            ribbon.anchoredPosition = new Vector2(0f, -20f);
            ribbon.sizeDelta = new Vector2(820f, 175f);
            var title = (RectTransform)(panel.Find("Title") != null ? panel.Find("Title") : ribbon.Find("Title"));
            title.SetParent(ribbon, false);
            title.anchorMin = Vector2.zero;
            title.anchorMax = Vector2.one;
            // Полоса ленты чуть выше середины картинки (концы загнуты вниз): текст ставим по центру полосы.
            title.offsetMin = new Vector2(110f, 64f);
            title.offsetMax = new Vector2(-110f, -24f);
            var titleText = title.GetComponent<TMP_Text>();
            titleText.color = Color.white;
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 40f;
            titleText.fontSizeMax = 78f;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.margin = Vector4.zero;
            UiKit.Shadow(titleText, Hex("#0A1240", 0.75f), -0.8f);
            var subtitle = (RectTransform)panel.Find("Text");
            subtitle.anchoredPosition = new Vector2(subtitle.anchoredPosition.x, -150f);
            subtitle.GetComponent<TMP_Text>().color = Hex("#CFE0FF");

            string[] rewards = { "coins_1", "coins_2", "coins_3", "coins_4", "coins_5", "coins_6", "nav_rewards" };
            for (int day = 1; day <= 7; day++)
            {
                var tile = panel.Find("Day " + day);
                var tileImage = tile.GetComponent<Image>();
                tileImage.sprite = Kit("card_light");
                tileImage.type = UnityEngine.UI.Image.Type.Sliced;
                tileImage.pixelsPerUnitMultiplier = 1.6f;
                var tileBorder = tile.Find("Border");
                if (tileBorder != null)
                    tileBorder.gameObject.SetActive(false);
                var label = tile.Find("Label").GetComponent<TMP_Text>();
                label.color = Ink;
                label.fontSharedMaterial = label.font.material;
                var amount = tile.Find("Amount").GetComponent<TMP_Text>();
                amount.color = Brown;
                amount.fontSharedMaterial = amount.font.material;
                var coin = tile.Find("Coin").GetComponent<Image>();
                coin.sprite = Kit(rewards[day - 1]);
                coin.preserveAspect = true;
                coin.rectTransform.sizeDelta = day == 7 ? new Vector2(130f, 130f) : new Vector2(112f, 112f);
            }

            LayoutBonus(panel);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Дни 1–6 — крупные карточки 3×2, седьмой — широкая золотая «суперприз» с сундуком и лучами.
        // Подписи сами уменьшаются, чтобы не выходить за карточку.
        static void LayoutBonus(RectTransform panel)
        {
            panel.sizeDelta = new Vector2(900f, 1400f);
            const float w = 250f, h = 290f;
            float[] xs = { -270f, 0f, 270f };
            float[] ys = { -215f, -525f };
            for (int day = 1; day <= 7; day++)
            {
                var tile = (RectTransform)panel.Find("Day " + day);
                var glow = (RectTransform)panel.Find("Glow " + (day - 1));
                bool super = day == 7;
                float x = super ? 0f : xs[(day - 1) % 3];
                float y = super ? -830f : ys[(day - 1) / 3];
                var size = super ? new Vector2(790f, 270f) : new Vector2(w, h);
                tile.anchoredPosition = new Vector2(x, y);
                tile.sizeDelta = size;
                if (glow != null)
                {
                    glow.anchoredPosition = new Vector2(x, y - size.y / 2f);
                    glow.sizeDelta = size * 1.45f;
                }

                var label = (RectTransform)tile.Find("Label");
                var coin = (RectTransform)tile.Find("Coin");
                var amount = (RectTransform)tile.Find("Amount");
                FitText(label, super ? 30f : 22f);
                FitText(amount, super ? 46f : 26f);
                if (!super)
                {
                    Place(label, new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(w - 44f, 48f));
                    Place(coin, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(130f, 130f));
                    Place(amount, new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(w - 44f, 52f));
                }
                else
                {
                    var image = tile.GetComponent<Image>();
                    image.sprite = Kit("card_gold");
                    var rays = tile.Find("Rays") as RectTransform;
                    if (rays == null)
                    {
                        var raysImage = Image(tile, "Rays", "rays", new Color(1f, 0.85f, 0.4f, 0.55f));
                        rays = raysImage.rectTransform;
                        Motion(raysImage.gameObject, IdleMotion.Kind.Spin, 18f, 20f);
                    }
                    rays.SetSiblingIndex(0);
                    Place(rays, new Vector2(0f, 0.5f), new Vector2(200f, 0f), new Vector2(360f, 360f));
                    Place(coin, new Vector2(0f, 0.5f), new Vector2(200f, 8f), new Vector2(230f, 230f));
                    Place(label, new Vector2(1f, 0.5f), new Vector2(-230f, 50f), new Vector2(400f, 70f));
                    Place(amount, new Vector2(1f, 0.5f), new Vector2(-230f, -30f), new Vector2(400f, 90f));
                }
            }
        }

        static void FitText(RectTransform rect, float maxPt)
        {
            var text = rect.GetComponent<TMP_Text>();
            text.enableAutoSizing = true;
            text.fontSizeMax = maxPt * 2.5f;
            text.fontSizeMin = 18f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.alignment = TextAlignmentOptions.Center;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Shop()
        {
            string path = $"{ScreensDir}/ShopScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var content = root.transform.Find("Content");

            // Магазин — вкладка навигации: назад не нужен, заголовок висит «язычком» по центру.
            content.Find("Back").gameObject.SetActive(false);
            var header = content.Find("Header") as RectTransform;
            var titleNode = content.Find("Title") != null ? content.Find("Title") : header.Find("Title");
            var title = titleNode.GetComponent<TMP_Text>();
            if (header == null)
            {
                var image = Image(content, "Header", null, Color.white);
                image.sprite = Kit("header_tab");
                image.type = UnityEngine.UI.Image.Type.Sliced;
                header = image.rectTransform;
                header.SetSiblingIndex(title.transform.GetSiblingIndex());
            }
            header.anchorMin = header.anchorMax = header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, 10f);
            header.sizeDelta = new Vector2(420f, 180f);
            var titleRect = title.rectTransform;
            titleRect.SetParent(header, false);
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            // Тело плашки — от верхнего края до скругления снизу: текст по центру с отступами по бокам.
            titleRect.offsetMin = new Vector2(34f, 40f);
            titleRect.offsetMax = new Vector2(-34f, -26f);
            title.enableAutoSizing = true;
            title.font = DisplayFont;
            title.fontSizeMin = 36f;
            title.fontSizeMax = 58f;
            title.alignment = TextAlignmentOptions.Center;
            title.margin = Vector4.zero;
            title.color = Color.white;
            UiKit.Shadow(title, Hex("#0A1240", 0.75f), -0.8f);

            // Монеты слева, как в игре; заголовок по центру уже них.
            GameHudSetup.RestyleCoins((RectTransform)content.Find("Coins"));
            // Заголовок строго по центру экрана, монеты компактнее слева, чтобы не задевали плашку.
            header.sizeDelta = new Vector2(370f, 170f);
            header.anchoredPosition = new Vector2(0f, 8f);
            ShopCoins((RectTransform)content.Find("Coins"));

            var showcase = (RectTransform)content.Find("Showcase");
            var spin = (RectTransform)showcase.Find("Spin");
            var showRays = showcase.Find("Rays") as RectTransform;
            if (showRays == null)
            {
                var raysImage = Image(showcase, "Rays", "rays", new Color(0.45f, 0.75f, 1f, 0.35f));
                showRays = raysImage.rectTransform;
                Motion(raysImage.gameObject, IdleMotion.Kind.Spin, 26f, 15f);
            }
            showRays.SetSiblingIndex(0);
            showRays.anchorMin = spin.anchorMin;
            showRays.anchorMax = spin.anchorMax;
            showRays.pivot = new Vector2(0.5f, 0.5f);
            showRays.anchoredPosition = spin.anchoredPosition;
            showRays.sizeDelta = new Vector2(640f, 640f);

            // Карточка: светлая плитка из набора вместо тёмной с градиентом, название тёмным.
            foreach (var card in root.GetComponentsInChildren<ShopCard>(true))
            {
                var face = card.transform.Find("Face");
                if (face == null)
                    continue;
                var image = face.GetComponent<Image>();
                image.sprite = Kit("popup_panel");
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2.2f;
                image.color = Color.white;
                DisableGradient(face);
                var shine = face.Find("Shine") as RectTransform;
                if (shine == null)
                {
                    var shineImage = Image(face, "Shine", "glow", new Color(0.45f, 0.8f, 1f, 0.28f));
                    shine = shineImage.rectTransform;
                }
                shine.SetSiblingIndex(0);
                shine.anchorMin = new Vector2(0f, 0.35f);
                shine.anchorMax = new Vector2(1f, 1.05f);
                shine.offsetMin = shine.offsetMax = Vector2.zero;
                var name = face.Find("Name");
                if (name != null)
                {
                    var text = name.GetComponent<TMP_Text>();
                    text.color = Color.white;
                    text.enableAutoSizing = true;
                    text.fontSizeMin = 20f;
                    text.fontSizeMax = Mathf.Max(text.fontSize, 40f);
                    UiKit.Shadow(text, Hex("#0A1240", 0.75f), -0.8f);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // В магазине монеты — крупная монета, под ней сумма на тёмной плашке с золотой каймой, без растянутой подложки.
        static void ShopCoins(RectTransform coins)
        {
            coins.anchorMin = coins.anchorMax = coins.pivot = new Vector2(0f, 1f);
            coins.anchoredPosition = new Vector2(46f, -28f);
            coins.sizeDelta = new Vector2(190f, 200f);
            var face = coins.Find("Face");
            var faceImage = face.GetComponent<Image>();
            faceImage.color = Color.clear;
            var shadow = coins.Find("Shadow");
            if (shadow != null)
                shadow.gameObject.SetActive(false);

            var coin = (RectTransform)face.Find("Coin");
            coin.anchorMin = coin.anchorMax = new Vector2(0.5f, 1f);
            coin.pivot = new Vector2(0.5f, 1f);
            coin.anchoredPosition = new Vector2(0f, 0f);
            coin.sizeDelta = new Vector2(124f, 124f);

            var pill = face.Find("AmountPill") as RectTransform;
            if (pill == null)
            {
                var image = Rounded(face, "AmountPill", 18, Hex("#0B1442", 0.9f));
                Border(image.transform, 18, Hex("#F7C94A"));
                pill = image.rectTransform;
            }
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0f);
            pill.anchoredPosition = new Vector2(0f, 4f);
            pill.sizeDelta = new Vector2(180f, 64f);
            pill.SetSiblingIndex(0);

            var amount = face.Find("Amount").GetComponent<TMP_Text>();
            var rect = amount.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 8f);
            rect.sizeDelta = new Vector2(166f, 56f);
            amount.color = Hex("#FFF1D2");
            amount.alignment = TextAlignmentOptions.Center;
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 26f;
            amount.fontSizeMax = 44f;
            UiKit.Shadow(amount, Hex("#000000", 0.6f), -0.8f);
        }

        static void DisableGradient(Transform target)
        {
            var gradient = target.GetComponent<UiGradient>();
            if (gradient != null)
                gradient.enabled = false;
        }
    }
}
