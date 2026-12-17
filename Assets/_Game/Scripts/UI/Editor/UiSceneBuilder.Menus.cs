using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    public static partial class UiSceneBuilder
    {
        const string LogoPath = "Assets/_Game/Art/sort_bottle_logo.png";
        const float LogoAspect = 698f / 1024f;

        static RawImage Logo(Transform parent, float width)
        {
            var rect = Node("Logo", parent);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);
            image.raycastTarget = false;
            rect.sizeDelta = M(width, width * LogoAspect);
            return image;
        }

        // Заставка собрана на «сцене» 390×844 по центру safe area: так координаты совпадают с Splash.dc.html.
        static UiScreen BuildSplash(Transform safeArea)
        {
            var screen = ScreenRoot<SplashScreen>(safeArea, "SplashScreen", out var content);
            var stage = Node("Stage", content);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = M(390, 844);
            // Макет считает от верха экрана, а мы стоим в safe area: центр экрана выше её центра на половину выреза.
            stage.anchoredPosition = new Vector2(0f, M(22));

            RectTransform At(RectTransform rect, float x, float y, float w, float h)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(M(x + w / 2f), -M(y + h / 2f));
                rect.sizeDelta = M(w, h);
                return rect;
            }

            var halo = Image(stage, "Halo", "glow", Hex("#9B78FF", 0.45f));
            At(halo.rectTransform, 195 - 180, 470 - 180, 360, 360);
            Motion(halo.gameObject, IdleMotion.Kind.Pulse, 4f, 0.1f);

            var logoRoot = At(Node("LogoRoot", stage), 45, 96, 300, 300 * LogoAspect);
            var logoGroup = Group(logoRoot.gameObject, 1f, false);
            var logo = Logo(logoRoot, 300);
            logo.rectTransform.Fill();
            Motion(logo.gameObject, IdleMotion.Kind.Float, 3.4f, M(7));

            var pourerRoot = At(Node("Pourer", stage), 114, 289, 58, 138);
            pourerRoot.localRotation = Quaternion.Euler(0f, 0f, -62f);
            var pourer = PlaceBottle(pourerRoot, "Bottle", 56);
            ((RectTransform)pourer.transform).anchorMin = ((RectTransform)pourer.transform).anchorMax = new Vector2(0.5f, 0f);

            var stream = Image(stage, "Stream", null, Color.white);
            var streamRect = stream.rectTransform;
            streamRect.anchorMin = streamRect.anchorMax = new Vector2(0f, 1f);
            streamRect.pivot = new Vector2(0.5f, 1f);
            streamRect.anchoredPosition = new Vector2(M(195), -M(330));
            streamRect.sizeDelta = new Vector2(M(9), M(100));
            var streamColors = Gradient(stream, Color.white, Color.white, true);
            var streamShine = Image(stream.transform, "Shine", "shine", White(0.35f));
            streamShine.rectTransform.Fill();

            var ripple = Image(stage, "Ripple", "ring", Color.white);
            ripple.rectTransform.anchorMin = ripple.rectTransform.anchorMax = new Vector2(0f, 1f);
            ripple.rectTransform.pivot = new Vector2(0.5f, 1f);
            ripple.rectTransform.anchoredPosition = new Vector2(M(195), -M(500));
            ripple.rectTransform.sizeDelta = M(26, 9);
            Motion(ripple.gameObject, IdleMotion.Kind.Pulse, 0.5f, 0.4f);
            Group(ripple.gameObject, 1f, false);

            var targetRoot = At(Node("Target", stage), 149, 400, 92, 220);
            var target = PlaceBottle(targetRoot, "Bottle", 90);

            var sparks = At(Node("Sparks", stage), 191, 500, 9, 9);
            for (int i = 0; i < 10; i++)
            {
                var spark = Image(sparks, "Spark " + i, "glow", i % 2 == 0 ? Color.white : Hex("#FFE07A"));
                spark.rectTransform.sizeDelta = M(16, 16);
                Group(spark.gameObject, 0f, false);
            }

            var shelf = Shelf(stage, "Shelf", 250);
            shelf.anchorMin = shelf.anchorMax = new Vector2(0f, 1f);
            shelf.pivot = new Vector2(0f, 1f);
            shelf.anchoredPosition = new Vector2(M(70), -M(612));

            var caption = Text(stage, "Caption", DisplayFont, 19, Hex("#F0ECFF", 0.92f), TextAlignmentOptions.Center, "splash_caption");
            At(caption.rectTransform, 0, 664, 390, 26);

            var bar = Rounded(stage, "Progress", 8, Hex("#000000", 0.35f));
            At(bar.rectTransform, 65, 704, 260, 16);
            bar.gameObject.AddComponent<RectMask2D>();
            var fill = Rounded(bar.transform, "Fill", 8, Color.white);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0.06f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            Gradient(fill, Hex("#8EE07A"), Hex("#2A9E4A"));
            var shine = Image(bar.transform, "Shine", "shine", White(0.45f));
            shine.rectTransform.anchorMin = new Vector2(0f, 0f);
            shine.rectTransform.anchorMax = new Vector2(0f, 1f);
            shine.rectTransform.sizeDelta = new Vector2(M(40), 0f);
            var sweep = Motion(shine.gameObject, IdleMotion.Kind.Sweep, 1.8f, 0f);
            Set(sweep, "sweepRange", new Vector2(M(-30), M(290)));
            Set(sweep, "sweepPause", 0f);
            Border(bar.transform, 8, Hex("#DCD2FF", 0.4f));

            var loading = Text(stage, "Loading", BodyFont, 13, Hex("#E1DCFF", 0.8f), TextAlignmentOptions.Center, "splash_loading");
            At(loading.rectTransform, 0, 734, 390, 20);

            Set(screen, "logo", logoRoot);
            Set(screen, "logoGroup", logoGroup);
            Set(screen, "pourer", pourer);
            Set(screen, "target", target);
            Set(screen, "stream", streamRect);
            Set(screen, "streamColors", streamColors);
            Set(screen, "ripple", ripple.rectTransform);
            Set(screen, "sparks", sparks);
            Set(screen, "progressFill", fill.rectTransform);
            Set(screen, "loadingLabel", loading.GetComponent<LocalizedText>());
            Set(screen, "mockupScale", K);
            ScreenMotionSetup.SplashOutro(screen);
            BrandIntroSetup.AddTo(screen);
            return screen;
        }

        // Место под баннер внизу: отступ 18 и плашка 50 с рамкой 1.5 (в макете она content-box).
        const float Banner = 18f + 53f;

        // Main.dc.html: сверху вниз от safe area (в макете 54 pt = 44 выреза + 10), снизу вверх от края.
        // У кнопок рамка снаружи (content-box), поэтому высоты больше на две рамки: 93, 68, 66.
        static UiScreen BuildMenu(Transform safeArea)
        {
            var screen = ScreenRoot<MainMenuScreen>(safeArea, "MainMenuScreen", out var content);

            var settings = IconButton(content, "Settings", "settings", false);
            ((RectTransform)settings.transform.parent).Place(new Vector2(0f, 1f), new Vector2(20, -10),
                new Vector2(IconButtonSize, IconButtonSize));
            var coinsRoot = CoinPill(content, "Coins", 130, 47, false, out var coins, true);
            coinsRoot.Place(new Vector2(1f, 1f), new Vector2(-20, -12), new Vector2(130, 47));
            var coinsButton = Button(coinsRoot.Find("Face").gameObject, coinsRoot);

            const float logoTop = 10f + IconButtonSize + 14f;
            var logo = Logo(content, 270);
            logo.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -logoTop), new Vector2(270, 270 * LogoAspect));
            Motion(logo.gameObject, IdleMotion.Kind.Float, 3.2f, M(8));

            // Полка с бутылками занимает всё между логотипом и круглыми кнопками, содержимое по центру.
            const float roundBottom = Banner + 18f + 68f + 18f + 93f + 22f;
            const float roundHeight = 66f + 6f + 18f;
            var heroArea = Node("Hero", content);
            heroArea.anchorMin = new Vector2(0f, 0f);
            heroArea.anchorMax = new Vector2(1f, 1f);
            heroArea.offsetMin = new Vector2(0f, M(roundBottom + roundHeight + 18f));
            heroArea.offsetMax = new Vector2(0f, -M(logoTop + 270 * LogoAspect));
            var heroRow = Node("Row", heroArea);
            heroRow.anchorMin = heroRow.anchorMax = new Vector2(0.5f, 0.5f);
            heroRow.sizeDelta = M(320, 134 + 6);
            Set(heroArea.gameObject.AddComponent<FitInParent>(), "content", heroRow);
            var sizes = new[] { 44f, 52f, 56f, 52f, 44f };
            var periods = new[] { 3.4f, 3.0f, 3.6f, 3.2f, 3.8f };
            var phases = new[] { 0.4f, 1.2f, 2.0f, 0.8f, 1.6f };
            var heroes = new List<BottleStubView>();
            float x = -(sizes[0] + sizes[1] + sizes[2] + sizes[3] + sizes[4] + 40f) / 2f;
            for (int i = 0; i < sizes.Length; i++)
            {
                var holder = Node("Bottle " + (i + 1), heroRow);
                holder.Place(new Vector2(0.5f, 0f), new Vector2(x + sizes[i] / 2f, 6), new Vector2(sizes[i], sizes[i] * 2.4f),
                    new Vector2(0.5f, 0f));
                Motion(holder.gameObject, IdleMotion.Kind.Float, periods[i], M(8), phases[i] / periods[i]);
                var bottle = PlaceBottle(holder, "View", sizes[i]);
                heroes.Add(bottle);
                x += sizes[i] + 10f;
            }
            var shelf = Shelf(heroRow, "Shelf", 320);
            shelf.anchorMin = shelf.anchorMax = new Vector2(0.5f, 0f);
            shelf.pivot = new Vector2(0.5f, 1f);
            shelf.anchoredPosition = new Vector2(0f, M(12));

            var round = Node("RoundButtons", content);
            round.Place(new Vector2(0.5f, 0f), new Vector2(0, roundBottom), new Vector2(330, roundHeight), new Vector2(0.5f, 0f));
            var gift = RoundButton(round, "Gift", -88, "gift", "menu_gift", Hex("#FF8BCB"), Hex("#D81B60"), Hex("#6E0028", 0.35f));
            var bonus = RoundButton(round, "Bonus", 0, "calendar", "menu_bonus", Hex("#66E9FF"), Hex("#0870D5"), Hex("#00286E", 0.35f));
            var luck = RoundButton(round, "Luck", 88, "wheel", "menu_luck", Hex("#E474FF"), Hex("#7E25D4"), Hex("#320064", 0.35f));
            var giftBadge = RoundBadge(gift, Hex("#FF3D3D"), Hex("#FF3D3D"), Color.white, "1");
            var luckBadge = RoundBadge(luck, Hex("#FFC107"), Hex("#FF8A00"), Hex("#3A1A00"), "2");

            const float playBottom = Banner + 18f + 68f + 18f;
            var play = ColorButton(content, "Play", Hex("#B6FF6E"), Hex("#17A523"), 30, Hex("#0E6B17"), 8, out var playFace);
            var playRect = (RectTransform)play.transform;
            playRect.BottomBand(playBottom, 93, 20, 20);
            playFace.GetComponent<UiGradient>().SetColors(Hex("#B6FF6E"), Hex("#5BDB33"), 0.45f, Hex("#17A523"));
            SoftShadow(playRect, 18 + 8, 30, 0.45f);
            var pulse = Rounded(play.transform, "Pulse", 30 + 12, Hex("#9BFF4F", 0.55f));
            pulse.rectTransform.Fill();
            pulse.transform.SetAsFirstSibling();
            Group(pulse.gameObject, 0.55f, false);
            Motion(pulse.gameObject, IdleMotion.Kind.Ripple, 2.2f, M(12));
            playFace.gameObject.AddComponent<RectMask2D>();
            var playShine = Image(playFace, "Shine", "shine", White(0.45f));
            playShine.rectTransform.anchorMin = new Vector2(0f, 0f);
            playShine.rectTransform.anchorMax = new Vector2(0f, 1f);
            playShine.rectTransform.sizeDelta = new Vector2(M(70), 0f);
            playShine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            var playSweep = Motion(playShine.gameObject, IdleMotion.Kind.Sweep, 3.4f, 0f);
            Set(playSweep, "sweepRange", new Vector2(M(-60), M(420)));
            Set(playSweep, "sweepPause", 0.4f);
            var playTitle = Node("Title", playFace);
            playTitle.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 9.2f), new Vector2(300, 44));
            var playLabel = IconLabel(playTitle, "icon_play", 28, "menu_play", 36, 10, out _);
            playLabel.characterSpacing = Spacing(1f, 36);
            Shadow(playLabel, Hex("#0E6B17"), -0.8f);
            var playLevel = Text(playFace, "Level", HeavyFont, 15, Hex("#08450F"), TextAlignmentOptions.Center, "menu_play_level");
            playLevel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -20.8f), new Vector2(200, 20));

            var levels = MenuButton(content, "Levels", true, Hex("#66E9FF"), Hex("#0870D5"), Hex("#04478C"), "icon_map", "menu_levels",
                Hex("#00286E", 0.6f), out var levelsProgress);
            var shop = MenuButton(content, "Shop", false, Hex("#FFD957"), Hex("#FF7A00"), Hex("#A84A00"), "icon_bag", "menu_shop",
                Hex("#783200", 0.6f), out _);

            var toast = BuildToast(content, 120);

            Set(screen, "settingsButton", settings);
            Set(screen, "coinsButton", coinsButton);
            Set(screen, "coins", coins);
            Set(screen, "giftButton", gift);
            Set(screen, "bonusButton", bonus);
            Set(screen, "luckButton", luck);
            Set(screen, "giftBadge", giftBadge.gameObject);
            Set(screen, "luckBadge", luckBadge.gameObject);
            Set(screen, "luckCount", luckBadge.GetComponentInChildren<TMP_Text>());
            Set(screen, "playButton", play);
            Set(screen, "playLevel", playLevel.GetComponent<LocalizedText>());
            Set(screen, "levelsButton", levels);
            Set(screen, "levelsProgress", levelsProgress.GetComponent<LocalizedText>());
            Set(screen, "shopButton", shop);
            Set(screen, "heroBottles", heroes);
            Set(screen, "toast", toast);
            ScreenMotionSetup.MenuIntro(screen);
            return screen;
        }

        // Кнопки «Уровни» и «Магазин»: две колонки с зазором 14, высота 64 + рамка, «дно» 6 pt.
        static Button MenuButton(Transform content, string name, bool left, Color top, Color bottom, Color depth, string icon,
            string key, Color textShadow, out TMP_Text subtitle)
        {
            var button = ColorButton(content, name, top, bottom, 22, depth, 6, out var face);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
            rect.anchorMax = new Vector2(left ? 0.5f : 1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(M(left ? 20 : 7), M(Banner + 18));
            rect.offsetMax = new Vector2(-M(left ? 7 : 20), M(Banner + 18 + 68));
            SoftShadow(rect, 14 + 6, 24, 0.4f);

            var label = IconLabel(face, icon, 24, key, 20, 10, out _);
            Shadow(label, textShadow, -0.7f);
            subtitle = null;
            if (!left)
                return button;

            // Подпись «24 / 1000» под названием: колонка с line-height 1.05.
            var column = Node("Column", label.transform.parent);
            column.SetSiblingIndex(label.transform.GetSiblingIndex());
            var vertical = column.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.childAlignment = TextAnchor.MiddleLeft;
            vertical.childControlWidth = vertical.childControlHeight = true;
            vertical.childForceExpandWidth = vertical.childForceExpandHeight = false;
            vertical.spacing = M(-4);
            label.transform.SetParent(column, false);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            subtitle = Text(column, "Progress", BodyFont, 12, Hex("#E6F7FF"), TextAlignmentOptions.MidlineLeft, "menu_levels_progress");
            return button;
        }

        static Button RoundButton(Transform parent, string name, float x, string icon, string key, Color top, Color bottom, Color inset)
        {
            var root = Node(name, parent);
            root.Place(new Vector2(0.5f, 1f), new Vector2(x, 0), new Vector2(76, 90), new Vector2(0.5f, 1f));
            var faceRoot = Node("FaceRoot", root);
            faceRoot.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(66, 66), new Vector2(0.5f, 1f));
            SoftShadow(faceRoot, 8, 18, 0.4f);
            var face = Rounded(faceRoot, "Face", 22, Color.white);
            face.rectTransform.Fill();
            Gradient(face, top, bottom);
            InsetBottom(face.transform, 22, inset);
            Border(face.transform, 22, White(0.45f));
            var glyph = Image(face.transform, "Icon", "icon_" + icon, Color.white);
            glyph.rectTransform.sizeDelta = M(30, 30) * (27f / 24f);
            var label = Text(root, "Label", BodyFont, 13, Color.white, TextAlignmentOptions.Center, key);
            label.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -72), new Vector2(90, 18), new Vector2(0.5f, 1f));
            return Button(root.gameObject);
        }

        // Бейдж на круглой кнопке: 22 pt плюс белая рамка 2 снаружи, угол −6/−6.
        static Image RoundBadge(Button button, Color top, Color bottom, Color ink, string sample)
        {
            var face = button.transform.Find("FaceRoot/Face");
            var badge = Pill(face, "Badge", 26, 3, 13, 2, 13, ink, out var label);
            badge.rectTransform.Place(new Vector2(1f, 1f), new Vector2(6, 6), new Vector2(26, 26), new Vector2(1f, 1f));
            Gradient(badge, top, bottom);
            label.text = sample;
            return badge;
        }

        static UiScreen BuildLevels(Transform safeArea)
        {
            var screen = ScreenRoot<LevelMapScreen>(safeArea, "LevelMapScreen", out var content);
            var scrollRect = Node("Scroll", content).Fill(0, 100, 0, 0);
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            var viewport = Node("Viewport", scrollRect).Fill();
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            var mapContent = Node("Content", viewport);
            scroll.viewport = viewport;
            scroll.content = mapContent;
            BuildToast(content, 150);
            JourneySetup.Populate(screen.gameObject);
            return screen;
        }
    }
}
