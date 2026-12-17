using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Вторая часть нового меню: баннера в меню нет, панель внизу; вкладки Удача и Бонус — экраны;
    // аватар в шапке, экраны «Профиль» и «Рейтинг»; без логотипа. Разовая сборка, дальше правим руками.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.MenuProfileSetup.Apply
    public static class MenuProfileSetup
    {
        const string ScreensDir = "Assets/_Game/Prefabs/UI/Screens";
        const string MenuScene = "Assets/_Game/Scenes/Menu.unity";
        const string KitDir = "Assets/_Game/Art/UI/Kit";
        const string FramesDir = "Assets/_Game/Art/Resources/AvatarFrames";
        const string AvatarsDir = "Assets/_Game/Art/Resources/Avatars";

        const float BarHeight = 190f;
        const float PlayY = 420f;
        static readonly Color Ink = Hex("#14245C");
        static readonly Color InkSoft = Hex("#3B5AA8");
        static readonly Color Outline = Hex("#0A1240");

        [MenuItem("BottleSort/UI/Menu Kit 2 (profile, rating, nav at bottom)")]
        public static void Apply()
        {
            LoadFonts();
            PrepareArt();
            PatchNav();
            PatchMenu();
            PatchScroll("LevelMapScreen", 0f);
            PatchScroll("ShopScreen", BarHeight + 6f);
            BuildProfile();
            BuildRating();
            PlaceInScene("ProfileScreen", "RatingScreen");
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] done");
        }

        // Правки после первой сборки: экраны профиля и рейтинга заново, панель и шапка в сцене без старых переопределений,
        // колесо ужимается над панелью.
        // Слева от «Играть» — сундук за звёзды с полоской до следующего, справа — карта уровней.
        public static void AddChestProgress()
        {
            LoadFonts();
            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var content = root.transform.Find("Content");
            var screen = root.GetComponent<MainMenuScreen>();
            var old = content.Find("Chest");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var levels = (RectTransform)content.Find("Levels");

            var chest = Node("Chest", content);
            chest.anchorMin = chest.anchorMax = new Vector2(0f, 0f);
            chest.pivot = new Vector2(0.5f, 0.5f);
            chest.anchoredPosition = new Vector2(118f, levels.anchoredPosition.y);
            chest.sizeDelta = new Vector2(170f, 170f);
            var icon = Image(chest, "Icon", null, Color.white);
            icon.sprite = Kit("nav_rewards");
            icon.preserveAspect = true;
            icon.rectTransform.Fill();
            Motion(icon.gameObject, IdleMotion.Kind.Float, 2.6f, 6f);

            var bar = Rounded(chest, "Bar", 9, Hex("#0B1240", 0.85f));
            bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            bar.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            bar.rectTransform.sizeDelta = new Vector2(180f, 44f);
            var fillArea = Node("FillArea", bar.transform).Fill(1.5f, 1.5f, 1.5f, 1.5f);
            var fill = Rounded(fillArea, "Fill", 8, Color.white);
            Gradient(fill, Hex("#FFE066"), Hex("#FF9A1F"));
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0.4f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var label = Text(bar.transform, "Label", DisplayFont, 14, Color.white, TextAlignmentOptions.Center);
            UiKit.Outline(label, Outline, 0.25f);
            label.text = "12/30";
            label.rectTransform.Fill();

            Set(screen, "chestButton", UiKit.Button(chest.gameObject, icon.transform));
            Set(screen, "chestFill", fill.rectTransform);
            Set(screen, "chestProgress", label);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] chest");
        }

        // Иконки вкладок крупнее: почти во всю высоту плиты, у активной — подъём поменьше, чтобы не вылезала.
        public static void BiggerNavIcons()
        {
            string path = $"{ScreensDir}/BottomNav.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (Transform tab in root.transform.Find("Tabs"))
                ((RectTransform)tab.Find("Body/Icon")).sizeDelta = new Vector2(146f, 146f);
            var nav = new SerializedObject(root.GetComponent<BottomNav>());
            nav.FindProperty("iconLift").floatValue = 30f;
            nav.FindProperty("activeIconScale").floatValue = 1.14f;
            nav.FindProperty("inactiveIconTint").floatValue = 0.9f;
            nav.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] nav icons");
        }

        // Второй фон-лаборатория (стол, окно со звёздами, полки с обеих сторон): точки свечения и анимации под него.
        static readonly (string name, float x, float y, float size, string color, float alpha, float flicker, float speed)[] Glows2 =
        {
            ("Window", 480, 520, 620, "#4D7BFF", 0.12f, 0.05f, 0.22f),
            ("Pour Flask", 395, 730, 360, "#FF6BD5", 0.2f, 0.08f, 0.35f),
            ("Lower Flask", 535, 950, 280, "#6BB8FF", 0.3f, 0.1f, 0.5f),
            ("Desk Lamp", 728, 850, 210, "#FFC266", 0.34f, 0.08f, 0.9f),
            ("Table Purple", 178, 982, 110, "#C86BFF", 0.22f, 0.09f, 0.5f),
            ("Table Cyan", 248, 990, 110, "#5FE3FF", 0.22f, 0.09f, 0.45f),
            ("Shelf 1", 48, 372, 110, "#FF4D4D", 0.2f, 0.09f, 0.55f),
            ("Shelf 2", 118, 380, 110, "#4DFFB8", 0.2f, 0.09f, 0.48f),
            ("Shelf 3", 38, 550, 110, "#4DA6FF", 0.2f, 0.09f, 0.6f),
            ("Shelf 4", 88, 560, 110, "#FFD23D", 0.2f, 0.09f, 0.44f),
            ("Shelf 5", 138, 565, 110, "#7CFF5C", 0.2f, 0.09f, 0.52f),
            ("Shelf 6", 28, 730, 110, "#FF9A3D", 0.2f, 0.09f, 0.4f),
            ("Shelf 7", 128, 740, 110, "#C86BFF", 0.2f, 0.09f, 0.58f),
            ("Shelf 8", 38, 912, 110, "#FF4D4D", 0.2f, 0.09f, 0.47f),
            ("Shelf 9", 778, 462, 110, "#FF8A3D", 0.2f, 0.09f, 0.53f),
            ("Shelf 10", 838, 430, 110, "#B86BFF", 0.2f, 0.09f, 0.42f),
            ("Shelf 11", 908, 410, 110, "#6B8BFF", 0.2f, 0.09f, 0.57f),
            ("Shelf 12", 778, 605, 110, "#4D8BFF", 0.2f, 0.09f, 0.46f),
            ("Shelf 13", 838, 605, 110, "#5FE3FF", 0.2f, 0.09f, 0.5f),
            ("Shelf 14", 908, 580, 110, "#7CFF5C", 0.2f, 0.09f, 0.43f),
            ("Shelf 15", 838, 930, 110, "#4DA6FF", 0.2f, 0.09f, 0.55f),
            ("Shelf 16", 898, 920, 110, "#FFD23D", 0.2f, 0.09f, 0.49f),
        };

        public static void UseLabTwo()
        {
            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var workshop = root.transform.Find("Workshop");
            var art = workshop.Find("Art");
            foreach (Transform child in art)
                if (child.name.StartsWith("Glow "))
                    Object.DestroyImmediate(child.gameObject, true);
            // ссылки на удалённые ореолы стали пустыми — чистим списки
            var motion = new SerializedObject(workshop.GetComponent<MenuWorkshop>());
            var pins = motion.FindProperty("pins");
            for (int i = pins.arraySize - 1; i >= 0; i--)
                if (pins.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue == null)
                    pins.DeleteArrayElementAtIndex(i);
            var lamps = motion.FindProperty("lamps");
            for (int i = lamps.arraySize - 1; i >= 0; i--)
                if (lamps.GetArrayElementAtIndex(i).FindPropertyRelative("glow").objectReferenceValue == null)
                    lamps.DeleteArrayElementAtIndex(i);

            void Pin(int index, float x, float y, float w, float h)
            {
                var pin = pins.GetArrayElementAtIndex(index);
                pin.FindPropertyRelative("center").vector2Value = new Vector2(x, y);
                pin.FindPropertyRelative("size").vector2Value = new Vector2(w, h);
            }
            Pin(0, 244, 580, 240, 240);
            Pin(1, 888, 750, 220, 220);
            Pin(2, 418, 400, 22, 22);
            Pin(3, 558, 340, 26, 26);
            Pin(4, 338, 520, 20, 20);
            Pin(5, 618, 600, 24, 24);
            Pin(6, 640, 700, 20, 20);
            for (int i = 8; i <= 10; i++)
                Pin(i, 535, 938, 110, 20);
            Pin(11, 535, 936, 36, 12);
            for (int i = 12; i <= 15; i++)
                Pin(i, 535, 934, 6, 6);
            motion.FindProperty("tank").rectValue = new Rect(482f, 945f, 106f, 60f);
            motion.FindProperty("dustArea").rectValue = new Rect(20f, 250f, 900f, 900f);
            motion.ApplyModifiedPropertiesWithoutUndo();

            var template = art.Find("Lamp Glow").GetComponent<Image>();
            motion.Update();
            foreach (var glow in Glows2)
            {
                var image = Object.Instantiate(template, art);
                image.name = "Glow " + glow.name;
                image.transform.SetSiblingIndex(template.transform.GetSiblingIndex());
                image.color = Hex(glow.color, glow.alpha);
                image.raycastTarget = false;
                pins.arraySize++;
                var pin = pins.GetArrayElementAtIndex(pins.arraySize - 1);
                pin.FindPropertyRelative("target").objectReferenceValue = image.rectTransform;
                pin.FindPropertyRelative("center").vector2Value = new Vector2(glow.x, glow.y);
                pin.FindPropertyRelative("size").vector2Value = new Vector2(glow.size, glow.size);
                lamps.arraySize++;
                var lamp = lamps.GetArrayElementAtIndex(lamps.arraySize - 1);
                lamp.FindPropertyRelative("glow").objectReferenceValue = image;
                lamp.FindPropertyRelative("alpha").floatValue = glow.alpha;
                lamp.FindPropertyRelative("flicker").floatValue = glow.flicker;
                lamp.FindPropertyRelative("speed").floatValue = glow.speed;
            }
            motion.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] lab two");
        }

        // Падающая звезда за окном мастерской: маска по стеклу окна, хвост, голова-искра и вспышка.
        public static void AddShootingStar()
        {
            string tailPath = "Assets/_Game/Art/Menu/meteor_tail.png";
            AssetDatabase.ImportAsset(tailPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(tailPath);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            var tailSprite = AssetDatabase.LoadAssetAtPath<Sprite>(tailPath);
            var sparkle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Menu/sparkle.png");

            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var workshop = root.transform.Find("Workshop");
            var art = workshop.Find("Art");
            var old = art.Find("Window Sky");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var sky = new GameObject("Window Sky", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            sky.SetParent(art, false);
            sky.SetSiblingIndex(1);
            sky.GetComponent<RectMask2D>().softness = new Vector2Int(10, 10);

            Image Part(string name, Sprite sprite, Color color, Vector2 pivot)
            {
                var image = Image(sky, name, null, color);
                image.sprite = sprite;
                image.raycastTarget = false;
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                image.rectTransform.pivot = pivot;
                image.enabled = false;
                return image;
            }
            var tail = Part("Meteor Tail", tailSprite, Hex("#CFE8FF", 0f), new Vector2(1f, 0.5f));
            var head = Part("Meteor Head", sparkle, Hex("#FFFFFF", 0f), new Vector2(0.5f, 0.5f));
            var flash = Part("Meteor Flash", sparkle, Hex("#FFF1C4", 0f), new Vector2(0.5f, 0.5f));

            var motion = new SerializedObject(workshop.GetComponent<MenuWorkshop>());
            var pins = motion.FindProperty("pins");
            for (int i = pins.arraySize - 1; i >= 0; i--)
                if (pins.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue == null)
                    pins.DeleteArrayElementAtIndex(i);
            pins.arraySize++;
            var pin = pins.GetArrayElementAtIndex(pins.arraySize - 1);
            pin.FindPropertyRelative("target").objectReferenceValue = sky;
            // Стекло окна на картинке 941×1672: от 300 до 672 по x, от 290 до 870 по y (арка сверху срезана).
            pin.FindPropertyRelative("center").vector2Value = new Vector2(486f, 600f);
            pin.FindPropertyRelative("size").vector2Value = new Vector2(360f, 520f);
            motion.FindProperty("windowSky").objectReferenceValue = sky;
            motion.FindProperty("meteorTail").objectReferenceValue = tail;
            motion.FindProperty("meteorHead").objectReferenceValue = head;
            motion.FindProperty("meteorFlash").objectReferenceValue = flash;
            var glow = art.Find("Glow Window");
            motion.FindProperty("windowGlow").objectReferenceValue = glow != null ? glow.GetComponent<Image>() : null;
            motion.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] shooting star");
        }

        // Третий лист: иконки статистики и карандаш в профиле, машущий персонаж на главной.
        public static void UseSheetThree() => UseSheetThree(true);

        public static void PlaceMascot() => UseSheetThree(false);

        static void UseSheetThree(bool rebuildProfile)
        {
            LoadFonts();
            if (rebuildProfile)
            {
                BuildProfile();
                PlaceInScene("ProfileScreen");
            }
            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var content = root.transform.Find("Content");
            var old = content.Find("Mascot");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var play = (RectTransform)content.Find("Play");
            var mascot = Image(content, "Mascot", null, Color.white);
            mascot.sprite = Kit("mascot");
            mascot.preserveAspect = true;
            mascot.raycastTarget = false;
            var rect = mascot.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            // Сидит на правом краю кнопки «Играть» и машет, поверх кнопки.
            rect.anchoredPosition = new Vector2(play.sizeDelta.x * 0.5f, play.anchoredPosition.y + play.sizeDelta.y * 0.5f + 70f);
            rect.sizeDelta = new Vector2(160f, 145f);
            rect.SetSiblingIndex(play.GetSiblingIndex() + 1);
            Motion(mascot.gameObject, IdleMotion.Kind.Float, 2.4f, 8f);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] sheet three");
        }

        // Плита чуть выше (175), панель меньше уходит в отступ под жестовую полоску, иконки по центру плиты.
        const float TallBar = 175f;
        const float TallTop = 232f;

        public static void NavTallCentered()
        {
            string path = $"{ScreensDir}/BottomNav.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, TallTop);
            var bar = (RectTransform)root.transform.Find("Bar");
            bar.offsetMax = new Vector2(bar.offsetMax.x, TallBar);
            var highlight = (RectTransform)root.transform.Find("Highlight");
            highlight.offsetMax = new Vector2(highlight.offsetMax.x, TallTop);
            var tabs = (RectTransform)root.transform.Find("Tabs");
            tabs.offsetMax = new Vector2(tabs.offsetMax.x, TallBar);
            foreach (Transform tab in tabs)
            {
                var body = (RectTransform)tab.Find("Body");
                body.offsetMax = new Vector2(body.offsetMax.x, TallBar);
                var icon = (RectTransform)body.Find("Icon");
                icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
                icon.sizeDelta = new Vector2(140f, 140f);
                var label = (RectTransform)body.Find("Label");
                label.anchoredPosition = new Vector2(0f, 8f);
            }
            var nav = new SerializedObject(root.GetComponent<BottomNav>());
            nav.FindProperty("iconLift").floatValue = 26f;
            nav.FindProperty("sinkIntoInset").floatValue = 0.35f;
            nav.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);

            PatchScroll("ShopScreen", TallBar + 8f);
            string wheelPath = $"{ScreensDir}/WheelPopup.prefab";
            var wheel = PrefabUtility.LoadPrefabContents(wheelPath);
            var fit = (RectTransform)wheel.transform.Find("Content/Fit");
            fit.offsetMin = new Vector2(fit.offsetMin.x, TallTop + 10f);
            PrefabUtility.SaveAsPrefabAsset(wheel, wheelPath);
            PrefabUtility.UnloadPrefabContents(wheel);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] nav tall");
        }

        // Подложка активной вкладки до самого низа экрана (тянется серединой, купол не искажается), иконки крупнее.
        public static void NavHighlightToBottom()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{KitDir}/nav_tab_active.png");
            var border = new Vector4(60, 40, 60, 110);
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            string path = $"{ScreensDir}/BottomNav.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var highlight = (RectTransform)root.transform.Find("Highlight");
            var image = highlight.GetComponent<Image>();
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var bar = (RectTransform)root.transform.Find("Bar");
            highlight.offsetMin = new Vector2(highlight.offsetMin.x, bar.offsetMin.y);
            foreach (Transform tab in root.transform.Find("Tabs"))
            {
                var icon = (RectTransform)tab.Find("Body/Icon");
                icon.sizeDelta = new Vector2(158f, 158f);
                icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
            }
            var nav = new SerializedObject(root.GetComponent<BottomNav>());
            nav.FindProperty("iconLift").floatValue = 30f;
            nav.FindProperty("activeIconScale").floatValue = 1.06f;
            nav.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] highlight to bottom");
        }

        // Главная: без персонажа над «Играть», сундук и карта столбиком слева; «Играть» — зелёная с золотой рамкой
        // и одной крупной надписью «Уровень N» светлыми буквами с тёмно-зелёной обводкой.
        public static void MenuPlayStyle()
        {
            LoadFonts();
            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var content = root.transform.Find("Content");

            var mascot = content.Find("Mascot");
            if (mascot != null)
                Object.DestroyImmediate(mascot.gameObject);

            // Столбик слева под шапкой: сундук сверху, карта под ним.
            var chest = (RectTransform)content.Find("Chest");
            var levels = (RectTransform)content.Find("Levels");
            foreach (var (item, y) in new[] { (chest, -330f), (levels, -580f) })
            {
                item.anchorMin = item.anchorMax = new Vector2(0f, 1f);
                item.pivot = new Vector2(0.5f, 0.5f);
                item.anchoredPosition = new Vector2(118f, y);
                item.sizeDelta = new Vector2(170f, 170f);
            }

            var play = content.Find("Play");
            var face = play.Find("Face");
            face.GetComponent<UiGradient>().SetColors(Hex("#93E84E"), Hex("#3DAA22"));
            var border = face.Find("Border").GetComponent<Image>();
            border.color = Hex("#F7C94A");
            border.pixelsPerUnitMultiplier = 0.5f;
            var depth = play.Find("Depth").GetComponent<Image>();
            depth.color = Hex("#9A6A14");
            play.Find("Face/Title").gameObject.SetActive(false);
            var level = play.Find("Face/Level").GetComponent<TMP_Text>();
            level.font = DisplayFont;
            level.enableAutoSizing = true;
            level.fontSizeMin = 50f;
            level.fontSizeMax = 100f;
            level.color = Hex("#FFF6DC");
            level.alignment = TextAlignmentOptions.Center;
            UiKit.Outline(level, Hex("#1E5E12"), 0.28f);
            var levelRect = level.rectTransform;
            levelRect.anchorMin = Vector2.zero;
            levelRect.anchorMax = Vector2.one;
            levelRect.pivot = new Vector2(0.5f, 0.5f);
            levelRect.offsetMin = new Vector2(50f, 22f);
            levelRect.offsetMax = new Vector2(-50f, -18f);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] play style");
        }

        // Кнопка «Уровень N» как в референсе: глянцевая зелёная таблетка из набора, толстая золотая рамка с тёмной
        // кромкой, толстые кремовые буквы с тёмно-зелёной обводкой и тенью.
        public static void PlayButtonGold()
        {
            LoadFonts();
            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var play = (RectTransform)root.transform.Find("Content/Play");
            var face = (RectTransform)play.Find("Face");
            play.sizeDelta = new Vector2(600f, 190f);

            foreach (string name in new[] { "RimEdge", "Rim" })
            {
                var old = play.Find(name);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }
            var edge = Rounded(play, "RimEdge", 40, Hex("#4A2E05"));
            edge.rectTransform.Fill(-20, -20, -20, -26);
            edge.transform.SetSiblingIndex(face.GetSiblingIndex());
            var rim = Rounded(play, "Rim", 38, Color.white);
            Gradient(rim, Hex("#FFE98A"), Hex("#E0A021"));
            rim.rectTransform.Fill(-14, -14, -14, -18);
            rim.transform.SetSiblingIndex(face.GetSiblingIndex());
            var depth = play.Find("Depth");
            if (depth != null)
                depth.gameObject.SetActive(false);

            var faceImage = face.GetComponent<Image>();
            faceImage.sprite = Kit("btn_green");
            faceImage.type = UnityEngine.UI.Image.Type.Sliced;
            faceImage.pixelsPerUnitMultiplier = 0.9f;
            faceImage.color = Color.white;
            var gradient = face.GetComponent<UiGradient>();
            if (gradient != null)
                gradient.enabled = false;
            foreach (string hidden in new[] { "Border", "Gloss" })
            {
                var node = face.Find(hidden);
                if (node != null)
                    node.gameObject.SetActive(false);
            }

            var level = face.Find("Level").GetComponent<TMP_Text>();
            level.font = DisplayFont;
            level.fontSharedMaterial = PlayLabelMaterial(DisplayFont);
            level.color = Hex("#FFF4D6");
            level.enableAutoSizing = true;
            level.fontSizeMin = 60f;
            level.fontSizeMax = 104f;
            level.characterSpacing = 2f;
            var rect = level.rectTransform;
            rect.offsetMin = new Vector2(46f, 26f);
            rect.offsetMax = new Vector2(-46f, -20f);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] play gold");
        }

        // Толстая обводка без «похудения» букв: лицо расширяем ровно на ширину обводки, снизу мягкая тень.
        static Material PlayLabelMaterial(TMP_FontAsset font)
        {
            const string path = "Assets/_Game/Fonts/Effects/Play Label.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material) { name = "Play Label" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor("_OutlineColor", Hex("#1F5A10"));
            material.SetFloat("_OutlineWidth", 0.3f);
            material.SetFloat("_FaceDilate", 0.3f);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", Hex("#0E3306", 0.7f));
            material.SetFloat("_UnderlayOffsetY", -0.9f);
            material.SetFloat("_UnderlayDilate", 0.35f);
            material.SetFloat("_UnderlaySoftness", 0.15f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // Вернуть прежнюю «ИГРАТЬ / Уровень N» из сохранённой копии префаба (Prefabs/UI/OldMenuTemp.prefab),
        // оставив новое место кнопки; блик обрезать по форме кнопки маской.
        public static void RestorePlayButton()
        {
            const string oldPath = "Assets/_Game/Prefabs/UI/OldMenuTemp.prefab";
            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var old = PrefabUtility.LoadPrefabContents(oldPath);
            var root = PrefabUtility.LoadPrefabContents(path);
            var content = root.transform.Find("Content");
            var current = (RectTransform)content.Find("Play");
            var position = current.anchoredPosition;
            int index = current.GetSiblingIndex();

            var restored = (RectTransform)Object.Instantiate(old.transform.Find("Content/Play").gameObject, content).transform;
            restored.name = "Play";
            restored.SetSiblingIndex(index);
            restored.anchoredPosition = position;
            Object.DestroyImmediate(current.gameObject);

            var screen = root.GetComponent<MainMenuScreen>();
            Set(screen, "playButton", restored.GetComponent<Button>());
            Set(screen, "playLevel", restored.Find("Face/Level").GetComponent<LocalizedText>());
            // Появление меню знало старую кнопку: ставим новую на место пустой ссылки.
            foreach (var motion in root.GetComponentsInChildren<ScreenMotion>(true))
            {
                var so = new SerializedObject(motion);
                var steps = so.FindProperty("steps");
                for (int i = 0; steps != null && i < steps.arraySize; i++)
                {
                    var target = steps.GetArrayElementAtIndex(i).FindPropertyRelative("target");
                    if (target.objectReferenceValue == null)
                        target.objectReferenceValue = restored;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Блик едет по лицу кнопки и не должен выходить за её скругления.
            var face = restored.Find("Face");
            var mask = face.GetComponent<Mask>();
            if (mask == null)
                mask = face.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            PrefabUtility.UnloadPrefabContents(old);
            AssetDatabase.DeleteAsset(oldPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] play restored");
        }

        public static void RebuildRating()
        {
            LoadFonts();
            PrepareArt();
            BuildRating();
            PlaceInScene("RatingScreen");
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] rating");
        }

        public static void Rebuild()
        {
            LoadFonts();
            BuildProfile();
            BuildRating();
            PlaceInScene("ProfileScreen", "RatingScreen");
            FitWheelAboveNav();
            FixMenuScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] rebuilt");
        }

        // Компактная панель у самого низа: плита 150, подложка активной вкладки до 200, иконки 112.
        const float CompactBar = 150f;
        const float CompactTop = 200f;

        public static void Compact()
        {
            string path = $"{ScreensDir}/BottomNav.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, CompactTop);
            var bar = (RectTransform)root.transform.Find("Bar");
            bar.offsetMax = new Vector2(bar.offsetMax.x, CompactBar);
            var highlight = (RectTransform)root.transform.Find("Highlight");
            highlight.offsetMin = new Vector2(highlight.offsetMin.x, -4f);
            highlight.offsetMax = new Vector2(highlight.offsetMax.x, CompactTop);
            var tabs = (RectTransform)root.transform.Find("Tabs");
            tabs.offsetMax = new Vector2(tabs.offsetMax.x, CompactBar);
            foreach (Transform tab in tabs)
            {
                var body = (RectTransform)tab.Find("Body");
                body.offsetMax = new Vector2(body.offsetMax.x, CompactBar);
                ((RectTransform)body.Find("Icon")).sizeDelta = new Vector2(112f, 112f);
                var label = (RectTransform)body.Find("Label");
                label.sizeDelta = new Vector2(label.sizeDelta.x, 40f);
                label.anchoredPosition = new Vector2(0f, 4f);
            }
            var nav = new SerializedObject(root.GetComponent<BottomNav>());
            nav.FindProperty("iconLift").floatValue = 34f;
            nav.FindProperty("activeIconScale").floatValue = 1.2f;
            nav.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);

            string menuPath = $"{ScreensDir}/MainMenuScreen.prefab";
            var menu = PrefabUtility.LoadPrefabContents(menuPath);
            var content = menu.transform.Find("Content");
            var play = (RectTransform)content.Find("Play");
            var playShadow = (RectTransform)content.Find("Play Shadow");
            float gap = play.anchoredPosition.y - playShadow.anchoredPosition.y;
            const float playY = 345f;
            play.anchoredPosition = new Vector2(play.anchoredPosition.x, playY);
            playShadow.anchoredPosition = new Vector2(playShadow.anchoredPosition.x, playY - gap);
            var levels = (RectTransform)content.Find("Levels");
            levels.anchoredPosition = new Vector2(levels.anchoredPosition.x, playY + 12f);
            PrefabUtility.SaveAsPrefabAsset(menu, menuPath);
            PrefabUtility.UnloadPrefabContents(menu);

            PatchScroll("ShopScreen", CompactBar + 6f);
            string wheelPath = $"{ScreensDir}/WheelPopup.prefab";
            var wheel = PrefabUtility.LoadPrefabContents(wheelPath);
            var fit = (RectTransform)wheel.transform.Find("Content/Fit");
            fit.offsetMin = new Vector2(fit.offsetMin.x, CompactTop + 10f);
            PrefabUtility.SaveAsPrefabAsset(wheel, wheelPath);
            PrefabUtility.UnloadPrefabContents(wheel);
            FixMenuScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] compact");
        }

        static void FitWheelAboveNav()
        {
            string path = $"{ScreensDir}/WheelPopup.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var fit = (RectTransform)root.transform.Find("Content/Fit");
            // Над панелью и над поднятой подложкой активной вкладки.
            fit.offsetMin = new Vector2(fit.offsetMin.x, 262f);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void FixMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            var nav = Object.FindAnyObjectByType<BottomNav>(FindObjectsInactive.Include);
            ((RectTransform)nav.transform).anchoredPosition = Vector2.zero;
            var menu = Object.FindAnyObjectByType<MainMenuScreen>(FindObjectsInactive.Include);
            var content = menu.transform.Find("Content");
            foreach (string name in new[] { "Settings", "Coins", "Gift", "Play", "Play Shadow", "Logo" })
            {
                var child = content.Find(name);
                if (child == null)
                    continue;
                PrefabUtility.RevertObjectOverride(child, InteractionMode.AutomatedAction);
                PrefabUtility.RevertObjectOverride(child.gameObject, InteractionMode.AutomatedAction);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");

        static void PrepareArt()
        {
            if (!AssetDatabase.IsValidFolder(FramesDir))
                AssetDatabase.CreateFolder("Assets/_Game/Art/Resources", "AvatarFrames");
            if (!AssetDatabase.IsValidFolder(AvatarsDir))
                AssetDatabase.CreateFolder("Assets/_Game/Art/Resources", "Avatars");
            foreach (var frame in Avatars.Frames)
            {
                string from = $"{KitDir}/{frame.id}.png";
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(from) != null)
                    AssetDatabase.MoveAsset(from, $"{FramesDir}/{frame.id}.png");
            }

            Slice("card_blue", new Vector4(80, 70, 80, 70));
            Slice("card_light", new Vector4(60, 60, 60, 60));
            Slice("header_tab", new Vector4(80, 30, 80, 70));
            Slice("card_gold", new Vector4(80, 70, 80, 70));
        }

        static void Slice(string name, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{KitDir}/{name}.png");
            if (importer.spriteBorder == border)
                return;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        // Панель стоит прямо на нижнем краю safe area, а плита уходит под жестовую полоску до края экрана.
        static void PatchNav()
        {
            string path = $"{ScreensDir}/BottomNav.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            ((RectTransform)root.transform).anchoredPosition = Vector2.zero;
            var bar = (RectTransform)root.transform.Find("Bar");
            bar.offsetMin = new Vector2(bar.offsetMin.x, -240f);

            var tab = root.transform.Find("Tabs/Levels") ?? root.transform.Find("Tabs/Rating");
            tab.name = "Rating";
            tab.Find("Body/Icon").GetComponent<Image>().sprite = Kit("nav_leaders");
            var label = tab.Find("Body/Label");
            Set(label.GetComponent<LocalizedText>(), "key", "menu_rating");
            label.GetComponent<TMP_Text>().text = Loc.Get("menu_rating");

            var nav = root.GetComponent<BottomNav>();
            var so = new SerializedObject(nav);
            var tabs = so.FindProperty("tabs");
            tabs.GetArrayElementAtIndex(tabs.arraySize - 1).FindPropertyRelative("target").enumValueIndex = (int)ScreenId.Rating;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void PatchMenu()
        {
            string path = $"{ScreensDir}/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var content = root.transform.Find("Content");
            var screen = root.GetComponent<MainMenuScreen>();

            var logo = content.Find("Logo");
            if (logo != null)
                logo.gameObject.SetActive(false);

            // Шапка как в референсе: слева аватар и подарок, справа монеты и настройки.
            var settings = (RectTransform)content.Find("Settings");
            settings.anchorMin = settings.anchorMax = settings.pivot = new Vector2(1f, 1f);
            settings.anchoredPosition = new Vector2(-40f, -25f);
            var coins = (RectTransform)content.Find("Coins");
            coins.anchoredPosition = new Vector2(-40f - settings.sizeDelta.x - 22f, coins.anchoredPosition.y);
            var gift = (RectTransform)content.Find("Gift");
            gift.anchoredPosition = new Vector2(215f, gift.anchoredPosition.y);

            if (content.Find("Profile") == null)
            {
                var profile = Node("Profile", content);
                profile.anchorMin = profile.anchorMax = profile.pivot = new Vector2(0f, 1f);
                profile.anchoredPosition = new Vector2(40f, -18f);
                profile.sizeDelta = new Vector2(150f, 150f);
                var view = BuildAvatar(profile, 150f, true);
                var button = UiKit.Button(profile.gameObject, view.transform);
                Set(screen, "profileButton", button);
            }

            var play = (RectTransform)content.Find("Play");
            var playShadow = (RectTransform)content.Find("Play Shadow");
            float shadowGap = play.anchoredPosition.y - playShadow.anchoredPosition.y;
            play.anchoredPosition = new Vector2(play.anchoredPosition.x, PlayY);
            playShadow.anchoredPosition = new Vector2(playShadow.anchoredPosition.x, PlayY - shadowGap);

            if (content.Find("Levels") == null)
            {
                var levels = Node("Levels", content);
                levels.anchorMin = levels.anchorMax = new Vector2(1f, 0f);
                levels.pivot = new Vector2(0.5f, 0.5f);
                levels.anchoredPosition = new Vector2(-118f, PlayY + 12f);
                levels.sizeDelta = new Vector2(170f, 170f);
                var icon = Image(levels, "Icon", null, Color.white);
                icon.sprite = Kit("nav_levels");
                icon.preserveAspect = true;
                icon.rectTransform.Fill();
                var label = Text(levels, "Label", DisplayFont, 15, Color.white, TextAlignmentOptions.Center, "menu_levels");
                UiKit.Outline(label, Outline, 0.25f);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                label.rectTransform.anchoredPosition = new Vector2(0f, -8f);
                label.rectTransform.sizeDelta = new Vector2(220f, 50f);
                var button = UiKit.Button(levels.gameObject, icon.transform);
                Set(screen, "levelsButton", button);
            }

            AddGlows(root.transform.Find("Workshop"));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Мягкие ореолы у колб, бутылок на полках, кристалла и окна: дышат медленно и вразнобой,
        // как огоньки фонарей. Точки и размеры — в пикселях картинки 941×1672.
        static readonly (string name, float x, float y, float size, string color, float alpha, float flicker, float speed)[] Glows =
        {
            ("Window", 500, 470, 560, "#4D7BFF", 0.12f, 0.05f, 0.22f),
            ("Rainbow Flask", 300, 640, 340, "#FF6BD5", 0.2f, 0.08f, 0.35f),
            ("Lower Flask", 520, 930, 270, "#6BB8FF", 0.28f, 0.1f, 0.5f),
            ("Crystal", 815, 900, 180, "#5FD3FF", 0.34f, 0.14f, 0.7f),
            ("Orange Flask", 715, 780, 180, "#FFB347", 0.22f, 0.09f, 0.42f),
            ("Tubes", 110, 935, 170, "#5CC8FF", 0.16f, 0.07f, 0.38f),
            ("Shelf Red", 22, 345, 120, "#FF4D4D", 0.2f, 0.09f, 0.55f),
            ("Shelf Blue", 95, 345, 120, "#4DA6FF", 0.2f, 0.09f, 0.48f),
            ("Shelf Green", 32, 530, 120, "#5CFF7A", 0.2f, 0.09f, 0.6f),
            ("Shelf Purple", 102, 530, 110, "#C86BFF", 0.2f, 0.09f, 0.44f),
            ("Shelf Orange", 42, 708, 120, "#FF9A3D", 0.2f, 0.09f, 0.52f),
            ("Right Yellow", 825, 560, 120, "#FFD23D", 0.2f, 0.09f, 0.46f),
            ("Right Green", 905, 530, 120, "#8BFF5C", 0.2f, 0.09f, 0.58f),
            ("Right Purple", 845, 730, 110, "#D06BFF", 0.2f, 0.09f, 0.5f),
            ("Right Red", 905, 725, 120, "#FF4D6B", 0.2f, 0.09f, 0.4f),
        };

        static void AddGlows(Transform workshop)
        {
            var art = workshop.Find("Art");
            var template = art.Find("Lamp Glow").GetComponent<Image>();
            var motion = new SerializedObject(workshop.GetComponent<MenuWorkshop>());
            var pins = motion.FindProperty("pins");
            var lamps = motion.FindProperty("lamps");
            foreach (var glow in Glows)
            {
                string name = "Glow " + glow.name;
                if (art.Find(name) != null)
                    continue;
                var image = Object.Instantiate(template, art);
                image.name = name;
                // Ореолы под фонарями: фонари светят ярче всего остального.
                image.transform.SetSiblingIndex(template.transform.GetSiblingIndex());
                image.color = Hex(glow.color, glow.alpha);
                image.raycastTarget = false;

                pins.arraySize++;
                var pin = pins.GetArrayElementAtIndex(pins.arraySize - 1);
                pin.FindPropertyRelative("target").objectReferenceValue = image.rectTransform;
                pin.FindPropertyRelative("center").vector2Value = new Vector2(glow.x, glow.y);
                pin.FindPropertyRelative("size").vector2Value = new Vector2(glow.size, glow.size);

                lamps.arraySize++;
                var lamp = lamps.GetArrayElementAtIndex(lamps.arraySize - 1);
                lamp.FindPropertyRelative("glow").objectReferenceValue = image;
                lamp.FindPropertyRelative("alpha").floatValue = glow.alpha;
                lamp.FindPropertyRelative("flicker").floatValue = glow.flicker;
                lamp.FindPropertyRelative("speed").floatValue = glow.speed;
            }
            motion.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PatchScroll(string name, float bottom)
        {
            string path = $"{ScreensDir}/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(true))
            {
                var rect = (RectTransform)scroll.transform;
                rect.offsetMin = new Vector2(rect.offsetMin.x, bottom);
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Плашка с буквой (пока нет картинок), сама картинка поверх неё и рамка чуть шире.
        static AvatarView BuildAvatar(RectTransform parent, float size, bool followPlayer)
        {
            var root = Node("Avatar", parent);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(size, size);
            var tile = Rounded(root, "Tile", size * 0.09f, Hex("#2F7BEA"));
            tile.rectTransform.Fill(size * 0.04f, size * 0.04f, size * 0.04f, size * 0.04f);
            tile.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var picture = Image(tile.transform, "Picture", null, Color.white);
            picture.rectTransform.Fill();
            picture.preserveAspect = true;
            var initial = Text(tile.transform, "Initial", DisplayFont, size / 2.5f * 0.5f, Color.white);
            UiKit.Outline(initial, Outline, 0.25f);
            initial.rectTransform.Fill();
            var frame = Image(root, "Frame", null, Color.white);
            frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{FramesDir}/{Avatars.DefaultFrame}.png");
            frame.rectTransform.Fill(-size * 0.02f, -size * 0.02f, -size * 0.02f, -size * 0.02f);

            var view = root.gameObject.AddComponent<AvatarView>();
            Set(view, "tile", tile);
            Set(view, "picture", picture);
            Set(view, "initial", initial);
            Set(view, "frame", frame);
            Set(view, "followPlayer", followPlayer);
            view.Show("", Avatars.DefaultFrame, "Игрок");
            return view;
        }

        static T Screen<T>(string name, out RectTransform content) where T : UiScreen
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            ((RectTransform)root.transform).Fill();
            Group(root);
            var screen = root.AddComponent<T>();
            content = Node("Content", root.transform).Fill();
            Set(screen, "transitionRoot", content);
            return screen;
        }

        static void Header(RectTransform content, string key)
        {
            var tab = Image(content, "Header", null, Color.white);
            tab.sprite = Kit("header_tab");
            tab.type = UnityEngine.UI.Image.Type.Sliced;
            var rect = tab.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, 10f);
            rect.sizeDelta = new Vector2(640f, 200f);
            var title = Text(rect, "Title", DisplayFont, 30, Color.white, TextAlignmentOptions.Center, key);
            UiKit.Shadow(title, Hex("#0A1240", 0.7f));
            title.rectTransform.Fill(10, 8, 10, 22);
        }

        static Image Card(Transform parent, string name, string sprite)
        {
            var card = Image(parent, name, null, Color.white);
            card.sprite = Kit(sprite);
            card.type = UnityEngine.UI.Image.Type.Sliced;
            return card;
        }

        static LayoutElement Height(Component target, float height)
        {
            var element = target.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return element;
        }

        static TextMeshProUGUI SectionTitle(Transform parent, string key)
        {
            var title = Text(parent, "Title " + key, DisplayFont, 24, Color.white, TextAlignmentOptions.Left, key);
            UiKit.Shadow(title, Hex("#0A1240", 0.7f));
            Height(title, 70f);
            return title;
        }

        static void BuildProfile()
        {
            var screen = Screen<ProfileScreen>("ProfileScreen", out var content);
            Header(content, "profile_title");

            var close = Image(content, "Close", null, Color.white, true);
            close.sprite = Kit("btn_close");
            close.preserveAspect = true;
            close.rectTransform.anchorMin = close.rectTransform.anchorMax = close.rectTransform.pivot = new Vector2(1f, 1f);
            close.rectTransform.anchoredPosition = new Vector2(-30f, -30f);
            close.rectTransform.sizeDelta = new Vector2(130f, 130f);
            Set(screen, "closeButton", UiKit.Button(close.gameObject));

            var list = ScrollList(content, 230f, 30f);

            // Карточка игрока: аватар с карандашом открывает «Редактировать профиль».
            var card = Card(list, "Player", "card_blue");
            Height(card, 340f);
            var avatarHolder = Node("AvatarHolder", card.transform);
            avatarHolder.anchorMin = avatarHolder.anchorMax = new Vector2(0f, 0.5f);
            avatarHolder.anchoredPosition = new Vector2(185f, 0f);
            avatarHolder.sizeDelta = new Vector2(250f, 250f);
            var avatarView = BuildAvatar(avatarHolder, 250f, false);
            Set(screen, "avatar", avatarView);
            var avatarButton = UiKit.Button(avatarHolder.gameObject, avatarView.transform);
            var pencilButton = PencilBadge(avatarHolder, "Pencil", new Vector2(1f, 0f), new Vector2(-12f, 18f), 92f);
            SetArray(screen, "editButtons", new[] { avatarButton, pencilButton });

            var name = Text(card.transform, "Name", DisplayFont, 26, Ink, TextAlignmentOptions.Left);
            name.text = "Игрок 1234";
            name.enableAutoSizing = true;
            name.fontSizeMin = 36f;
            name.fontSizeMax = M(26);
            name.overflowMode = TextOverflowModes.Ellipsis;
            Place(name.rectTransform, 330f, 60f, 470f, 90f);
            Set(screen, "playerName", name);

            var level = Text(card.transform, "Level", HeavyFont, 18, InkSoft, TextAlignmentOptions.Left, "menu_play_level");
            Place(level.rectTransform, 330f, -10f, 470f, 50f);
            Set(screen, "level", level.GetComponent<LocalizedText>());
            var hint = Text(card.transform, "Hint", HeavyFont, 12, InkSoft, TextAlignmentOptions.Left, "profile_name_hint");
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 18f;
            hint.fontSizeMax = M(12);
            Place(hint.rectTransform, 330f, -70f, 470f, 40f);

            // Статистика 2×3
            SectionTitle(list, "profile_stats");
            var stats = Node("Stats", list);
            var grid = stats.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(450f, 170f);
            grid.spacing = new Vector2(20f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
            Height(stats, 3 * 170f + 2 * 20f);
            Set(screen, "statsGrid", grid);
            var statSpecs = new (string key, Sprite icon)[]
            {
                ("stat_levels", Kit("stat_medal")),
                ("stat_stars", UiKit.Sprite("star_on")),
                ("stat_perfect", Kit("stat_crown")),
                ("stat_coins", Kit("coin")),
                ("stat_chests", Kit("nav_rewards")),
                ("stat_bottles", Kit("stat_rainbow")),
            };
            var values = new TMP_Text[statSpecs.Length];
            for (int i = 0; i < statSpecs.Length; i++)
            {
                var cell = Card(stats, statSpecs[i].key, "card_light");
                var icon = Image(cell.transform, "Icon", null, Color.white);
                icon.sprite = statSpecs[i].icon;
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(85f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(110f, 110f);
                values[i] = Text(cell.transform, "Value", DisplayFont, 24, Ink, TextAlignmentOptions.Left);
                values[i].text = "0";
                Place(values[i].rectTransform, 155f, 24f, 270f, 70f);
                var label = Text(cell.transform, "Label", HeavyFont, 12, InkSoft, TextAlignmentOptions.Left, statSpecs[i].key);
                label.enableAutoSizing = true;
                label.fontSizeMin = 18f;
                label.fontSizeMax = M(12);
                Place(label.rectTransform, 155f, -34f, 270f, 46f);
            }
            SetArray(screen, "statValues", values);

            SavePrefab(screen, "ProfileScreen");
        }

        // Значок «изменить»: синяя глянцевая кнопка-капля из набора с карандашом, мягко пульсирует.
        static Button PencilBadge(RectTransform parent, string name, Vector2 anchor, Vector2 position, float size)
        {
            var badge = Image(parent, name, null, Color.white, true);
            badge.sprite = Kit("token_blank");
            badge.preserveAspect = true;
            var rect = badge.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            var pencil = Image(rect, "Icon", null, Color.white);
            pencil.sprite = Kit("icon_pencil");
            pencil.preserveAspect = true;
            pencil.raycastTarget = false;
            pencil.rectTransform.Fill(size * 0.06f, size * 0.06f, size * 0.06f, size * 0.06f);
            Motion(badge.gameObject, IdleMotion.Kind.Pulse, 1.8f, 0.05f);
            return UiKit.Button(badge.gameObject);
        }

        // «Редактировать профиль»: панель с лентой, превью, вкладки Аватар / Рамка / Имя и «Сохранить».
        static void BuildEditProfile()
        {
            var screen = Screen<EditProfilePopup>("EditProfilePopup", out var content);
            var dim = Image(content, "Dimmer", null, new Color(0.01f, 0.02f, 0.08f, 0.72f), true);
            dim.rectTransform.Fill(-400, -400, -400, -400);
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            Set(screen, "dimmer", dimButton);

            var panel = Image(content, "Panel", null, Color.white, true);
            panel.sprite = Kit("popup_panel");
            panel.type = UnityEngine.UI.Image.Type.Sliced;
            var panelRect = panel.rectTransform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(900f, 1540f);
            panelRect.anchoredPosition = new Vector2(0f, 10f);

            var ribbon = Image(panelRect, "Ribbon", null, Color.white);
            ribbon.sprite = Kit("ribbon");
            ribbon.type = UnityEngine.UI.Image.Type.Sliced;
            var ribbonRect = ribbon.rectTransform;
            ribbonRect.anchorMin = ribbonRect.anchorMax = new Vector2(0.5f, 1f);
            ribbonRect.anchoredPosition = new Vector2(0f, -20f);
            ribbonRect.sizeDelta = new Vector2(860f, 175f);
            var title = Text(ribbonRect, "Title", DisplayFont, 26, Color.white, TextAlignmentOptions.Center, "profile_edit_title");
            title.enableAutoSizing = true;
            title.fontSizeMin = 36f;
            title.fontSizeMax = 70f;
            UiKit.Shadow(title, Hex("#0A1240", 0.75f), -0.8f);
            title.rectTransform.Fill();
            title.rectTransform.offsetMin = new Vector2(120f, 64f);
            title.rectTransform.offsetMax = new Vector2(-120f, -24f);

            var close = Image(panelRect, "Close", null, Color.white, true);
            close.sprite = Kit("btn_close");
            close.preserveAspect = true;
            close.rectTransform.anchorMin = close.rectTransform.anchorMax = new Vector2(1f, 1f);
            close.rectTransform.anchoredPosition = new Vector2(-30f, -40f);
            close.rectTransform.sizeDelta = new Vector2(120f, 120f);
            Set(screen, "closeButton", UiKit.Button(close.gameObject));

            // Превью: аватар с рамкой и имя под ним.
            var holder = Node("Preview", panelRect);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 1f);
            holder.anchoredPosition = new Vector2(0f, -300f);
            holder.sizeDelta = new Vector2(230f, 230f);
            Set(screen, "preview", BuildAvatar(holder, 230f, false));
            var previewName = Text(panelRect, "PreviewName", DisplayFont, 22, Color.white, TextAlignmentOptions.Center);
            previewName.text = "Игрок";
            previewName.enableAutoSizing = true;
            previewName.fontSizeMin = 30f;
            previewName.fontSizeMax = M(22);
            UiKit.Shadow(previewName, Hex("#0A1240", 0.75f));
            previewName.rectTransform.anchorMin = previewName.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            previewName.rectTransform.anchoredPosition = new Vector2(0f, -455f);
            previewName.rectTransform.sizeDelta = new Vector2(760f, 70f);
            Set(screen, "previewName", previewName);

            // Вкладки
            string[] tabKeys = { "profile_tab_avatar", "profile_tab_frame", "profile_tab_name" };
            var tabButtons = new Button[3];
            var tabFaces = new Image[3];
            var tabLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var face = Image(panelRect, "Tab " + i, null, Color.white, true);
                face.sprite = Kit(i == 0 ? "btn_green" : "nav_bar");
                face.type = UnityEngine.UI.Image.Type.Sliced;
                var rect = face.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2((i - 1) * 270f, -560f);
                rect.sizeDelta = new Vector2(250f, 100f);
                var label = Text(rect, "Label", DisplayFont, 18, Color.white, TextAlignmentOptions.Center, tabKeys[i]);
                label.enableAutoSizing = true;
                label.fontSizeMin = 28f;
                label.fontSizeMax = M(18);
                UiKit.Shadow(label, Hex("#0A1240", 0.6f));
                label.rectTransform.Fill(12, 8, 12, 12);
                tabButtons[i] = UiKit.Button(face.gameObject, rect);
                tabFaces[i] = face;
                tabLabels[i] = label;
            }
            SetArray(screen, "tabButtons", tabButtons);
            SetArray(screen, "tabFaces", tabFaces);
            SetArray(screen, "tabLabels", tabLabels);
            Set(screen, "tabOn", Kit("btn_green"));
            Set(screen, "tabOff", Kit("nav_bar"));

            RectTransform Page(string name)
            {
                var page = Node(name, panelRect);
                page.anchorMin = new Vector2(0f, 0f);
                page.anchorMax = new Vector2(1f, 1f);
                page.offsetMin = new Vector2(40f, 230f);
                page.offsetMax = new Vector2(-40f, -630f);
                return page;
            }

            // Аватары 4 в ряд
            var avatarPage = Page("AvatarPage");
            var grid = avatarPage.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(180f, 180f);
            grid.spacing = new Vector2(22f, 22f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            Set(screen, "avatarGrid", avatarPage);
            var template = Node("AvatarOption", avatarPage);
            var templateTile = Rounded(template, "Tile", 18, Hex("#1B2C6E"), true);
            templateTile.rectTransform.Fill();
            var templatePicture = Image(template, "Picture", null, Color.white);
            templatePicture.preserveAspect = true;
            templatePicture.rectTransform.Fill(4, 4, 4, 4);
            Check(template);
            Set(screen, "avatarTemplate", UiKit.Button(template.gameObject, template));

            // Рамки
            var framePage = Page("FramePage");
            var row = framePage.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 22f;
            row.childAlignment = TextAnchor.UpperCenter;
            row.padding = new RectOffset(0, 0, 30, 0);
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var frameButtons = new Button[Avatars.Frames.Length];
            var checks = new GameObject[frameButtons.Length];
            var locks = new GameObject[frameButtons.Length];
            var lockLabels = new TMP_Text[frameButtons.Length];
            for (int i = 0; i < frameButtons.Length; i++)
            {
                var cell = Node(Avatars.Frames[i].id, framePage);
                cell.sizeDelta = new Vector2(185f, 185f);
                var back = Rounded(cell, "Tile", 18, Hex("#1B2C6E"), true);
                back.rectTransform.Fill(6, 6, 6, 6);
                var frame = Image(cell, "Frame", null, Color.white);
                frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{FramesDir}/{Avatars.Frames[i].id}.png");
                frame.rectTransform.Fill();
                checks[i] = Check(cell);
                var locked = Rounded(cell, "Lock", 18, Hex("#050A24", 0.62f));
                locked.rectTransform.Fill(6, 6, 6, 6);
                var padlock = Image(locked.transform, "Padlock", null, Color.white);
                padlock.sprite = Kit("lock");
                padlock.preserveAspect = true;
                padlock.rectTransform.anchorMin = padlock.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                padlock.rectTransform.anchoredPosition = new Vector2(0f, 18f);
                padlock.rectTransform.sizeDelta = new Vector2(80f, 80f);
                lockLabels[i] = Text(locked.transform, "Level", DisplayFont, 15, Color.white);
                UiKit.Outline(lockLabels[i], Outline, 0.25f);
                lockLabels[i].text = Loc.Format("profile_frame_level", Avatars.Frames[i].level);
                lockLabels[i].rectTransform.anchorMin = lockLabels[i].rectTransform.anchorMax = new Vector2(0.5f, 0f);
                lockLabels[i].rectTransform.anchoredPosition = new Vector2(0f, 32f);
                lockLabels[i].rectTransform.sizeDelta = new Vector2(180f, 50f);
                locks[i] = locked.gameObject;
                frameButtons[i] = UiKit.Button(cell.gameObject, cell);
            }
            SetArray(screen, "frameButtons", frameButtons);
            SetArray(screen, "frameChecks", checks);
            SetArray(screen, "frameLocks", locks);
            SetArray(screen, "frameLockLabels", lockLabels);

            // Имя: светлая плашка с полем ввода
            var namePage = Page("NamePage");
            var plate = Image(namePage, "Plate", null, Color.white, true);
            plate.sprite = Kit("pill");
            plate.type = UnityEngine.UI.Image.Type.Sliced;
            plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            plate.rectTransform.anchoredPosition = new Vector2(0f, -110f);
            plate.rectTransform.sizeDelta = new Vector2(740f, 140f);
            var input = NameInput(plate.transform);
            var inputRect = (RectTransform)input.transform;
            inputRect.anchorMin = Vector2.zero;
            inputRect.anchorMax = Vector2.one;
            inputRect.pivot = new Vector2(0.5f, 0.5f);
            inputRect.offsetMin = new Vector2(100f, 20f);
            inputRect.offsetMax = new Vector2(-110f, -20f);
            input.textComponent.alignment = TextAlignmentOptions.Center;
            Set(screen, "nameInput", input);
            var pen = Image(plate.transform, "Pencil", null, Color.white);
            pen.sprite = Kit("icon_pencil");
            pen.preserveAspect = true;
            // Карандаш внутри светлой плашки, у правого края.
            pen.rectTransform.anchorMin = pen.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            pen.rectTransform.anchoredPosition = new Vector2(-62f, 2f);
            pen.rectTransform.sizeDelta = new Vector2(74f, 74f);
            var rule = Text(namePage, "Rule", HeavyFont, 15, Hex("#CFE0FF"), TextAlignmentOptions.Center, "profile_name_rule");
            rule.rectTransform.anchorMin = rule.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            rule.rectTransform.anchoredPosition = new Vector2(0f, -230f);
            rule.rectTransform.sizeDelta = new Vector2(760f, 60f);
            SetArray(screen, "pages", new[] { avatarPage.gameObject, framePage.gameObject, namePage.gameObject });

            // Сохранить
            var save = Image(panelRect, "Save", null, Color.white, true);
            save.sprite = Kit("btn_green");
            save.type = UnityEngine.UI.Image.Type.Sliced;
            save.rectTransform.anchorMin = save.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            save.rectTransform.anchoredPosition = new Vector2(0f, 120f);
            save.rectTransform.sizeDelta = new Vector2(600f, 160f);
            var saveLabel = Text(save.rectTransform, "Label", DisplayFont, 28, Color.white, TextAlignmentOptions.Center, "profile_save");
            UiKit.Shadow(saveLabel, Hex("#14530A", 0.8f), -0.8f);
            saveLabel.rectTransform.Fill(0, 0, 0, 3);
            Set(screen, "saveButton", UiKit.Button(save.gameObject));
            Motion(save.gameObject, IdleMotion.Kind.Pulse, 1.8f, 0.03f);

            SavePrefab(screen, "EditProfilePopup");
        }

        public static void ProfileWithEditor()
        {
            LoadFonts();
            BuildProfile();
            BuildEditProfile();
            PlaceInScene("ProfileScreen", "EditProfilePopup");
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuKit2] profile editor");
        }

        static void BuildRating()
        {
            var screen = Screen<RatingScreen>("RatingScreen", out var content);
            Header(content, "rating_title");

            // Карточка игрока: компактная, без растянутой рамки-картинки.
            var card = Rounded(content, "Player", 34, Color.white, true);
            Gradient(card, Hex("#3D5FE0"), Hex("#1C2A7A"));
            Border(card.transform, 34, Hex("#F7C94A"));
            var cardRect = card.rectTransform;
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(1f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.offsetMin = new Vector2(46f, -450f);
            cardRect.offsetMax = new Vector2(-46f, -250f);
            Set(screen, "profileButton", UiKit.Button(card.gameObject));

            var avatarHolder = Node("AvatarHolder", card.transform);
            avatarHolder.anchorMin = avatarHolder.anchorMax = new Vector2(0f, 0.5f);
            avatarHolder.anchoredPosition = new Vector2(112f, 0f);
            avatarHolder.sizeDelta = new Vector2(160f, 160f);
            Set(screen, "avatar", BuildAvatar(avatarHolder, 160f, true));

            var name = Text(card.transform, "Name", DisplayFont, 22, Color.white, TextAlignmentOptions.Left);
            name.text = "Игрок 1234";
            name.enableAutoSizing = true;
            name.fontSizeMin = 34f;
            name.fontSizeMax = M(22);
            name.overflowMode = TextOverflowModes.Ellipsis;
            UiKit.Shadow(name, Hex("#0A1240", 0.6f));
            Place(name.rectTransform, 214f, 44f, 430f, 70f);
            Set(screen, "playerName", name);
            var level = Text(card.transform, "Level", HeavyFont, 16, Hex("#B9CCFF"), TextAlignmentOptions.Left, "menu_play_level");
            Place(level.rectTransform, 214f, -8f, 330f, 46f);
            Set(screen, "level", level.GetComponent<LocalizedText>());
            var star = Image(card.transform, "Star", "star_on", Color.white);
            star.preserveAspect = true;
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            star.rectTransform.anchoredPosition = new Vector2(238f, -58f);
            star.rectTransform.sizeDelta = new Vector2(50f, 50f);
            var stars = Text(card.transform, "Stars", DisplayFont, 18, Color.white, TextAlignmentOptions.Left);
            stars.text = "0";
            UiKit.Shadow(stars, Hex("#0A1240", 0.6f));
            Place(stars.rectTransform, 272f, -58f, 260f, 56f);
            Set(screen, "stars", stars);
            var rank = Text(card.transform, "Rank", DisplayFont, 28, Hex("#FFD34D"), TextAlignmentOptions.Right);
            rank.text = "#1";
            rank.enableAutoSizing = true;
            rank.fontSizeMin = 40f;
            rank.fontSizeMax = M(28);
            UiKit.Shadow(rank, Hex("#3A1C00", 0.6f));
            rank.rectTransform.anchorMin = rank.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            rank.rectTransform.pivot = new Vector2(1f, 0.5f);
            rank.rectTransform.anchoredPosition = new Vector2(-36f, 26f);
            rank.rectTransform.sizeDelta = new Vector2(220f, 84f);
            Set(screen, "myRank", rank);
            var myFlag = Image(card.transform, "Flag", null, Color.white);
            myFlag.preserveAspect = true;
            myFlag.rectTransform.anchorMin = myFlag.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            myFlag.rectTransform.pivot = new Vector2(1f, 0.5f);
            myFlag.rectTransform.anchoredPosition = new Vector2(-40f, -50f);
            myFlag.rectTransform.sizeDelta = new Vector2(72f, 48f);
            Set(screen, "myFlag", myFlag);

            // Переключатель «Весь мир / Моя страна»: тёмная дорожка, выбранная половина — зелёная.
            var track = Rounded(content, "Scope", 30, Hex("#0B1348", 0.85f));
            Border(track.transform, 30, Hex("#5C8BFF", 0.45f));
            var trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0f, 1f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(0.5f, 1f);
            trackRect.offsetMin = new Vector2(46f, -566f);
            trackRect.offsetMax = new Vector2(-46f, -470f);
            (Button button, Image face, TMP_Text label) Half(string tabName, float from, float to, string key)
            {
                var hit = Image(track.transform, tabName, null, Color.clear, true);
                var rect = hit.rectTransform;
                rect.anchorMin = new Vector2(from, 0f);
                rect.anchorMax = new Vector2(to, 1f);
                rect.offsetMin = new Vector2(8f, 8f);
                rect.offsetMax = new Vector2(-8f, -8f);
                var face = Rounded(rect, "Face", 24, Color.white);
                Gradient(face, Hex("#86E35C"), Hex("#2E9E1E"));
                face.rectTransform.Fill();
                var label = Text(rect, "Label", DisplayFont, 17, Color.white, TextAlignmentOptions.Center, key);
                label.enableAutoSizing = true;
                label.fontSizeMin = 26f;
                label.fontSizeMax = M(17);
                UiKit.Shadow(label, Hex("#0A1240", 0.55f));
                label.rectTransform.Fill();
                return (UiKit.Button(hit.gameObject, rect), face, label);
            }
            var world = Half("World", 0f, 0.5f, "rating_world");
            var country = Half("Country", 0.5f, 1f, "rating_country");
            // Флаг перед словами «Моя страна»: текст сдвинут вправо, флаг слева от него.
            country.label.rectTransform.offsetMin = new Vector2(70f, 0f);
            var tabFlag = Image(country.face.transform.parent, "Flag", null, Color.white);
            tabFlag.preserveAspect = true;
            tabFlag.rectTransform.anchorMin = tabFlag.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            tabFlag.rectTransform.anchoredPosition = new Vector2(66f, 0f);
            tabFlag.rectTransform.sizeDelta = new Vector2(60f, 40f);
            Set(screen, "worldTab", world.button);
            Set(screen, "countryTab", country.button);
            Set(screen, "worldFace", world.face);
            Set(screen, "countryFace", country.face);
            Set(screen, "worldLabel", world.label);
            Set(screen, "countryLabel", country.label);
            Set(screen, "countryTabFlag", tabFlag);

            var list = ScrollList(content, 586f, 175f);
            list.GetComponent<VerticalLayoutGroup>().spacing = 10f;
            Set(screen, "list", list);
            Set(screen, "rowTemplate", RatingRowTemplate(list));

            var status = Text(content, "Status", HeavyFont, 16, Hex("#B9CCFF"), TextAlignmentOptions.Center, "rating_loading");
            status.textWrappingMode = TextWrappingModes.Normal;
            var statusRect = status.rectTransform;
            statusRect.anchorMin = statusRect.anchorMax = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = new Vector2(0f, -120f);
            statusRect.sizeDelta = new Vector2(860f, 140f);
            Set(screen, "status", status.GetComponent<LocalizedText>());

            SavePrefab(screen, "RatingScreen");
        }

        static RatingRow RatingRowTemplate(RectTransform list)
        {
            var root = Node("RowTemplate", list);
            Height(root, 118f);
            var row = root.gameObject.AddComponent<RatingRow>();
            var body = Node("Body", root).Fill();
            var background = Rounded(body, "Background", 30, Color.white);
            var tint = Gradient(background, Hex("#FFFDF7"), Hex("#EFE3C6"));
            background.rectTransform.Fill();
            background.rectTransform.offsetMin = new Vector2(8f, 0f);
            background.rectTransform.offsetMax = new Vector2(-8f, 0f);
            Border(background.transform, 30, Hex("#E2C98F", 0.9f));

            var medal = Image(body, "Medal", "circle", Hex("#FFC830"));
            medal.rectTransform.anchorMin = medal.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            medal.rectTransform.anchoredPosition = new Vector2(66f, 0f);
            medal.rectTransform.sizeDelta = new Vector2(70f, 70f);
            var rank = Text(body, "Rank", DisplayFont, 18, Ink, TextAlignmentOptions.Center);
            rank.text = "1";
            rank.enableAutoSizing = true;
            rank.fontSizeMin = 24f;
            rank.fontSizeMax = M(18);
            rank.rectTransform.anchorMin = rank.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            rank.rectTransform.anchoredPosition = new Vector2(66f, 0f);
            rank.rectTransform.sizeDelta = new Vector2(96f, 70f);

            var holder = Node("AvatarHolder", body);
            holder.anchorMin = holder.anchorMax = new Vector2(0f, 0.5f);
            holder.anchoredPosition = new Vector2(164f, 0f);
            holder.sizeDelta = new Vector2(90f, 90f);
            var avatar = BuildAvatar(holder, 90f, false);

            var name = Text(body, "Name", DisplayFont, 18, Ink, TextAlignmentOptions.Left);
            name.text = "Игрок";
            name.enableAutoSizing = true;
            name.fontSizeMin = 28f;
            name.fontSizeMax = M(18);
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            name.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            name.rectTransform.pivot = new Vector2(0f, 0.5f);
            name.rectTransform.offsetMin = new Vector2(226f, -32f);
            name.rectTransform.offsetMax = new Vector2(-330f, 32f);

            var pill = Rounded(body, "Country", 12, Hex("#2F7BEA"));
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            pill.rectTransform.anchoredPosition = new Vector2(-276f, 0f);
            pill.rectTransform.sizeDelta = new Vector2(80f, 50f);
            var country = Text(pill.transform, "Code", HeavyFont, 14, Color.white, TextAlignmentOptions.Center);
            country.text = "RU";
            country.rectTransform.Fill();
            var flag = Image(body, "Flag", null, Color.white);
            flag.preserveAspect = true;
            flag.rectTransform.anchorMin = flag.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            flag.rectTransform.anchoredPosition = new Vector2(-276f, 0f);
            flag.rectTransform.sizeDelta = new Vector2(72f, 48f);

            var star = Image(body, "Star", "star_on", Color.white);
            star.preserveAspect = true;
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            star.rectTransform.anchoredPosition = new Vector2(-196f, 0f);
            star.rectTransform.sizeDelta = new Vector2(46f, 46f);
            var score = Text(body, "Score", DisplayFont, 18, Ink, TextAlignmentOptions.Left);
            score.text = "0";
            score.enableAutoSizing = true;
            score.fontSizeMin = 26f;
            score.fontSizeMax = M(18);
            score.rectTransform.anchorMin = score.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            score.rectTransform.pivot = new Vector2(0f, 0.5f);
            score.rectTransform.anchoredPosition = new Vector2(-166f, 0f);
            score.rectTransform.sizeDelta = new Vector2(140f, 64f);

            Set(row, "background", background);
            Set(row, "tint", tint);
            Set(row, "medal", medal);
            Set(row, "rank", rank);
            Set(row, "avatar", avatar);
            Set(row, "playerName", name);
            Set(row, "country", country);
            Set(row, "flag", flag);
            Set(row, "score", score);
            Set(row, "body", body);
            return row;
        }

        static RectTransform ScrollList(RectTransform content, float top, float bottom)
        {
            var scrollRect = Node("Scroll", content).Fill();
            scrollRect.offsetMin = new Vector2(0f, bottom);
            scrollRect.offsetMax = new Vector2(0f, -top);
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            var viewport = Node("Viewport", scrollRect).Fill();
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var list = Node("List", viewport);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(0.5f, 1f);
            list.sizeDelta = Vector2.zero;
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 10, 60);
            layout.spacing = 24f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = list;
            return list;
        }

        static TMP_InputField NameInput(Transform card)
        {
            var root = Node("Name", card);
            Place(root, 340f, 65f, 560f, 96f);
            var input = root.gameObject.AddComponent<TMP_InputField>();
            var area = Node("Text Area", root).Fill();
            area.gameObject.AddComponent<RectMask2D>();
            var text = Text(area, "Text", DisplayFont, 26, Ink, TextAlignmentOptions.Left);
            text.rectTransform.Fill();
            text.enableAutoSizing = true;
            text.fontSizeMin = 36f;
            text.fontSizeMax = M(26);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            input.targetGraphic = hit;
            input.textViewport = area;
            input.textComponent = text;
            input.fontAsset = DisplayFont;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 16;
            input.caretColor = Ink;
            input.customCaretColor = true;
            input.selectionColor = Hex("#7FB2FF", 0.5f);
            return input;
        }

        static GameObject Check(Transform parent)
        {
            var badge = Image(parent, "Check", "circle", Hex("#22B14C"));
            var rect = badge.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-18f, -18f);
            rect.sizeDelta = new Vector2(64f, 64f);
            var tick = Image(badge.transform, "Icon", "icon_check", Color.white);
            tick.rectTransform.Fill(8, 8, 8, 8);
            return badge.gameObject;
        }

        // Позиция от левого края и от середины по высоте родителя.
        static void Place(RectTransform rect, float left, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(left, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        static void SetArray<T>(Object target, string field, T[] values) where T : Object
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SavePrefab(UiScreen screen, string name)
        {
            screen.FillForEditor();
            PrefabUtility.SaveAsPrefabAsset(screen.gameObject, $"{ScreensDir}/{name}.prefab");
            Object.DestroyImmediate(screen.gameObject);
        }

        static void PlaceInScene(params string[] names)
        {
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            var router = Object.FindAnyObjectByType<ScreenRouter>(FindObjectsInactive.Include);
            var nav = Object.FindAnyObjectByType<BottomNav>(FindObjectsInactive.Include);
            var safeArea = nav.transform.parent;

            var so = new SerializedObject(router);
            var screens = so.FindProperty("screens");
            foreach (string name in names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ScreensDir}/{name}.prefab");
                var old = safeArea.Find(prefab.name);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, safeArea);
                instance.transform.SetSiblingIndex(nav.transform.GetSiblingIndex());
                instance.SetActive(false);

                // Ссылку на экран в роутере ставим заново: старая после удаления пустая.
                for (int i = screens.arraySize - 1; i >= 0; i--)
                    if (screens.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        screens.DeleteArrayElementAtIndex(i);
                screens.arraySize++;
                screens.GetArrayElementAtIndex(screens.arraySize - 1).objectReferenceValue = instance.GetComponent<UiScreen>();
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
