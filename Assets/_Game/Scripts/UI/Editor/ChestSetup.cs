using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Открытие сундука поверх победы: префаб Prefabs/UI/Screens/ChestOpening в сцене Game, ссылка у WinScreen.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.ChestSetup.Apply
    public static class ChestSetup
    {
        const string KitDir = "Assets/_Game/Art/UI/Kit";
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/ChestOpening.prefab";
        const string GameScene = "Assets/_Game/Scenes/Game.unity";

        static Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");

        [MenuItem("BottleSort/UI/Chest Opening")]
        public static void Apply()
        {
            LoadFonts();
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{KitDir}/btn_green.png");
            var border = new Vector4(90, 0, 90, 0);
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            Build();
            Place();
            AssetDatabase.SaveAssets();
            Debug.Log("[Chest] done");
        }

        static void Build()
        {
            var root = new GameObject("ChestOpening", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            var rect = ((RectTransform)root.transform).Fill();
            var group = Group(root);
            var chest = root.AddComponent<ChestOpening>();

            var dim = Image(rect, "Dim", null, new Color(0.01f, 0.02f, 0.08f, 0.85f), true);
            dim.rectTransform.Fill(-400, -400, -400, -400);
            var tap = dim.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;

            var title = Text(rect, "Title", DisplayFont, 32, Hex("#FFD957"), TextAlignmentOptions.Center, "chest_stars_title");
            UiKit.Shadow(title, Hex("#2A1200", 0.8f), -0.8f);
            Center(title.rectTransform, 0f, 560f, 960f, 120f);

            var rays = Image(rect, "Rays", "rays", new Color(1f, 0.85f, 0.45f, 0.55f));
            Center(rays.rectTransform, 0f, 140f, 1300f, 1300f);
            var glow = Image(rect, "Glow", "glow", new Color(1f, 0.8f, 0.35f, 0.3f));
            Center(glow.rectTransform, 0f, 140f, 860f, 860f);
            var box = Image(rect, "Chest", null, Color.white);
            box.sprite = Kit("nav_rewards");
            box.preserveAspect = true;
            Center(box.rectTransform, 0f, 140f, 460f, 460f);

            var hint = Text(rect, "Hint", DisplayFont, 21, Color.white, TextAlignmentOptions.Center, "chest_tap_to_open");
            UiKit.Shadow(hint, Hex("#0A1240", 0.8f));
            Center(hint.rectTransform, 0f, -190f, 900f, 80f);

            var row = Node("Rewards", rect);
            Center(row, 0f, -250f, 10f, 10f);
            var coins = Slot(row, "Coins", Kit("coin"), null);
            var undo = Slot(row, "Undo", Kit("token_blank"), "icon_undo");
            var hints = Slot(row, "Hints", Kit("token_blank"), "icon_hint");
            var bottles = Slot(row, "Bottles", Kit("token_blank"), "icon_add_bottle");

            var claim = Image(rect, "Claim", null, Color.white, true);
            claim.sprite = Kit("btn_green");
            claim.type = UnityEngine.UI.Image.Type.Sliced;
            var claimRect = claim.rectTransform;
            claimRect.anchorMin = claimRect.anchorMax = new Vector2(0.5f, 0f);
            claimRect.anchoredPosition = new Vector2(0f, 300f);
            claimRect.sizeDelta = new Vector2(560f, 170f);
            var label = Text(claimRect, "Label", DisplayFont, 28, Color.white, TextAlignmentOptions.Center, "gift_claim");
            UiKit.Shadow(label, Hex("#14530A", 0.8f), -0.8f);
            label.rectTransform.Fill(0, 0, 0, 3);
            var claimButton = UiKit.Button(claim.gameObject);

            var sparks = Node("Sparks", rect).Fill();
            var flash = Image(rect, "Flash", null, new Color(1f, 1f, 1f, 0f));
            flash.rectTransform.Fill(-400, -400, -400, -400);

            Set(chest, "group", group);
            Set(chest, "tapArea", tap);
            Set(chest, "chest", box.rectTransform);
            Set(chest, "chestImage", box);
            Set(chest, "glow", glow);
            Set(chest, "rays", rays.rectTransform);
            Set(chest, "flash", flash);
            Set(chest, "title", title.GetComponent<LocalizedText>());
            Set(chest, "hint", hint.GetComponent<LocalizedText>());
            SetSlot(chest, "coins", coins);
            SetSlot(chest, "undo", undo);
            SetSlot(chest, "hints", hints);
            SetSlot(chest, "bottles", bottles);
            Set(chest, "slotsRow", row);
            Set(chest, "claimButton", claimButton);
            Set(chest, "sparkLayer", sparks);
            Set(chest, "sparkSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Menu/sparkle.png"));

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        static (RectTransform root, TMP_Text count) Slot(RectTransform row, string name, Sprite face, string icon)
        {
            var root = Node(name, row);
            Center(root, 0f, 0f, 180f, 230f);
            var image = Image(root, "Icon", null, Color.white);
            image.sprite = face;
            image.preserveAspect = true;
            Center(image.rectTransform, 0f, 30f, 160f, 160f);
            if (icon != null)
            {
                var glyph = Image(image.transform, "Glyph", icon, Color.white);
                glyph.rectTransform.Fill(14, 14, 14, 14);
            }
            var count = Text(root, "Count", DisplayFont, 22, Color.white, TextAlignmentOptions.Center);
            UiKit.Outline(count, Hex("#0A1240"), 0.25f);
            count.text = "+1";
            Center(count.rectTransform, 0f, -85f, 200f, 70f);
            return (root, count);
        }

        static void SetSlot(Object target, string field, (RectTransform root, TMP_Text count) slot)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            property.FindPropertyRelative("root").objectReferenceValue = slot.root;
            property.FindPropertyRelative("count").objectReferenceValue = slot.count;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Center(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        static void Place()
        {
            var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            var win = Object.FindAnyObjectByType<WinScreen>(FindObjectsInactive.Include);
            var safeArea = win.transform.parent;
            var old = safeArea.Find("ChestOpening");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), safeArea);
            instance.transform.SetAsLastSibling();
            instance.SetActive(false);
            Set(win, "chestOpening", instance.GetComponent<ChestOpening>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
