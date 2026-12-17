using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Заставка по просьбе заказчика: нарисованная мастерская, новый логотип и полоса загрузки — больше ничего.
    public static class SplashArtSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/SplashScreen.prefab";
        const string Art = "Assets/_Game/Art/UI/Splash/";

        [MenuItem("BottleSort/UI/Splash: Painted")]
        public static void Apply()
        {
            foreach (string name in new[] { "splash_bg", "logo" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            var background = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "splash_bg.png");
            var logoArt = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "logo.png");

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var content = root.transform.Find("Content");
                var stage = content.Find("Stage");
                var old = content.Find("Splash Backdrop");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);

                // Картинка накрывает экран целиком без лишнего увеличения — так же, как фон главного меню
                var backdrop = Node("Splash Backdrop", content);
                backdrop.SetAsFirstSibling();
                var image = Image(backdrop, "Art", null, Color.white);
                image.sprite = background;
                var size = new Vector2(background.rect.width, background.rect.height);
                image.rectTransform.sizeDelta = size;
                var cover = backdrop.gameObject.AddComponent<MenuLive>();
                Set(cover, "art", image.rectTransform);
                Set(cover, "artSize", size);

                foreach (string name in new[] { "Pourer", "Target", "Stream", "Ripple", "Sparks", "Shelf", "Caption", "Halo" })
                    stage.Find(name)?.gameObject.SetActive(false);

                var screen = root.GetComponent<SplashScreen>();
                Set(screen, "showPour", false);
                var logo = (RectTransform)new SerializedObject(screen).FindProperty("logo").objectReferenceValue;
                var existing = logo.Find("Logo Art");
                if (existing != null)
                    Object.DestroyImmediate(existing.gameObject);
                for (int i = 0; i < logo.childCount; i++)
                    logo.GetChild(i).gameObject.SetActive(false);
                foreach (var graphic in logo.GetComponents<Graphic>())
                    graphic.enabled = false;
                var art = Image(logo, "Logo Art", null, Color.white);
                art.sprite = logoArt;
                art.preserveAspect = true;
                art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                art.rectTransform.sizeDelta = new Vector2(940f, 940f * logoArt.rect.height / logoArt.rect.width);

                // Полоса загрузки ярко-зелёная, на тёмной дорожке
                var fill = (RectTransform)new SerializedObject(screen).FindProperty("progressFill").objectReferenceValue;
                var fillGradient = fill.GetComponent<UiGradient>();
                if (fillGradient != null)
                    fillGradient.SetColors(Hex("#B8FF5A"), Hex("#22D12E"));
                var fillImage = fill.GetComponent<Image>();
                if (fillImage != null && fillGradient == null)
                    fillImage.color = Hex("#4CF03A");
                var track = fill.parent.GetComponent<Image>();
                if (track != null)
                    track.color = Hex("#1A0838", 0.8f);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[SplashArt] applied");
        }
    }
}
