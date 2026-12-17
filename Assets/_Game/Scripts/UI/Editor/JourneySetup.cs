using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Карта уровней в виде «Путешествия»: шапка-язычок, стеклянная трубка прогресса, строки наград и карточки глав.
    // Пересобирает содержимое префаба LevelMapScreen, оставляя прокрутку (её отступ под нижнюю панель) и тост.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.JourneySetup.Apply
    public static class JourneySetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/LevelMapScreen.prefab";
        const string KitDir = "Assets/_Game/Art/UI/Kit";
        const string JourneyDir = "Assets/_Game/Art/UI/Journey";
        const string IconsDir = "Assets/_Game/Art/UI/Icons3D";
        const float HeaderHeight = 250f;
        static readonly Color Ink = Hex("#2B1B6B");
        static readonly Color InkSoft = Hex("#6A58A8");

        static Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");
        static Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsDir}/icon3d_{name}.png");
        static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{JourneyDir}/journey_{name}.png");

        [MenuItem("BottleSort/UI/Level Map (journey)")]
        public static void Apply()
        {
            LoadFonts();
            ImportArt();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            Populate(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[JourneySetup] LevelMapScreen rebuilt");
        }

        // Объёмные иконки бустеров поверх синих шаров в игре вместо плоских белых значков
        [MenuItem("BottleSort/UI/Booster Icons (3D)")]
        public static void ApplyBoosterIcons()
        {
            ImportArt();
            const string path = "Assets/_Game/Prefabs/UI/Screens/GameScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var booster in root.GetComponentsInChildren<BoosterButton>(true))
            {
                var glyph = booster.transform.Find("FaceRoot/Face/Icon");
                if (glyph == null)
                    continue;
                var image = glyph.GetComponent<Image>();
                image.sprite = Icon(BoosterIcon(booster.name));
                image.preserveAspect = true;
                image.color = Color.white;
                var face = (RectTransform)glyph.parent;
                ((RectTransform)glyph).sizeDelta = face.rect.size * 0.78f;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static string BoosterIcon(string booster)
        {
            switch (booster)
            {
                case "Undo": return "undo";
                case "Restart": return "restart";
                case "Hint": return "hint";
                default: return "bottle";
            }
        }

        static void ImportArt()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { JourneyDir, IconsDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite && !importer.mipmapEnabled)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = path.EndsWith("paper.png") ? 2048 : 1024;
                importer.SaveAndReimport();
            }
        }

        public static void Populate(GameObject root)
        {
            var screen = root.GetComponent<LevelMapScreen>();
            var content = root.transform.Find("Content");
            var scroll = content.GetComponentInChildren<ScrollRect>(true);
            var toast = content.GetComponentInChildren<Toast>(true);
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i);
                if (child != scroll.transform && (toast == null || child != toast.transform))
                    Object.DestroyImmediate(child.gameObject);
            }

            var scrollRect = (RectTransform)scroll.transform;
            scrollRect.offsetMax = new Vector2(scrollRect.offsetMax.x, -HeaderHeight + 40f);
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            var map = scroll.content;
            for (int i = map.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(map.GetChild(i).gameObject);
            map.anchorMin = new Vector2(0f, 1f);
            map.anchorMax = new Vector2(1f, 1f);
            map.pivot = new Vector2(0.5f, 1f);
            map.sizeDelta = new Vector2(0f, 4000f);

            var rows = Layer(map, "Rows");
            var tube = BuildTube(map, out var fill);
            var cards = Layer(map, "Cards");
            var clouds = BuildClouds(map);
            var row = BuildRow(rows);
            var card = BuildCard(cards);

            BuildPaper(content);
            BuildHeader(content, out var close, out var stars);
            if (toast != null)
                toast.transform.SetAsLastSibling();

            Set(screen, "closeButton", close);
            Set(screen, "totalStars", stars);
            Set(screen, "scroll", scroll);
            Set(screen, "content", map);
            Set(screen, "tube", tube);
            Set(screen, "tubeFill", fill);
            Set(screen, "rowsLayer", rows);
            Set(screen, "cardsLayer", cards);
            Set(screen, "clouds", clouds);
            Set(screen, "rowTemplate", row);
            Set(screen, "cardTemplate", card);
            Set(screen, "toast", toast);
        }

        // Номер и названия — синим градиентом с мягкой тенью, как заголовки в ките
        static void Blue(TMP_Text text)
        {
            text.color = Color.white;
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(Hex("#3D7BFF"), Hex("#3D7BFF"), Hex("#1A2C8C"), Hex("#1A2C8C"));
            Shadow(text, Hex("#0A1650", 0.35f), -0.6f);
        }

        // Тот же фон, что у меню: тёмно-синий с узором из бутылок и звёзд, без свечения
        static void BuildPaper(Transform content)
        {
            var paper = Image(content, "Paper", null, Hex("#1F2752"));
            paper.rectTransform.Fill(-60, -60, -60, -60);
            paper.transform.SetAsFirstSibling();
            var pattern = Image(paper.transform, "Pattern", null, Color.white);
            pattern.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/ui_pattern.png");
            pattern.rectTransform.Fill();
            var fitter = pattern.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1080f / 2340f;
        }

        static RectTransform Layer(RectTransform parent, string name)
        {
            var layer = Node(name, parent);
            layer.anchorMin = new Vector2(0f, 0f);
            layer.anchorMax = new Vector2(1f, 1f);
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            return layer;
        }

        // Точка привязки — верх content, по X центр; y экран выставляет сам.
        static RectTransform Pin(RectTransform rect, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        static RectTransform Box(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            return rect;
        }

        static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font, float px, Color color, string key = null)
        {
            var text = Text(parent, name, font, px / K, color, TextAlignmentOptions.Center, key);
            text.fontSize = px;
            return text;
        }

        static Image Sliced(Transform parent, string name, Sprite sprite, bool raycast = false)
        {
            var image = Image(parent, name, null, Color.white, raycast);
            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        static Image Picture(Transform parent, string name, Sprite sprite, Vector2 center, Vector2 size)
        {
            var image = Image(parent, name, null, Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            Box(image.rectTransform, center, size);
            return image;
        }

        static RectTransform BuildTube(RectTransform map, out RectTransform fill)
        {
            var layer = Layer(map, "Tube Layer");
            var glass = Rounded(layer, "Tube", 15, Hex("#3E1F9E"));
            Pin(glass.rectTransform, new Vector2(78f, 1000f), new Vector2(0.5f, 0f));
            var liquid = Rounded(glass.transform, "Fill", 12, Color.white);
            var rect = liquid.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(11f, 0f);
            rect.offsetMax = new Vector2(-11f, 400f);
            rect.anchoredPosition = new Vector2(0f, 10f);
            Gradient(liquid, Hex("#7CF6FF"), Hex("#1F86FF"));
            // Светлая кромка воды и блик по стеклу
            var surface = Image(liquid.transform, "Surface", "glow", Hex("#C8FDFF", 0.9f));
            surface.rectTransform.anchorMin = surface.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            surface.rectTransform.sizeDelta = new Vector2(140f, 90f);
            surface.rectTransform.anchoredPosition = Vector2.zero;
            Motion(surface.gameObject, IdleMotion.Kind.Pulse, 1.6f, 0.12f);
            var shine = Rounded(glass.transform, "Shine", 4, White(0.35f));
            shine.rectTransform.anchorMin = new Vector2(0f, 0f);
            shine.rectTransform.anchorMax = new Vector2(0f, 1f);
            shine.rectTransform.pivot = new Vector2(0f, 0.5f);
            shine.rectTransform.offsetMin = new Vector2(17f, 24f);
            shine.rectTransform.offsetMax = new Vector2(27f, -24f);
            Border(glass.transform, 15, Hex("#8E6BF2"));
            fill = rect;
            return glass.rectTransform;
        }

        static RectTransform BuildClouds(RectTransform map)
        {
            var root = Pin(Node("Clouds", map), new Vector2(1080f, 560f), new Vector2(0.5f, 0f));
            var cloud = Art("cloud");
            Picture(root, "Cloud Left", cloud, new Vector2(-300f, -10f), new Vector2(560f, 300f));
            Picture(root, "Cloud Right", cloud, new Vector2(320f, 30f), new Vector2(520f, 280f)).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            Picture(root, "Cloud Middle", cloud, new Vector2(0f, 90f), new Vector2(700f, 380f));
            Motion(root.Find("Cloud Middle").gameObject, IdleMotion.Kind.Float, 4f, 10f);
            var pill = Sliced(root, "Note", Kit("pill"));
            Box(pill.rectTransform, new Vector2(0f, 110f), new Vector2(820f, 110f));
            var note = Label(pill.transform, "Text", DisplayFont, 30f, Ink, "map_more");
            note.rectTransform.Fill();
            note.rectTransform.offsetMin = new Vector2(60f, 10f);
            note.rectTransform.offsetMax = new Vector2(-60f, -10f);
            note.enableAutoSizing = true;
            note.fontSizeMin = 20f;
            note.fontSizeMax = 30f;
            note.textWrappingMode = TextWrappingModes.Normal;
            return root;
        }

        static JourneyRow BuildRow(RectTransform layer)
        {
            var root = Pin(Node("Row Template", layer), new Vector2(640f, 160f), new Vector2(0.5f, 0.5f));
            var plate = Sliced(root, "Plate", Kit("card_light"), true);
            plate.rectTransform.Fill();
            plate.rectTransform.offsetMin = plate.rectTransform.offsetMax = Vector2.zero;

            var caption = Label(plate.transform, "Caption", DisplayFont, 32f, InkSoft, "map_level");
            Box(caption.rectTransform, new Vector2(-180f, 30f), new Vector2(240f, 40f));
            var number = Label(plate.transform, "Number", DisplayFont, 70f, Color.white);
            Box(number.rectTransform, new Vector2(-180f, -18f), new Vector2(240f, 80f));
            Blue(number);
            number.text = "5";

            var icon = Picture(plate.transform, "Icon", Icon("coins"), new Vector2(172f, 6f), new Vector2(108f, 108f));
            var glyph = Picture(icon.transform, "Glyph", Sprite("icon_hint"), Vector2.zero, new Vector2(46f, 46f));
            glyph.gameObject.SetActive(false);
            var amount = Label(plate.transform, "Amount", DisplayFont, 44f, Color.white);
            Box(amount.rectTransform, new Vector2(226f, -42f), new Vector2(120f, 54f));
            Outline(amount, Hex("#0A1650"), 0.38f);
            amount.text = "25";
            var check = Picture(plate.transform, "Check", Art("check"), new Vector2(268f, 44f), new Vector2(60f, 52f));

            var row = root.gameObject.AddComponent<JourneyRow>();
            Set(row, "button", UiKit.Button(plate.gameObject, root));
            Set(row, "number", number);
            Set(row, "icon", icon);
            Set(row, "glyph", glyph);
            Set(row, "amount", amount);
            Set(row, "check", check.gameObject);
            Set(row, "coinsSprite", Icon("coins"));
            Set(row, "undoSprite", Icon("undo"));
            Set(row, "hintBase", Icon("hint"));
            Set(row, "hintGlyph", null);
            Set(row, "bottleSprite", Icon("bottle"));
            Set(row, "spinSprite", Icon("spin"));
            Set(row, "chestSprite", Icon("chest"));
            root.gameObject.SetActive(false);
            return row;
        }

        static JourneyChapter BuildCard(RectTransform layer)
        {
            var root = Pin(Node("Chapter Template", layer), new Vector2(720f, 620f), new Vector2(0.5f, 0.5f));
            var frame = Sliced(root, "Frame", Kit("card_light"));
            frame.rectTransform.Fill();
            frame.rectTransform.offsetMin = frame.rectTransform.offsetMax = Vector2.zero;

            var window = Rounded(root, "Window", 14, Color.white);
            Box(window.rectTransform, new Vector2(0f, 62f), new Vector2(650f, 412f));
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var art = Image(window.transform, "Art", null, Color.white);
            art.sprite = Art("chapter_navy");
            art.rectTransform.Fill();
            art.rectTransform.offsetMin = art.rectTransform.offsetMax = Vector2.zero;
            var shade = Image(window.transform, "Shade", null, new Color(0.02f, 0.03f, 0.12f, 0.72f));
            shade.rectTransform.Fill();
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            var lockIcon = Picture(root, "Lock", Art("lock"), new Vector2(0f, 70f), new Vector2(150f, 200f));

            var title = Label(root, "Title", DisplayFont, 52f, Color.white, "chapter_1");
            Blue(title);
            Box(title.rectTransform, new Vector2(0f, -198f), new Vector2(640f, 66f));
            title.enableAutoSizing = true;
            title.fontSizeMin = 30f;
            title.fontSizeMax = 50f;
            var range = Label(root, "Range", DisplayFont, 32f, InkSoft, "map_range");
            Box(range.rectTransform, new Vector2(0f, -252f), new Vector2(640f, 40f));

            var done = Picture(root, "Done", Kit("icon_check_big"), new Vector2(-345f, 150f), new Vector2(120f, 120f));

            var card = root.gameObject.AddComponent<JourneyChapter>();
            Set(card, "art", art);
            Set(card, "shade", shade.gameObject);
            Set(card, "lockIcon", lockIcon.gameObject);
            Set(card, "doneBadge", done.gameObject);
            Set(card, "title", title.GetComponent<LocalizedText>());
            Set(card, "range", range.GetComponent<LocalizedText>());
            var themeArt = new SerializedObject(card);
            var list = themeArt.FindProperty("themeArt");
            string[] order = { "navy", "violet", "teal", "rose", "emerald", "amber" };
            list.arraySize = order.Length;
            for (int i = 0; i < order.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = Art("chapter_" + order[i]);
            themeArt.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return card;
        }

        static void BuildHeader(Transform content, out Button close, out TMP_Text stars)
        {
            var header = Node("Header", content);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, HeaderHeight);
            header.anchoredPosition = Vector2.zero;

            var tab = Sliced(header, "Tab", Kit("header_tab"));
            tab.rectTransform.anchorMin = tab.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tab.rectTransform.pivot = new Vector2(0.5f, 1f);
            tab.rectTransform.sizeDelta = new Vector2(560f, 190f);
            tab.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            var title = Label(tab.transform, "Title", DisplayFont, 64f, Color.white, "map_journey");
            title.rectTransform.Fill();
            title.rectTransform.offsetMin = new Vector2(50f, 40f);
            title.rectTransform.offsetMax = new Vector2(-50f, -20f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 40f;
            title.fontSizeMax = 64f;
            Shadow(title, Hex("#0A1240", 0.75f), -0.8f);

            var closeImage = Image(header, "Close", null, Color.white, true);
            closeImage.sprite = Kit("btn_close");
            closeImage.preserveAspect = true;
            closeImage.rectTransform.anchorMin = closeImage.rectTransform.anchorMax = new Vector2(1f, 1f);
            closeImage.rectTransform.pivot = new Vector2(1f, 1f);
            closeImage.rectTransform.sizeDelta = new Vector2(124f, 124f);
            closeImage.rectTransform.anchoredPosition = new Vector2(-36f, -40f);
            close = UiKit.Button(closeImage.gameObject);

            var pill = Rounded(header, "Stars", 20, Hex("#3E1F9E"));
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(0f, 1f);
            pill.rectTransform.pivot = new Vector2(0f, 1f);
            pill.rectTransform.sizeDelta = new Vector2(200f, 96f);
            pill.rectTransform.anchoredPosition = new Vector2(36f, -54f);
            Border(pill.transform, 20, Hex("#FFD66E", 0.6f));
            Picture(pill.transform, "Icon", Sprite("star_on"), new Vector2(-55f, 0f), new Vector2(60f, 60f));
            stars = Label(pill.transform, "Count", DisplayFont, 44f, Color.white);
            stars.alignment = TextAlignmentOptions.MidlineLeft;
            Box(stars.rectTransform, new Vector2(35f, 0f), new Vector2(110f, 70f));
            stars.text = "0";
        }
    }
}
