using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Магазин — волшебная лавка: свой фон с нарисованной подставкой под бутылкой витрины,
    // карточки в резных рамках на бархате, у выбранной золотое сияние, замок нарисованный.
    public static class ShopMagicSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/ShopScreen.prefab";
        const string ShopArt = "Assets/_Game/Art/UI/Shop/";

        static Sprite ShopSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ShopArt + name + ".png");

        [MenuItem("BottleSort/UI/Shop: Magic Shop")]
        public static void Apply()
        {
            Import("shop_bg", Vector4.zero);
            Import("card_frame", new Vector4(80f, 80f, 80f, 80f));
            Import("card_frame_selected", new Vector4(100f, 100f, 100f, 100f));
            Import("padlock", Vector4.zero);

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var content = (RectTransform)root.transform.Find("Content");
                var showcase = (RectTransform)content.Find("Showcase");
                // Название сдвигаем вниз только при первом запуске, повторный не должен уводить его дальше
                bool nameMoved = showcase.Find("Name Back") != null;
                foreach (string old in new[] { "Shop Backdrop", "Magic Aura", "Magic Pedestal", "Magic Motes", "Name Back" })
                {
                    var existing = content.Find(old) ?? showcase.Find(old);
                    if (existing != null)
                        Object.DestroyImmediate(existing.gameObject);
                }

                var backdrop = Image(content, "Shop Backdrop", null, Color.white);
                backdrop.sprite = ShopSprite("shop_bg");
                backdrop.raycastTarget = false;
                backdrop.transform.SetAsFirstSibling();
                var pin = backdrop.gameObject.AddComponent<PinnedBackdrop>();
                var size = new Vector2(backdrop.sprite.rect.width, backdrop.sprite.rect.height);
                Set(pin, "artSize", size);
                // Середина верха нарисованной подставки
                Set(pin, "artPoint", new Vector2(size.x * 0.5f, size.y * 0.345f));
                Set(pin, "target", (RectTransform)showcase.Find("Spot"));
                Set(pin, "targetPivot", new Vector2(0.5f, 0.5f));

                // На нарисованном фоне свои лучи и пятно света уже есть
                foreach (string name in new[] { "Rays", "Spot" })
                {
                    var image = showcase.Find(name).GetComponent<Image>();
                    if (image != null)
                        image.enabled = false;
                }
                var motes = Node("Magic Motes", showcase);
                motes.anchorMin = Vector2.zero;
                motes.anchorMax = Vector2.one;
                motes.offsetMin = motes.offsetMax = Vector2.zero;
                var magic = motes.gameObject.AddComponent<MagicMotes>();
                Set(magic, "sprite", Sprite("star_big"));
                Set(magic, "count", 16);
                Set(magic, "tint", Hex("#FFE2A0"));

                // Без подписей: бутылка на витрине и в карточках говорит сама за себя
                showcase.Find("Name").gameObject.SetActive(false);
                content.Find("Hint")?.gameObject.SetActive(false);
                // Карточки поднимаются на место подсказки (верх списка был на -966)
                var scroll = (RectTransform)content.Find("Scroll");
                if (scroll.offsetMax.y < -950f)
                    scroll.offsetMax = new Vector2(scroll.offsetMax.x, -920f);
                var tabsBack = content.Find("Tabs")?.GetComponent<Image>();
                if (tabsBack != null)
                    tabsBack.color = Hex("#1E0B4A", 0.85f);

                // Название витрины поверх нарисованной подставки: светлое с тёмной обводкой и тенью
                var title = showcase.Find("Name").GetComponent<TMP_Text>();
                title.color = Color.white;
                UiKit.Outline(title, Hex("#2A0E5C"), 0.3f);
                var nameRect = title.rectTransform;
                if (!nameMoved)
                    nameRect.anchoredPosition += new Vector2(0f, -36f);
                var nameBack = Image(showcase, "Name Back", "glow", Hex("#1A0838", 0.75f));
                nameBack.rectTransform.anchorMin = nameRect.anchorMin;
                nameBack.rectTransform.anchorMax = nameRect.anchorMax;
                nameBack.rectTransform.pivot = nameRect.pivot;
                nameBack.rectTransform.anchoredPosition = nameRect.anchoredPosition;
                nameBack.rectTransform.sizeDelta = new Vector2(460f, 150f);
                nameBack.transform.SetSiblingIndex(nameRect.GetSiblingIndex());
                nameBack.gameObject.SetActive(false);

                foreach (var card in root.GetComponentsInChildren<ShopCard>(true))
                    RestyleCard(card);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[ShopMagic] applied");
        }

        static void RestyleCard(ShopCard card)
        {
            var face = card.transform.Find("Face");
            var faceImage = face.GetComponent<Image>();
            faceImage.sprite = ShopSprite("card_frame");
            faceImage.type = UnityEngine.UI.Image.Type.Sliced;
            faceImage.pixelsPerUnitMultiplier = 1.4f;
            faceImage.color = Color.white;
            var gradient = face.GetComponent<UiGradient>();
            if (gradient != null)
                gradient.enabled = false;
            foreach (string name in new[] { "Border", "Shine" })
            {
                var part = face.Find(name);
                if (part != null)
                    part.gameObject.SetActive(false);
            }

            // Сияние выбранной — золотая рамка поверх карточки, чуть шире её
            var glow = card.transform.Find("Glow");
            foreach (var image in glow.GetComponentsInChildren<Image>(true))
                if (image.transform != glow)
                    image.enabled = false;
            var glowImage = glow.GetComponent<Image>() ?? glow.gameObject.AddComponent<Image>();
            glowImage.enabled = true;
            glowImage.sprite = ShopSprite("card_frame_selected");
            glowImage.type = UnityEngine.UI.Image.Type.Sliced;
            glowImage.pixelsPerUnitMultiplier = 1.4f;
            glowImage.color = Color.white;
            glowImage.raycastTarget = false;
            var glowRect = (RectTransform)glow;
            var faceRect = (RectTransform)face;
            glowRect.anchorMin = faceRect.anchorMin;
            glowRect.anchorMax = faceRect.anchorMax;
            glowRect.pivot = faceRect.pivot;
            glowRect.anchoredPosition = faceRect.anchoredPosition;
            glowRect.sizeDelta = faceRect.sizeDelta + new Vector2(36f, 36f);
            // Позади карточки: видно только сияние вокруг рамки
            glow.SetAsFirstSibling();
            if (glow.GetComponent<IdleMotion>() == null)
                Motion(glow.gameObject, IdleMotion.Kind.Pulse, 1.8f, 0.02f);

            var lockIcon = face.Find("Pill/Lock");
            if (lockIcon != null)
            {
                var image = lockIcon.GetComponent<Image>();
                image.sprite = ShopSprite("padlock");
                image.color = Color.white;
                image.preserveAspect = true;
                var lockGradient = lockIcon.GetComponent<UiGradient>();
                if (lockGradient != null)
                    lockGradient.enabled = false;
            }

            // Название под бутылкой убираем, бутылка крупнее и по центру между верхом карточки и ценой
            face.Find("Name")?.gameObject.SetActive(false);
            var bottle = face.Find("Bottle") as RectTransform;
            if (bottle != null && bottle.localScale.x < 1.2f)
            {
                bottle.localScale = Vector3.one * 1.25f;
                bottle.anchoredPosition += new Vector2(0f, -22f);
            }
            var theme = face.Find("Theme") as RectTransform;
            if (theme != null && theme.localScale.x < 1.1f)
            {
                theme.localScale = Vector3.one * 1.12f;
                theme.anchoredPosition += new Vector2(0f, -14f);
            }
        }

        static void Import(string name, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(ShopArt + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
    }
}
