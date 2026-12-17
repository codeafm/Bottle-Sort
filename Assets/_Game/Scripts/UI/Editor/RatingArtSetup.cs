using TMPro;
using UnityEditor;
using UnityEngine;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Рейтинг в зале славы: нарисованный фон, медали с короной у первых трёх мест, кубок на шапке.
    public static class RatingArtSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/RatingScreen.prefab";
        const string Art = "Assets/_Game/Art/UI/Rating/";

        static Sprite RatingSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        [MenuItem("BottleSort/UI/Rating: Painted")]
        public static void Apply()
        {
            foreach (string name in new[] { "rating_bg", "medal_gold", "medal_silver", "medal_bronze", "trophy" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var content = root.transform.Find("Content");
                foreach (string old in new[] { "Rating Backdrop" })
                    for (var existing = content.Find(old); existing != null; existing = content.Find(old))
                        Object.DestroyImmediate(existing.gameObject);

                var sprite = RatingSprite("rating_bg");
                var backdrop = Node("Rating Backdrop", content);
                backdrop.SetAsFirstSibling();
                var image = Image(backdrop, "Art", null, Color.white);
                image.sprite = sprite;
                var size = new Vector2(sprite.rect.width, sprite.rect.height);
                image.rectTransform.sizeDelta = size;
                var cover = backdrop.gameObject.AddComponent<MenuLive>();
                Set(cover, "art", image.rectTransform);
                Set(cover, "artSize", size);

                var screen = root.GetComponent<RatingScreen>();
                var row = (RatingRow)new SerializedObject(screen).FindProperty("rowTemplate").objectReferenceValue;
                var rowSo = new SerializedObject(row);
                var medals = rowSo.FindProperty("medalSprites");
                string[] names = { "medal_gold", "medal_silver", "medal_bronze" };
                medals.arraySize = names.Length;
                for (int i = 0; i < names.Length; i++)
                    medals.GetArrayElementAtIndex(i).objectReferenceValue = RatingSprite(names[i]);
                rowSo.ApplyModifiedPropertiesWithoutUndo();
                var medal = (RectTransform)((UnityEngine.UI.Image)rowSo.FindProperty("medal").objectReferenceValue).transform;
                var medalImage = medal.GetComponent<UnityEngine.UI.Image>();
                medalImage.sprite = RatingSprite("medal_gold");
                medalImage.preserveAspect = true;
                medalImage.type = UnityEngine.UI.Image.Type.Simple;
                var gradient = medal.GetComponent<UiGradient>();
                if (gradient != null)
                    gradient.enabled = false;
                medal.sizeDelta = new Vector2(104f, 124f);
                for (int i = 0; i < medal.childCount; i++)
                    medal.GetChild(i).gameObject.SetActive(false);
                var rank = (TMP_Text)rowSo.FindProperty("rank").objectReferenceValue;
                Outline(rank, Hex("#2A0E5C"), 0.25f);

                // Кубок на левом краю длинной шапки
                var header = content.Find("Header");
                var oldTrophy = header.Find("Trophy");
                if (oldTrophy != null)
                    Object.DestroyImmediate(oldTrophy.gameObject);
                var trophy = Image(header, "Trophy", null, Color.white);
                trophy.sprite = RatingSprite("trophy");
                trophy.preserveAspect = true;
                trophy.rectTransform.anchorMin = trophy.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                trophy.rectTransform.anchoredPosition = new Vector2(100f, -12f);
                trophy.rectTransform.sizeDelta = new Vector2(150f, 150f);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[RatingArt] applied");
        }
    }
}
