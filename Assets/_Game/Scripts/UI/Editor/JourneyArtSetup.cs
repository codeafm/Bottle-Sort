using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Путешествие внутри башни: нарисованная стена повторяется по высоте и едет за прокруткой,
    // уровни на деревянных плашках с бархатом, пройденные с медалью, закрытые с замком.
    public static class JourneyArtSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/LevelMapScreen.prefab";
        const string Art = "Assets/_Game/Art/UI/Journey2/";

        static Sprite JourneySprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        [MenuItem("BottleSort/UI/Journey: Tower")]
        public static void Apply()
        {
            var background = (TextureImporter)AssetImporter.GetAtPath(Art + "journey_bg.png");
            background.textureType = TextureImporterType.Default;
            background.wrapMode = TextureWrapMode.Repeat;
            background.mipmapEnabled = false;
            background.npotScale = TextureImporterNPOTScale.None;
            background.maxTextureSize = 2048;
            background.SaveAndReimport();
            foreach (var (name, border) in new[] { ("plate", new Vector4(70, 60, 70, 60)), ("plate_current", new Vector4(90, 80, 90, 80)),
                         ("badge_passed", Vector4.zero), ("padlock", Vector4.zero) })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var screen = root.GetComponent<LevelMapScreen>();
                var scroll = (ScrollRect)new SerializedObject(screen).FindProperty("scroll").objectReferenceValue;
                var paper = root.transform.Find("Content/Paper");
                paper.Find("Pattern")?.gameObject.SetActive(false);
                var old = paper.Find("Tower");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                var tower = Node("Tower", paper);
                tower.anchorMin = Vector2.zero;
                tower.anchorMax = Vector2.one;
                tower.offsetMin = tower.offsetMax = Vector2.zero;
                var raw = tower.gameObject.AddComponent<RawImage>();
                raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "journey_bg.png");
                raw.raycastTarget = false;
                var tile = tower.gameObject.AddComponent<ScrollingTile>();
                Set(tile, "content", scroll.content);

                var row = (JourneyRow)new SerializedObject(screen).FindProperty("rowTemplate").objectReferenceValue;
                var plate = row.transform.Find("Plate").GetComponent<UnityEngine.UI.Image>();
                plate.sprite = JourneySprite("plate");
                plate.type = UnityEngine.UI.Image.Type.Sliced;
                plate.pixelsPerUnitMultiplier = 1.3f;
                plate.color = Color.white;
                var number = plate.transform.Find("Number").GetComponent<TMP_Text>();
                number.enableVertexGradient = true;
                number.colorGradient = new VertexGradient(Hex("#FFF6C8"), Hex("#FFF6C8"), Hex("#FFC03A"), Hex("#FFC03A"));
                Outline(number, Hex("#2A0E5C"), 0.25f);
                plate.transform.Find("Caption").GetComponent<TMP_Text>().color = Hex("#D9C8FF");

                var check = (RectTransform)plate.transform.Find("Check");
                var checkImage = check.GetComponent<UnityEngine.UI.Image>();
                checkImage.sprite = JourneySprite("badge_passed");
                checkImage.preserveAspect = true;
                check.sizeDelta = new Vector2(78f, 78f);
                var oldLock = plate.transform.Find("Lock");
                if (oldLock != null)
                    Object.DestroyImmediate(oldLock.gameObject);
                var lockMark = Image(plate.transform, "Lock", null, Color.white);
                lockMark.sprite = JourneySprite("padlock");
                lockMark.preserveAspect = true;
                lockMark.rectTransform.anchorMin = lockMark.rectTransform.anchorMax = check.anchorMin;
                lockMark.rectTransform.anchoredPosition = check.anchoredPosition;
                lockMark.rectTransform.sizeDelta = new Vector2(58f, 72f);
                Set(row, "lockMark", lockMark.gameObject);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[JourneyArt] applied");
        }
    }
}
