using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Меню-мастерская поверх готового префаба MainMenuScreen: живой фон, прежний логотип,
    // зелёная «Играть» с глянцем и ряд круглых стеклянных кнопок. Шапка (настройки, монеты) и тост остаются как были.
    // Пересобирает только то, что трогает, остальные ручные правки префаба живут.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.UiSceneBuilder.ApplyWorkshopMenu
    public static partial class UiSceneBuilder
    {
        const string MenuPrefabPath = PrefabsDir + "/Screens/MainMenuScreen.prefab";
        const string WorkshopArt = "Assets/_Game/Art/Menu/menu_workshop.png";
        const string StreamMaterialPath = "Assets/_Game/Art/Menu/WaterStream.mat";

        // Точки на картинке мастерской, пиксели 941×1672, y сверху
        static readonly Vector2 TapMouth = new Vector2(776f, 601f);
        static readonly Vector2 FlaskSurface = new Vector2(754f, 1046f);
        static readonly Rect TankWater = new Rect(292f, 548f, 356f, 290f);

        [MenuItem("BottleSort/UI/Menu: Workshop Style")]
        public static void ApplyWorkshopMenu()
        {
            LoadFonts();
            _bottlePrefab = AssetDatabase.LoadAssetAtPath<BottleStubView>(BottleStubPath);
            var background = ImportWorkshopArt();
            var streamMaterial = StreamMaterial();
            var settingsInScene = SettingsPlacementInMenuScene();

            var root = PrefabUtility.LoadPrefabContents(MenuPrefabPath);
            try
            {
                var screen = root.GetComponent<MainMenuScreen>();
                var content = (RectTransform)root.transform.Find("Content");
                foreach (string old in new[] { "Hero", "RoundButtons", "Logo", "Play", "Play Shadow", "Levels", "Levels Shadow",
                             "Shop", "Shop Shadow", "Gift" })
                    DestroyChild(content, old);
                DestroyChild(root.transform, "Workshop");

                BuildWorkshop(root.transform, background, streamMaterial);
                BuildWorkshopUi(screen, content, settingsInScene);
                // Логотип и кнопки собраны позже тоста, без этого «Подарок уже забран» прячется под логотипом
                content.Find("Toast")?.SetAsLastSibling();
                ScreenMotionSetup.MenuIntro(screen);
                PrefabUtility.SaveAsPrefabAsset(root, MenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[UiSceneBuilder] Workshop menu applied to " + MenuPrefabPath);
        }

        // Кнопку настроек в сцене Menu двигали и уменьшали руками; подарок ставим рядом с ней такой, какой её видно в игре
        static (Vector2 position, Vector3 scale)? SettingsPlacementInMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenesDir + "/Menu.unity", OpenSceneMode.Additive);
            try
            {
                foreach (var screen in Object.FindObjectsByType<MainMenuScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var settings = screen.transform.Find("Content/Settings") as RectTransform;
                    if (settings != null)
                        return (settings.anchoredPosition, settings.localScale);
                }
                return null;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null)
                Object.DestroyImmediate(child.gameObject);
        }

        static Sprite ImportWorkshopArt()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(WorkshopArt);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(WorkshopArt);
        }

        static Material StreamMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(StreamMaterialPath);
            if (material != null)
                return material;
            material = new Material(Shader.Find("BottleSort/UI/WaterStream")) { name = "WaterStream" };
            material.SetColor("_Water", Hex("#5FB8F5"));
            AssetDatabase.CreateAsset(material, StreamMaterialPath);
            return material;
        }

        static Image WorkshopImage(Transform parent, string name, string sprite, Color color)
        {
            var image = Image(parent, name, null, color);
            image.sprite = WorkshopSprite(sprite);
            return image;
        }

        static void BuildWorkshop(Transform screenRoot, Sprite background, Material streamMaterial)
        {
            var workshop = Node("Workshop", screenRoot);
            workshop.SetAsFirstSibling();
            workshop.gameObject.AddComponent<Canvas>();
            var view = workshop.gameObject.AddComponent<MenuWorkshop>();

            var artImage = Image(workshop, "Art", null, Color.white);
            artImage.sprite = background;
            var art = artImage.rectTransform;
            art.sizeDelta = MenuWorkshop.ArtSize;

            var pins = new List<MenuWorkshop.Pin>();
            void Pinned(RectTransform target, Vector2 center, Vector2 size) =>
                pins.Add(new MenuWorkshop.Pin { target = target, center = center, size = size });

            // Под кнопками картинка темнеет, чтобы подписи читались на любом фоне
            var shade = Image(workshop, "Bottom Shade", null, Color.white);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            Gradient(shade, Hex("#050B1E", 0f), Hex("#050B1E", 0.75f));

            var lamps = new List<MenuWorkshop.Lamp>();
            void Lamp(string name, Vector2 center, float size, Color color, float flicker, float speed)
            {
                var glow = Image(art, name, "glow", color);
                Pinned(glow.rectTransform, center, new Vector2(size, size));
                lamps.Add(new MenuWorkshop.Lamp { glow = glow, alpha = color.a, flicker = flicker, speed = speed });
            }
            Lamp("Lamp Glow", new Vector2(222f, 268f), 320f, Hex("#FFB45A", 0.32f), 0.05f, 0.9f);
            Lamp("Lantern Glow", new Vector2(68f, 1012f), 190f, Hex("#FFA040", 0.4f), 0.1f, 2.2f);

            var stars = new List<Image>();
            foreach (var point in new[] { new Vector2(848f, 380f), new Vector2(905f, 345f), new Vector2(852f, 564f),
                         new Vector2(873f, 458f), new Vector2(925f, 520f) })
            {
                var star = WorkshopImage(art, "Star " + (stars.Count + 1), "sparkle", White(0.9f));
                Pinned(star.rectTransform, point, new Vector2(26f, 26f));
                stars.Add(star);
            }

            var bubble = WorkshopImage(art, "Bubble", "bubble", White(0.85f));
            bubble.rectTransform.sizeDelta = new Vector2(12f, 12f);

            var dust = Image(art, "Dust", "glow", Hex("#FFDDA8", 0.55f));
            dust.rectTransform.sizeDelta = new Vector2(8f, 8f);

            var stream = Image(art, "Stream", null, Color.white);
            stream.material = streamMaterial;
            var down = FlaskSurface - TapMouth;
            Pinned(stream.rectTransform, (TapMouth + FlaskSurface) * 0.5f, new Vector2(70f, down.magnitude + 6f));
            // Картинка с y вниз, Canvas с y вверх: поворачиваем так, чтобы низ полосы смотрел на поверхность в колбе
            stream.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(down.x, down.y) * Mathf.Rad2Deg);

            var ripples = new List<Image>();
            for (int i = 0; i < 3; i++)
            {
                var ripple = WorkshopImage(art, "Ripple " + (i + 1), "water_ring", Hex("#E6F6FF", 0.5f));
                Pinned(ripple.rectTransform, FlaskSurface + new Vector2(0f, 2f), new Vector2(120f, 24f));
                ripples.Add(ripple);
            }
            var foam = WorkshopImage(art, "Foam", "foam", White(0.6f));
            Pinned(foam.rectTransform, FlaskSurface, new Vector2(40f, 13f));
            var drops = new List<Image>();
            for (int i = 0; i < 4; i++)
            {
                var drop = WorkshopImage(art, "Drop " + (i + 1), "bubble", Hex("#DFF3FF", 0.95f));
                Pinned(drop.rectTransform, FlaskSurface - new Vector2(0f, 4f), new Vector2(6f, 6f));
                drops.Add(drop);
            }

            Set(view, "art", art);
            SetPins(view, pins);
            SetLamps(view, lamps);
            Set(view, "stars", stars);
            Set(view, "ripples", ripples);
            Set(view, "drops", drops);
            Set(view, "foam", foam);
            Set(view, "bubble", bubble);
            Set(view, "dust", dust);
        }

        static void SetPins(MenuWorkshop view, List<MenuWorkshop.Pin> pins)
        {
            var so = new SerializedObject(view);
            var list = so.FindProperty("pins");
            list.arraySize = pins.Count;
            for (int i = 0; i < pins.Count; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("target").objectReferenceValue = pins[i].target;
                item.FindPropertyRelative("center").vector2Value = pins[i].center;
                item.FindPropertyRelative("size").vector2Value = pins[i].size;
            }
            so.FindProperty("tank").rectValue = TankWater;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetLamps(MenuWorkshop view, List<MenuWorkshop.Lamp> lamps)
        {
            var so = new SerializedObject(view);
            var list = so.FindProperty("lamps");
            list.arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("glow").objectReferenceValue = lamps[i].glow;
                item.FindPropertyRelative("alpha").floatValue = lamps[i].alpha;
                item.FindPropertyRelative("flicker").floatValue = lamps[i].flicker;
                item.FindPropertyRelative("speed").floatValue = lamps[i].speed;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        const float WorkshopRound = 62f;

        static void BuildWorkshopUi(MainMenuScreen screen, RectTransform content, (Vector2 position, Vector3 scale)? settingsInScene)
        {
            // Подарок рядом с настройками и ровно на их высоте, даже если настройки двигали руками
            var gift = IconButton(content, "Gift", "gift", false);
            var settings = (RectTransform)content.Find("Settings");
            var giftRect = (RectTransform)gift.transform.parent;
            giftRect.anchorMin = giftRect.anchorMax = settings.anchorMin;
            giftRect.pivot = settings.pivot;
            giftRect.sizeDelta = settings.sizeDelta;
            var settingsPosition = settingsInScene?.position ?? settings.anchoredPosition;
            var settingsScale = settingsInScene?.scale ?? settings.localScale;
            giftRect.localScale = settingsScale;
            giftRect.anchoredPosition = settingsPosition + new Vector2((settings.sizeDelta.x + M(14)) * settingsScale.x, 0f);
            var giftBadge = CornerBadge(gift.transform, Hex("#FF3D3D"), Hex("#E0182B"), Color.white, "1");

            var logo = Logo(content, 250);
            logo.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -(10 + IconButtonSize + 8)), new Vector2(250, 250 * LogoAspect),
                new Vector2(0.5f, 1f));
            Motion(logo.gameObject, IdleMotion.Kind.Float, 3.2f, M(8));

            const float rowBottom = Banner + 10f;
            const float rowHeight = WorkshopRound + 34f;
            var row = Node("RoundButtons", content);
            row.Place(new Vector2(0.5f, 0f), new Vector2(0, rowBottom), new Vector2(350, rowHeight), new Vector2(0.5f, 0f));
            var shop = GlassButton(row, "Shop", -129, "bag", "menu_shop");
            var luck = GlassButton(row, "Luck", -43, "wheel", "menu_luck");
            var bonus = GlassButton(row, "Bonus", 43, "calendar", "menu_bonus");
            var levels = GlassButton(row, "Levels", 129, "map", "menu_levels");
            var luckBadge = CornerBadge(luck.transform.Find("Face"), Hex("#FFC107"), Hex("#FF8A00"), Hex("#3A1A00"), "2");
            var progress = Text(levels.transform, "Progress", BodyFont, 10.5f, White(0.7f), TextAlignmentOptions.Center,
                "menu_levels_progress");
            progress.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -(WorkshopRound + 20)), new Vector2(90, 14),
                new Vector2(0.5f, 1f));

            const float playBottom = rowBottom + rowHeight + 14f;
            var play = ColorButton(content, "Play", Hex("#B6FF6E"), Hex("#17A523"), 37, Hex("#0E6B17"), 7, out var playFace);
            var playRect = (RectTransform)play.transform;
            playRect.Place(new Vector2(0.5f, 0f), new Vector2(0, playBottom + 7), new Vector2(232, 74), new Vector2(0.5f, 0f));
            playFace.GetComponent<UiGradient>().SetColors(Hex("#B6FF6E"), Hex("#5BDB33"), 0.45f, Hex("#17A523"));
            SoftShadow(playRect, 12, 26, 0.45f);
            var pulse = Rounded(play.transform, "Pulse", 37 + 10, Hex("#9BFF4F", 0.5f));
            pulse.rectTransform.Fill();
            pulse.transform.SetAsFirstSibling();
            Group(pulse.gameObject, 0.5f, false);
            Motion(pulse.gameObject, IdleMotion.Kind.Ripple, 2.4f, M(10));
            playFace.gameObject.AddComponent<RectMask2D>();

            // Глянец: светлая «линза» в верхней половине, как у выпуклой стеклянной кнопки
            var gloss = Rounded(playFace, "Gloss", 33, Color.white);
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            gloss.rectTransform.anchorMax = Vector2.one;
            gloss.rectTransform.offsetMin = new Vector2(M(7), 0f);
            gloss.rectTransform.offsetMax = new Vector2(-M(7), -M(3));
            Gradient(gloss, White(0.5f), White(0.04f));

            // Мягкая полоса света проходит по кнопке и надолго замирает за краем
            var shine = Image(playFace, "Shine", null, White(0.55f));
            shine.sprite = WorkshopSprite("gloss_band");
            shine.rectTransform.anchorMin = new Vector2(0f, -0.3f);
            shine.rectTransform.anchorMax = new Vector2(0f, 1.3f);
            shine.rectTransform.sizeDelta = new Vector2(M(54), 0f);
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            var sweep = Motion(shine.gameObject, IdleMotion.Kind.Sweep, 4.2f, 0f);
            Set(sweep, "sweepRange", new Vector2(M(-50), M(290)));
            Set(sweep, "sweepPause", 0.55f);

            var playTitle = Text(playFace, "Title", DisplayFont, 31, Color.white, TextAlignmentOptions.Center, "menu_play");
            playTitle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 9), new Vector2(210, 40));
            playTitle.characterSpacing = Spacing(1f, 31);
            Shadow(playTitle, Hex("#0E6B17"), -0.8f);
            var playLevel = Text(playFace, "Level", HeavyFont, 14, Hex("#08450F"), TextAlignmentOptions.Center, "menu_play_level");
            playLevel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -19), new Vector2(200, 20));

            // Искорка на углу кнопки вспыхивает и гаснет
            var sparkle = Image(play.transform, "Sparkle", null, White(0.95f));
            sparkle.sprite = WorkshopSprite("sparkle");
            sparkle.rectTransform.Place(new Vector2(0f, 1f), new Vector2(26, -10), new Vector2(26, 26), new Vector2(0.5f, 0.5f));
            Group(sparkle.gameObject, 0f, false);
            Motion(sparkle.gameObject, IdleMotion.Kind.Twinkle, 2.8f, 0f, 0.3f);

            Set(screen, "giftButton", gift);
            Set(screen, "giftBadge", giftBadge.gameObject);
            Set(screen, "bonusButton", bonus);
            Set(screen, "luckButton", luck);
            Set(screen, "luckBadge", luckBadge.gameObject);
            Set(screen, "luckCount", luckBadge.GetComponentInChildren<TMP_Text>());
            Set(screen, "playButton", play);
            Set(screen, "playLevel", playLevel.GetComponent<LocalizedText>());
            Set(screen, "levelsButton", levels);
            Set(screen, "levelsProgress", progress.GetComponent<LocalizedText>());
            Set(screen, "shopButton", shop);
            Set(screen, "heroBottles", new List<BottleStubView>());
        }

        // Круглая кнопка из тёмного стекла с тонкой обводкой и подписью под ней
        static Button GlassButton(RectTransform row, string name, float x, string icon, string key)
        {
            var root = Node(name, row);
            root.Place(new Vector2(0.5f, 1f), new Vector2(x, 0), new Vector2(84, WorkshopRound + 34), new Vector2(0.5f, 1f));
            var face = Rounded(root, "Face", WorkshopRound / 2f, Hex("#0B1838", 0.78f), true);
            face.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(WorkshopRound, WorkshopRound), new Vector2(0.5f, 1f));
            SoftShadow(face.rectTransform, 6, 16, 0.45f);
            var sheen = Rounded(face.transform, "Sheen", WorkshopRound / 2f, Color.white);
            sheen.rectTransform.Fill();
            Gradient(sheen, White(0.16f), White(0f));
            Border(face.transform, WorkshopRound / 2f, Hex("#B4DCFF", 0.42f));
            var glyph = Image(face.transform, "Icon", "icon_" + icon, Color.white);
            glyph.rectTransform.sizeDelta = M(28, 28);
            var label = Text(root, "Label", BodyFont, 12.5f, Color.white, TextAlignmentOptions.Center, key);
            label.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -(WorkshopRound + 4)), new Vector2(96, 17), new Vector2(0.5f, 1f));
            Shadow(label, Hex("#000814", 0.8f), -0.8f);
            return Button(root.gameObject, face.transform);
        }

        static Image CornerBadge(Transform face, Color top, Color bottom, Color ink, string sample)
        {
            var badge = Pill(face, "Badge", 24, 3, 12, 2, 12, ink, out var label);
            badge.rectTransform.Place(new Vector2(1f, 1f), new Vector2(6, 6), new Vector2(24, 24), new Vector2(1f, 1f));
            Gradient(badge, top, bottom);
            label.text = sample;
            return badge;
        }
    }
}
