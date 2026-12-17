using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Шапка игры как в референсе: слева монеты, по центру уровень, справа шестерёнка с раскрывающимся столбиком
    // (звук, музыка, вибрация, выход). Плашка «Собрано / Ходы / звёзды» и кнопка домой убраны, бустеры — объёмные
    // кнопки без подписей. Разовая сборка по префабу GameScreen.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.GameHudSetup.Apply
    public static class GameHudSetup
    {
        const string GamePrefab = "Assets/_Game/Prefabs/UI/Screens/GameScreen.prefab";
        const string KitDir = "Assets/_Game/Art/UI/Kit";
        const float Button = 128f;
        const string Green = "#A4EC4E";
        const string GreenDark = "#3DAA22";
        const string GreenDepth = "#1D6A10";

        static Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");

        // Картинки ловушек и аватары грузятся через Resources как одиночные спрайты.
        [MenuItem("BottleSort/UI/Import Trap And Avatar Sprites")]
        public static void ImportResourceSprites()
        {
            foreach (string folder in new[] { "Assets/_Game/Art/Resources/Traps", "Assets/_Game/Art/Resources/Avatars",
                         "Assets/_Game/Art/Resources/AvatarFrames", "Assets/_Game/Art/Resources/Fx" })
            {
                if (!AssetDatabase.IsValidFolder(folder))
                    continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                    // Ловушки рисуются premultiplied-материалом бутылки: сжатие оставляет цвет в прозрачных пикселях,
                    // и вокруг картинки проступает мусор. Они маленькие, храним без сжатия.
                    bool trap = folder.EndsWith("/Traps");
                    bool ready = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                                 && (!trap || importer.textureCompression == TextureImporterCompression.Uncompressed && !importer.alphaIsTransparency);
                    if (ready)
                        continue;
                    if (trap)
                    {
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        foreach (string platform in new[] { "Android", "iPhone" })
                        {
                            var settings = importer.GetPlatformTextureSettings(platform);
                            settings.overridden = true;
                            settings.format = TextureImporterFormat.RGBA32;
                            importer.SetPlatformTextureSettings(settings);
                        }
                    }
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    // Unity «растягивает» цвет края в прозрачные пиксели — для premultiplied это видимый ореол.
                    importer.alphaIsTransparency = !trap;
                    importer.mipmapEnabled = !trap;
                    importer.SaveAndReimport();
                }
            }
            Debug.Log("[GameHud] resource sprites");
        }

        [MenuItem("BottleSort/UI/Game HUD (reference style)")]
        public static void Apply()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{KitDir}/token_blank.png");
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            LoadFonts();
            var root = PrefabUtility.LoadPrefabContents(GamePrefab);
            var content = root.transform.Find("Content");
            var screen = root.GetComponent<GameScreen>();
            var hud = root.GetComponentInChildren<GameHud>(true);

            content.Find("Progress").gameObject.SetActive(false);
            content.Find("Home").gameObject.SetActive(false);

            RestyleCoins((RectTransform)content.Find("Coins"));

            SkinBoosters(content.Find("Boosters"));

            RestylePlate(content);
            foreach (string old in new[] { "Settings", "SettingsDimmer" })
            {
                var node = content.Find(old);
                if (node != null)
                    Object.DestroyImmediate(node.gameObject);
            }
            {
                int index = content.Find("HandLayer").GetSiblingIndex();
                var dimmer = Image(content, "SettingsDimmer", null, new Color(0.02f, 0.03f, 0.1f, 0.6f), true);
                dimmer.rectTransform.Fill(-400, -400, -400, -400);
                dimmer.transform.SetSiblingIndex(index);
                var dimmerGroup = Group(dimmer.gameObject, 0f, false);
                var dimmerButton = dimmer.gameObject.AddComponent<Button>();
                dimmerButton.transition = Selectable.Transition.None;

                var settings = Node("Settings", content);
                settings.SetSiblingIndex(index + 1);
                settings.anchorMin = settings.anchorMax = new Vector2(1f, 1f);
                settings.pivot = new Vector2(0.5f, 0.5f);
                settings.anchoredPosition = new Vector2(-40f - Button / 2f, -35f - Button / 2f);
                settings.sizeDelta = new Vector2(Button, Button);

                var menu = settings.gameObject.AddComponent<GameSettingsMenu>();
                var soundItem = Item(settings, "Sound", "icon_sound", Green, GreenDark, GreenDepth, out var soundFace, out var soundIcon);
                var musicItem = Item(settings, "Music", "icon_music", Green, GreenDark, GreenDepth, out var musicFace, out var musicIcon);
                var vibrationItem = Item(settings, "Vibration", "icon_vibration", Green, GreenDark, GreenDepth, out var vibrationFace, out var vibrationIcon);
                var homeItem = Item(settings, "Home", "icon_back", "#FF6E61", "#D2281F", "#7E1410", out _, out _);

                var gearButton = Item(settings, "Gear", "icon_settings", "#A983FF", "#6536E2", "#35187F", out _, out var gearIcon);

                Set(menu, "gear", gearButton);
                Set(menu, "gearIcon", gearIcon.rectTransform);
                Set(menu, "dimmer", dimmerButton);
                Set(menu, "dimmerGroup", dimmerGroup);
                var so = new SerializedObject(menu);
                var items = so.FindProperty("items");
                var all = new[] { soundItem, musicItem, vibrationItem, homeItem };
                items.arraySize = all.Length;
                for (int i = 0; i < all.Length; i++)
                    items.GetArrayElementAtIndex(i).objectReferenceValue = all[i].transform;
                Toggle(so, "sound", soundItem, soundFace, soundIcon);
                Toggle(so, "music", musicItem, musicFace, musicIcon);
                Toggle(so, "vibration", vibrationItem, vibrationFace, vibrationIcon);
                so.FindProperty("home").objectReferenceValue = homeItem;
                so.ApplyModifiedPropertiesWithoutUndo();

                // Выход в меню теперь в столбике настроек, GameScreen вешает на него тот же переход.
                Set(hud, "homeButton", homeItem);
                Set(screen, "settingsMenu", menu);
            }

            FitField(content);
            MovesPill(content, hud);

            PrefabUtility.SaveAsPrefabAsset(root, GamePrefab);
            PrefabUtility.UnloadPrefabContents(root);
            FixScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[GameHud] done");
        }

        // «Ходов: N» в верхнем ряду между монетами и шестерёнкой — видна только на уровнях с лимитом ходов.
        static void MovesPill(Transform content, GameHud hud)
        {
            var old = content.Find("MovesLeft");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var pill = Rounded(content, "MovesLeft", 16, Color.white);
            var gradient = Gradient(pill, Hex("#3A4FB0"), Hex("#1E2A70"));
            Border(pill.transform, 16, Hex("#F7C94A"));
            var rect = pill.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -66f);
            rect.sizeDelta = new Vector2(270f, 68f);
            var icon = Image(rect, "Icon", null, Color.white);
            icon.sprite = Kit("stat_hourglass");
            icon.preserveAspect = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(38f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(58f, 58f);
            var label = Text(rect, "Label", DisplayFont, 17, Color.white, TMPro.TextAlignmentOptions.Center, "hud_moves_left");
            label.enableAutoSizing = true;
            label.fontSizeMin = 28f;
            label.fontSizeMax = M(17);
            UiKit.Shadow(label, Hex("#0A1240", 0.7f));
            label.rectTransform.Fill(28, 4, 6, 6);
            pill.gameObject.SetActive(false);
            Set(hud, "movesLeftPill", pill.gameObject);
            Set(hud, "movesLeftBack", gradient);
            Set(hud, "movesLeft", label.GetComponent<LocalizedText>());
        }

        // Поле занимает место от плашки уровня до бустеров: плашки прогресса и подсказки над ним больше нет.
        const float FieldTop = 345f;
        const float FieldSide = 18f;
        const float FieldGapAboveBoosters = 24f;

        static void FitField(Transform content)
        {
            var field = (RectTransform)content.Find("Field");
            var boosters = (RectTransform)content.Find("Boosters");
            float boostersTop = boosters.anchoredPosition.y + boosters.sizeDelta.y * (1f - boosters.pivot.y);
            // По бокам поле почти до края экрана: ширина — главное, что ограничивает бутылки в рядах по 5–6.
            field.offsetMax = new Vector2(-FieldSide, -FieldTop);
            field.offsetMin = new Vector2(FieldSide, boostersTop + FieldGapAboveBoosters);
        }

        // В сцене Game у экрана свои переопределения (баннер поднимал бустеры и поле), их подстраиваем там же.
        static void FixScene()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Game.unity");
            var screen = Object.FindAnyObjectByType<GameScreen>(FindObjectsInactive.Include);
            var content = screen.transform.Find("Content");
            foreach (string name in new[] { "Coins", "LevelPlate", "LevelPlate Shadow" })
            {
                var node = content.Find(name);
                PrefabUtility.RevertObjectOverride(node, InteractionMode.AutomatedAction);
                PrefabUtility.RevertObjectOverride(node.gameObject, InteractionMode.AutomatedAction);
            }
            FitField(content);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        // Скруглённый квадрат с толщиной снизу, тёмной обводкой и бликом сверху, белая иконка по центру.
        internal static Button Item(RectTransform parent, string name, string icon, string top, string bottom, string depth,
            out Image face, out Image glyph)
        {
            var root = Node(name, parent);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(Button, Button);
            var body = Rounded(root, "Body", 15, Hex(depth), true);
            body.rectTransform.Fill();
            face = Rounded(body.transform, "Face", 14, Color.white, true);
            face.rectTransform.Fill(1.5f, 1.5f, 1.5f, 4.5f);
            Gradient(face, Hex(top), Hex(bottom));
            var gloss = Rounded(face.transform, "Gloss", 12, White(0.28f));
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 1f);
            gloss.rectTransform.offsetMin = new Vector2(M(3), 0f);
            gloss.rectTransform.offsetMax = new Vector2(-M(3), -M(2.5f));
            Border(body.transform, 15, Hex("#140F3A"));
            glyph = Image(face.transform, "Icon", icon, Color.white);
            glyph.rectTransform.Fill(11, 10, 11, 12);
            Shadow(glyph.rectTransform);
            return UiKit.Button(body.gameObject, root);
        }

        static void Shadow(RectTransform icon)
        {
            var shadow = Image(icon.parent, icon.name + " Shadow", null, new Color(0f, 0f, 0f, 0.25f));
            shadow.sprite = icon.GetComponent<Image>().sprite;
            shadow.rectTransform.anchorMin = icon.anchorMin;
            shadow.rectTransform.anchorMax = icon.anchorMax;
            shadow.rectTransform.offsetMin = icon.offsetMin + new Vector2(0f, -5f);
            shadow.rectTransform.offsetMax = icon.offsetMax + new Vector2(0f, -5f);
            shadow.transform.SetSiblingIndex(icon.GetSiblingIndex());
        }

        // Светлая плашка с тёмными цифрами, монета крупнее и заходит на левый край.
        internal static void RestyleCoins(RectTransform coins)
        {
            coins.anchorMin = coins.anchorMax = coins.pivot = new Vector2(0f, 1f);
            coins.anchoredPosition = new Vector2(92f, -50f);
            coins.sizeDelta = new Vector2(290f, 96f);
            var face = coins.Find("Face");
            var image = face.GetComponent<Image>();
            image.sprite = Kit("pill");
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = Color.white;
            var gradient = face.GetComponent<UiGradient>();
            if (gradient != null)
                gradient.enabled = false;
            face.Find("Border").gameObject.SetActive(false);
            face.Find("CoinGlow").gameObject.SetActive(false);
            var coin = (RectTransform)face.Find("Coin");
            coin.GetComponent<Image>().sprite = Kit("coin");
            coin.anchoredPosition = new Vector2(-6f, 2f);
            coin.sizeDelta = new Vector2(122f, 122f);
            var amount = face.Find("Amount").GetComponent<TMPro.TMP_Text>();
            amount.fontSharedMaterial = amount.font.material;
            amount.color = Hex("#5B3417");
            amount.alignment = TMPro.TextAlignmentOptions.Center;
            var rect = amount.rectTransform;
            rect.anchoredPosition = new Vector2(30f, 0f);
            rect.sizeDelta = new Vector2(-110f, 0f);
        }

        // Плашка уровня одной строкой: тёмно-фиолетовая, со светлой сиреневой рамкой и кремовым текстом.
        static void RestylePlate(Transform content)
        {
            var plate = (RectTransform)content.Find("LevelPlate");
            // Второй строкой под монетами и шестерёнкой, крупно и по центру.
            plate.sizeDelta = new Vector2(470f, 124f);
            plate.anchoredPosition = new Vector2(0f, -205f);
            var image = plate.GetComponent<Image>();
            image.color = Color.white;
            var gradient = plate.GetComponent<UiGradient>();
            if (gradient == null)
                gradient = plate.gameObject.AddComponent<UiGradient>();
            gradient.enabled = true;
            gradient.SetColors(Hex("#2F2880"), Hex("#1B1652"));
            var border = plate.Find("Border").GetComponent<Image>();
            border.color = Hex("#8C6CFF");
            foreach (string hidden in new[] { "Caption", "Tag" })
                plate.Find(hidden).gameObject.SetActive(false);
            var number = plate.Find("Number").GetComponent<TMPro.TMP_Text>();
            var rect = number.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(16f, 6f);
            rect.offsetMax = new Vector2(-16f, -4f);
            number.font = DisplayFont;
            number.fontSize = M(27);
            number.enableAutoSizing = true;
            number.fontSizeMin = 36f;
            number.fontSizeMax = M(27);
            number.color = Hex("#FFF1D2");
            number.alignment = TMPro.TextAlignmentOptions.Center;
            number.text = "Уровень 24";
            UiKit.Shadow(number, Hex("#0B0730", 0.8f), -0.8f);
            var shadow = content.Find("LevelPlate Shadow");
            if (shadow != null)
                shadow.gameObject.SetActive(false);
        }

        static void Toggle(SerializedObject menu, string field, Button button, Image face, Image icon)
        {
            var toggle = menu.FindProperty(field);
            toggle.FindPropertyRelative("button").objectReferenceValue = button;
            toggle.FindPropertyRelative("face").objectReferenceValue = face;
            toggle.FindPropertyRelative("icon").objectReferenceValue = icon;
        }

        // Объёмная стеклянная кнопка из набора вместо плоской с градиентом, подписи под бустерами убраны.
        static void SkinBoosters(Transform boosters)
        {
            foreach (Transform booster in boosters)
            {
                var face = booster.Find("FaceRoot/Face");
                if (face == null)
                    continue;
                var image = face.GetComponent<Image>();
                image.sprite = Kit("token_blank");
                image.type = UnityEngine.UI.Image.Type.Simple;
                image.preserveAspect = true;
                image.color = Color.white;
                var gradient = face.GetComponent<UiGradient>();
                if (gradient != null)
                    gradient.enabled = false;
                foreach (string hidden in new[] { "Inset", "Border" })
                {
                    var node = face.Find(hidden);
                    if (node != null)
                        node.gameObject.SetActive(false);
                }
                var label = booster.Find("Label");
                if (label != null)
                    label.gameObject.SetActive(false);
            }
        }
    }
}
