using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI.Editor
{
    // Новый вид меню из набора Art/UI/Kit: фон-лаборатория, объёмные кнопки в шапке и нижняя навигация
    // вместо ряда круглых кнопок. Разовая сборка, как UiSceneBuilder: дальше правим префабы руками.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.MenuKitSetup.Apply
    public static class MenuKitSetup
    {
        const string KitDir = "Assets/_Game/Art/UI/Kit";
        const string LabArt = "Assets/_Game/Art/Menu/menu_lab.png";
        const string WorkshopArt = "Assets/_Game/Art/Menu/menu_workshop.png";
        const string MenuPrefab = "Assets/_Game/Prefabs/UI/Screens/MainMenuScreen.prefab";
        const string NavPrefab = "Assets/_Game/Prefabs/UI/Screens/BottomNav.prefab";
        const string MenuScene = "Assets/_Game/Scenes/Menu.unity";

        // 71 pt под баннер, как у BannerClearance; 1 pt = 2.5 единицы Canvas.
        const float BannerSpace = 177.5f;
        const float BarHeight = 190f;
        const float HighlightTop = 252f;
        const float PlayLift = 70f;

        static readonly (string name, string icon, string key, ScreenId target)[] Tabs =
        {
            ("Shop", "nav_shop", "menu_shop", ScreenId.Shop),
            ("Luck", "wheel", "menu_luck", ScreenId.Wheel),
            ("Home", "nav_home", "menu_home", ScreenId.Menu),
            ("Bonus", "calendar", "menu_bonus", ScreenId.Calendar),
            ("Levels", "nav_levels", "menu_levels", ScreenId.Levels),
        };

        [MenuItem("BottleSort/UI/Menu Kit (lab + bottom nav)")]
        public static void Apply()
        {
            ImportSprites();
            BuildMenu();
            PlaceNavInScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit] done");
        }

        static Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");

        static void ImportSprites()
        {
            foreach (string file in Directory.GetFiles(KitDir, "*.png"))
            {
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                string name = Path.GetFileNameWithoutExtension(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.spriteBorder = name == "nav_bar" ? new Vector4(48, 40, 48, 40)
                    : name == "pill" ? new Vector4(70, 0, 70, 0)
                    : Vector4.zero;
                foreach (string platform in new[] { "Android", "iPhone" })
                {
                    var settings = importer.GetPlatformTextureSettings(platform);
                    settings.overridden = true;
                    settings.maxTextureSize = 512;
                    settings.format = TextureImporterFormat.ASTC_4x4;
                    importer.SetPlatformTextureSettings(settings);
                }
                importer.SaveAndReimport();
            }

            var source = (TextureImporter)AssetImporter.GetAtPath(WorkshopArt);
            var lab = (TextureImporter)AssetImporter.GetAtPath(LabArt);
            var texture = new TextureImporterSettings();
            source.ReadTextureSettings(texture);
            lab.SetTextureSettings(texture);
            foreach (string platform in new[] { "Android", "iPhone" })
                lab.SetPlatformTextureSettings(source.GetPlatformTextureSettings(platform));
            lab.SaveAndReimport();
        }

        static void BuildMenu()
        {
            var root = PrefabUtility.LoadPrefabContents(MenuPrefab);
            var content = root.transform.Find("Content");
            var round = content.Find("RoundButtons");
            if (round != null)
            {
                BuildNav(round.Find("Shop/Label").GetComponent<TMP_Text>(), round.Find("Luck/Face/Badge"));
                Object.DestroyImmediate(round.gameObject);
            }

            RetargetWorkshop(root.transform.Find("Workshop"));
            SkinRoundButton(content.Find("Settings/Face"), Kit("btn_settings"));
            SkinRoundButton(content.Find("Gift/Face"), Kit("gift"));
            content.Find("Coins/Face/Coin").GetComponent<Image>().sprite = Kit("coin");
            var plus = content.Find("Coins/Face/Plus");
            SkinRoundButton(plus, Kit("btn_plus"));

            foreach (string name in new[] { "Play", "Play Shadow" })
                ((RectTransform)content.Find(name)).anchoredPosition += new Vector2(0f, PlayLift);

            PrefabUtility.SaveAsPrefabAsset(root, MenuPrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Объёмная кнопка из набора уже нарисована целиком: прячем старые обводку, градиент и линейную иконку.
        static void SkinRoundButton(Transform face, Sprite sprite)
        {
            var image = face.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            var gradient = face.GetComponent<UiGradient>();
            if (gradient != null)
                gradient.enabled = false;
            foreach (string child in new[] { "Border", "Icon", "Sheen" })
            {
                var node = face.Find(child);
                if (node != null)
                    node.gameObject.SetActive(false);
            }
        }

        // Координаты — в пикселях картинки 941×1672, y сверху.
        static void RetargetWorkshop(Transform workshop)
        {
            var art = workshop.Find("Art").GetComponent<Image>();
            art.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LabArt);
            // В новой картинке струя уже нарисована и изогнута, прямая поверх неё только мешает.
            workshop.Find("Art/Stream").gameObject.SetActive(false);

            var motion = new SerializedObject(workshop.GetComponent<MenuWorkshop>());
            var pins = motion.FindProperty("pins");
            void Pin(int index, float x, float y, float w, float h)
            {
                var pin = pins.GetArrayElementAtIndex(index);
                pin.FindPropertyRelative("center").vector2Value = new Vector2(x, y);
                pin.FindPropertyRelative("size").vector2Value = new Vector2(w, h);
            }
            Pin(0, 222, 385, 250, 250);
            Pin(1, 857, 300, 220, 220);
            Pin(2, 552, 290, 24, 24);
            Pin(3, 414, 358, 22, 22);
            Pin(4, 370, 445, 20, 20);
            Pin(5, 600, 262, 26, 26);
            Pin(6, 436, 305, 20, 20);
            for (int i = 8; i <= 10; i++)
                Pin(i, 520, 902, 120, 22);
            Pin(11, 520, 900, 40, 13);
            for (int i = 12; i <= 15; i++)
                Pin(i, 520, 897, 6, 6);
            motion.FindProperty("tank").rectValue = new Rect(455f, 910f, 130f, 80f);
            motion.FindProperty("dustArea").rectValue = new Rect(20f, 150f, 900f, 950f);
            motion.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildNav(TMP_Text labelTemplate, Transform badgeTemplate)
        {
            var nav = new GameObject("BottomNav", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)nav.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, HighlightTop);
            rect.anchoredPosition = new Vector2(0f, BannerSpace);

            var bar = Child("Bar", rect);
            Stretch(bar, 0f, BarHeight, -14f);
            var barImage = bar.gameObject.AddComponent<Image>();
            barImage.sprite = Kit("nav_bar");
            barImage.type = Image.Type.Sliced;
            barImage.raycastTarget = true;

            var highlight = Child("Highlight", rect);
            highlight.anchorMin = new Vector2(0.4f, 0f);
            highlight.anchorMax = new Vector2(0.6f, 0f);
            highlight.offsetMin = new Vector2(0f, -4f);
            highlight.offsetMax = new Vector2(0f, HighlightTop);
            var highlightImage = highlight.gameObject.AddComponent<Image>();
            highlightImage.sprite = Kit("nav_tab_active");
            highlightImage.raycastTarget = false;

            var tabsRoot = Child("Tabs", rect);
            Stretch(tabsRoot, 0f, BarHeight, 0f);

            var component = nav.AddComponent<BottomNav>();
            var so = new SerializedObject(component);
            so.FindProperty("tabsRoot").objectReferenceValue = tabsRoot;
            so.FindProperty("highlight").objectReferenceValue = highlight;
            so.FindProperty("iconLift").floatValue = 46f;
            var tabs = so.FindProperty("tabs");
            tabs.arraySize = Tabs.Length;

            for (int i = 0; i < Tabs.Length; i++)
            {
                var spec = Tabs[i];
                var tab = Child(spec.name, tabsRoot);
                var hit = tab.gameObject.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);
                var button = tab.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;

                var body = Child("Body", tab);
                Stretch(body, 0f, BarHeight, 0f);
                var press = tab.gameObject.AddComponent<PressScale>();
                var pressSo = new SerializedObject(press);
                pressSo.FindProperty("visual").objectReferenceValue = body;
                pressSo.ApplyModifiedPropertiesWithoutUndo();

                var icon = Child("Icon", body);
                icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
                icon.sizeDelta = new Vector2(136f, 136f);
                var iconImage = icon.gameObject.AddComponent<Image>();
                iconImage.sprite = Kit(spec.icon);
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;

                var label = Object.Instantiate(labelTemplate.gameObject, body).GetComponent<TMP_Text>();
                label.name = "Label";
                var labelRect = label.rectTransform;
                labelRect.anchorMin = new Vector2(0f, 0f);
                labelRect.anchorMax = new Vector2(1f, 0f);
                labelRect.pivot = new Vector2(0.5f, 0f);
                labelRect.sizeDelta = new Vector2(0f, 46f);
                labelRect.anchoredPosition = new Vector2(0f, 10f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 20f;
                label.fontSizeMax = labelTemplate.fontSize;
                label.raycastTarget = false;
                var localized = label.GetComponent<LocalizedText>();
                if (localized != null)
                {
                    var locSo = new SerializedObject(localized);
                    locSo.FindProperty("key").stringValue = spec.key;
                    locSo.ApplyModifiedPropertiesWithoutUndo();
                }
                label.text = Loc.Get(spec.key);

                var element = tabs.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("button").objectReferenceValue = button;
                element.FindPropertyRelative("icon").objectReferenceValue = icon;
                element.FindPropertyRelative("label").objectReferenceValue = label;
                element.FindPropertyRelative("target").enumValueIndex = (int)spec.target;

                if (spec.target == ScreenId.Wheel && badgeTemplate != null)
                {
                    var badge = (RectTransform)Object.Instantiate(badgeTemplate.gameObject, icon).transform;
                    badge.name = "Badge";
                    badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                    badge.anchoredPosition = new Vector2(-6f, -6f);
                    so.FindProperty("luckBadge").objectReferenceValue = badge.gameObject;
                    so.FindProperty("luckCount").objectReferenceValue = badge.GetComponentInChildren<TMP_Text>(true);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            component.FillForEditor();

            PrefabUtility.SaveAsPrefabAsset(nav, NavPrefab);
            Object.DestroyImmediate(nav);
        }

        static void PlaceNavInScene()
        {
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            var router = Object.FindAnyObjectByType<ScreenRouter>(FindObjectsInactive.Include);
            Transform safeArea = null;
            foreach (var rect in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (rect.name == "SafeArea")
                    safeArea = rect;

            var old = safeArea.Find("BottomNav");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var nav = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NavPrefab), safeArea);
            nav.transform.SetAsLastSibling();
            var so = new SerializedObject(nav.GetComponent<BottomNav>());
            so.FindProperty("router").objectReferenceValue = router;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Карта и магазин прокручиваются до верха нижней панели, а не под неё.
        [MenuItem("BottleSort/UI/Fit Levels and Shop Above Bottom Nav")]
        public static void FitScrollsAboveNav()
        {
            foreach (string name in new[] { "LevelMapScreen", "ShopScreen" })
            {
                string path = $"Assets/_Game/Prefabs/UI/Screens/{name}.prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(true))
                {
                    var rect = (RectTransform)scroll.transform;
                    Debug.Log($"[MenuKit] {name}/{scroll.name}: offsetMin {rect.offsetMin}, anchors {rect.anchorMin}-{rect.anchorMax}, " +
                              $"padding {scroll.content.GetComponent<LayoutGroup>()?.padding}");
                    rect.offsetMin = new Vector2(rect.offsetMin.x, BannerSpace + BarHeight + 6f);
                    var layout = scroll.content.GetComponent<LayoutGroup>();
                    if (layout != null && layout.padding.bottom > 60)
                        layout.padding.bottom = 40;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static RectTransform Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        // Полоса во всю ширину от bottom до top, с выносом за края на bleed.
        static void Stretch(RectTransform rect, float bottom, float top, float bleed)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(bleed, bottom);
            rect.offsetMax = new Vector2(-bleed, top);
        }
    }
}
