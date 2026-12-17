using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Окно настроек в стиле набора: висящий заголовок, плашка уведомлений с переключателем, три крупные кнопки
    // «Звук / Вибрация / Музыка», язык и вход через Apple и Google. Пересобирает содержимое префаба SettingsPopup,
    // корень и компонент остаются, ссылки сцены не ломаются.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.SettingsSetup.Apply
    public static class SettingsSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/SettingsPopup.prefab";
        const string KitDir = "Assets/_Game/Art/UI/Kit";
        static readonly Color Card = Hex("#16245F", 0.9f);
        static readonly Color Light = Hex("#CFE0FF");

        static Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{KitDir}/{name}.png");

        [MenuItem("BottleSort/UI/Settings (kit style)")]
        public static void Apply()
        {
            LoadFonts();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var popup = root.GetComponent<SettingsPopup>();
            var content = root.transform.Find("Content");
            for (int i = content.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(content.GetChild(i).gameObject);

            var dim = Image(content, "Dimmer", null, new Color(0.01f, 0.02f, 0.08f, 0.72f), true);
            dim.rectTransform.Fill(-400, -400, -400, -400);
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            Set(popup, "dimmer", dimButton);

            var panel = Image(content, "Panel", null, Color.white, true);
            panel.sprite = Kit("popup_panel");
            panel.type = UnityEngine.UI.Image.Type.Sliced;
            var p = panel.rectTransform;
            p.anchorMin = p.anchorMax = new Vector2(0.5f, 0.5f);
            p.sizeDelta = new Vector2(860f, 1290f);
            p.anchoredPosition = new Vector2(0f, -30f);

            // Заголовок «язычком» над панелью
            var tab = Image(p, "Header", null, Color.white);
            tab.sprite = Kit("header_tab");
            tab.type = UnityEngine.UI.Image.Type.Sliced;
            tab.rectTransform.anchorMin = tab.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tab.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tab.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            tab.rectTransform.sizeDelta = new Vector2(480f, 170f);
            var title = Text(tab.rectTransform, "Title", DisplayFont, 30, Color.white, TextAlignmentOptions.Center, "settings_title");
            title.enableAutoSizing = true;
            title.fontSizeMin = 40f;
            title.fontSizeMax = 72f;
            UiKit.Shadow(title, Hex("#0A1240", 0.75f), -0.8f);
            title.rectTransform.Fill();
            title.rectTransform.offsetMin = new Vector2(36f, 40f);
            title.rectTransform.offsetMax = new Vector2(-36f, -24f);

            var close = Image(p, "Close", null, Color.white, true);
            close.sprite = Kit("btn_close");
            close.preserveAspect = true;
            close.rectTransform.anchorMin = close.rectTransform.anchorMax = new Vector2(1f, 1f);
            close.rectTransform.anchoredPosition = new Vector2(-40f, -40f);
            close.rectTransform.sizeDelta = new Vector2(124f, 124f);
            Set(popup, "closeButton", UiKit.Button(close.gameObject));

            // Четыре квадратные кнопки в ряд: звук, музыка, вибрация, уведомления.
            var quad = Block(p, "Toggles", -190f, 290f);
            (string name, string key, string icon, string field)[] specs =
            {
                ("Sounds", "settings_sounds", "icon_sound", "sounds"),
                ("Music", "settings_music", "icon_music", "music"),
                ("Vibration", "settings_haptics", "icon_vibration", "vibration"),
                ("Notifications", "settings_notifications", "icon_bell", "notifications"),
            };
            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                float x = (i - 1.5f) * 190f;
                var holder = Node(spec.name, quad);
                Center(holder, x, 30f, 150f, 150f);
                var button = GameHudSetup.Item(holder, "Button", spec.icon, "#A4EC4E", "#3DAA22", "#1D6A10", out var face, out var glyph);
                var buttonRect = (RectTransform)button.transform.parent;
                buttonRect.anchorMin = Vector2.zero;
                buttonRect.anchorMax = Vector2.one;
                buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;
                var toggle = holder.gameObject.AddComponent<ToggleSwitch>();
                Set(toggle, "button", button);
                Set(toggle, "track", face.GetComponent<UiGradient>());
                Set(toggle, "icon", glyph);
                Set(toggle, "offTop", Hex("#B9C2D6"));
                Set(toggle, "offBottom", Hex("#6C7590"));
                Set(popup, spec.field, toggle);
                var label = Text(quad, spec.name + " Label", DisplayFont, 15, Color.white, TextAlignmentOptions.Center, spec.key);
                Fit(label, 22f);
                UiKit.Shadow(label, Hex("#0A1240", 0.7f));
                Center(label.rectTransform, x, -95f, 182f, 50f);
            }

            // Язык
            var language = Block(p, "Language", -510f, 150f);
            var languageLabel = Text(language, "Label", DisplayFont, 22, Color.white, TextAlignmentOptions.Left, "settings_language");
            Fit(languageLabel, 26f);
            UiKit.Shadow(languageLabel, Hex("#0A1240", 0.6f));
            // До левой кнопки: длинное «Language» ужимается, а не заезжает под «Русский».
            Left(languageLabel.rectTransform, 50f, 0f, 215f, 80f);
            var (ru, ruBack) = Pill(language, "Russian", "Русский", new Vector2(-30f - 220f - 18f, 0f));
            var (en, enBack) = Pill(language, "English", "English", new Vector2(-30f, 0f));
            Set(popup, "russian", ru);
            Set(popup, "english", en);
            Set(popup, "russianBackground", ruBack);
            Set(popup, "englishBackground", enBack);

            // Сохранить прогресс: Apple и Google
            var save = Block(p, "Account", -690f, 360f);
            var saveTitle = Text(save, "Title", DisplayFont, 20, Color.white, TextAlignmentOptions.Center, "settings_save_progress");
            Fit(saveTitle, 32f);
            UiKit.Shadow(saveTitle, Hex("#0A1240", 0.6f));
            Center(saveTitle.rectTransform, 0f, 130f, 700f, 56f);
            ImportIcon("icon_google");
            ImportIcon("icon_gamecenter");
            var apple = LoginButton(save, "Apple", "settings_gc_sign_in", Hex("#33333A"), Hex("#0D0D10"), Color.white, 35f, "icon_gamecenter");
            var google = LoginButton(save, "Google", "settings_pg_sign_in", Hex("#FFFFFF"), Hex("#DDE3EE"), Hex("#1F1F1F"), -90f, "icon_google");
            Set(popup, "appleButton", apple);
            Set(popup, "googleButton", google);
            Set(popup, "gameCenterIcon", Kit("icon_gamecenter"));
            Set(popup, "googleIcon", Kit("icon_google"));

            // Карточка аккаунта после входа: значок, имя, «прогресс сохранён» и «Выйти».
            var card = Rounded(save, "AccountCard", 26, Color.white, true);
            Gradient(card, Hex("#2A3F9E"), Hex("#16236A"));
            Border(card.transform, 26, Hex("#7FD8FF", 0.6f));
            Center(card.rectTransform, 0f, -27f, 700f, 200f);
            var iconBack = Rounded(card.transform, "IconBack", 50, Color.white);
            Left(iconBack.rectTransform, 30f, 0f, 120f, 120f);
            var accountIcon = Image(iconBack.rectTransform, "Icon", null, Color.white);
            accountIcon.sprite = Kit("icon_google");
            accountIcon.preserveAspect = true;
            accountIcon.rectTransform.Fill(5, 5, 5, 5);
            var accountName = Text(card.transform, "Name", DisplayFont, 20, Color.white, TextAlignmentOptions.Left);
            accountName.text = "Игрок";
            Fit(accountName, 30f);
            UiKit.Shadow(accountName, Hex("#0A1240", 0.6f));
            Left(accountName.rectTransform, 170f, 26f, 300f, 64f);
            var accountStatus = Text(card.transform, "Status", HeavyFont, 14, Hex("#8CF07A"), TextAlignmentOptions.Left, "settings_cloud_synced");
            Fit(accountStatus, 22f);
            accountStatus.textWrappingMode = TextWrappingModes.Normal;
            Left(accountStatus.rectTransform, 170f, -36f, 310f, 64f);
            var signOut = Rounded(card.transform, "SignOut", 22, Color.white, true);
            Gradient(signOut, Hex("#FF7A6B"), Hex("#D8322A"));
            Border(signOut.transform, 22, Hex("#FFFFFF", 0.4f));
            var signOutRect = signOut.rectTransform;
            signOutRect.anchorMin = signOutRect.anchorMax = new Vector2(1f, 0.5f);
            signOutRect.pivot = new Vector2(1f, 0.5f);
            signOutRect.anchoredPosition = new Vector2(-26f, 0f);
            signOutRect.sizeDelta = new Vector2(180f, 88f);
            var signOutLabel = Text(signOutRect, "Label", DisplayFont, 17, Color.white, TextAlignmentOptions.Center, "settings_sign_out");
            Fit(signOutLabel, 26f);
            UiKit.Shadow(signOutLabel, Hex("#5A0A06", 0.6f));
            signOutLabel.rectTransform.Fill(4, 2, 4, 3);
            card.gameObject.SetActive(false);
            Set(popup, "accountCard", card.gameObject);
            Set(popup, "accountIcon", accountIcon);
            Set(popup, "accountName", accountName);
            Set(popup, "accountStatus", accountStatus.GetComponent<LocalizedText>());
            Set(popup, "signOutButton", UiKit.Button(signOut.gameObject, signOutRect));

            // Политика конфиденциальности и версия игры (из настроек сборки, не руками) внизу панели.
            var privacy = Text(p, "Privacy", HeavyFont, 16, Hex("#9FD4FF"), TextAlignmentOptions.Center, "settings_privacy");
            Fit(privacy, 24f);
            privacy.fontStyle = FontStyles.Underline;
            privacy.raycastTarget = true;
            privacy.rectTransform.anchorMin = privacy.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            privacy.rectTransform.anchoredPosition = new Vector2(0f, -1112f);
            privacy.rectTransform.sizeDelta = new Vector2(620f, 64f);
            Set(popup, "privacyButton", UiKit.Button(privacy.gameObject));
            var version = Text(p, "Version", HeavyFont, 13, Hex("#7F93C9"), TextAlignmentOptions.Center, "settings_version");
            Fit(version, 20f);
            version.rectTransform.anchorMin = version.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            version.rectTransform.anchoredPosition = new Vector2(0f, -1170f);
            version.rectTransform.sizeDelta = new Vector2(500f, 48f);
            Set(popup, "versionLabel", version.GetComponent<LocalizedText>());
            var note = Text(p, "LoginNote", HeavyFont, 15, Hex("#FFE27A"), TextAlignmentOptions.Center, "settings_login_soon");
            Fit(note, 26f);
            note.rectTransform.anchorMin = note.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            note.rectTransform.anchoredPosition = new Vector2(0f, 1290f - 1062f);
            note.rectTransform.sizeDelta = new Vector2(760f, 60f);
            note.gameObject.SetActive(false);
            Set(popup, "loginNote", note.gameObject);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Settings] done");
        }

        // Тёмная скруглённая плашка во всю ширину панели, top — от верха панели.
        static RectTransform Block(RectTransform panel, string name, float top, float height)
        {
            var block = Rounded(panel, name, 24, Card);
            var rect = block.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(50f, top - height);
            rect.offsetMax = new Vector2(-50f, top);
            Border(block.transform, 24, Hex("#5C8BFF", 0.35f));
            return rect;
        }

        static ToggleSwitch Switch(RectTransform parent)
        {
            var root = Node("Switch", parent);
            root.anchorMin = root.anchorMax = new Vector2(1f, 0.5f);
            root.pivot = new Vector2(1f, 0.5f);
            root.anchoredPosition = new Vector2(-40f, 0f);
            root.sizeDelta = new Vector2(200f, 92f);
            var edge = Rounded(root, "Edge", 23, Hex("#F7C94A"), true);
            edge.rectTransform.Fill();
            var track = Rounded(edge.transform, "Track", 20, Color.white);
            track.rectTransform.Fill(2.4f, 2.4f, 2.4f, 2.4f);
            var gradient = Gradient(track, Hex("#9BFF4F"), Hex("#17A523"));
            var knob = Image(track.transform, "Knob", "circle", Color.white);
            Gradient(knob, Hex("#FFE27A"), Hex("#F0A51E"));
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            knob.rectTransform.sizeDelta = new Vector2(72f, 72f);
            var toggle = root.gameObject.AddComponent<ToggleSwitch>();
            Set(toggle, "button", UiKit.Button(edge.gameObject, root));
            Set(toggle, "track", gradient);
            Set(toggle, "knob", knob.rectTransform);
            Set(toggle, "travel", 50f);
            return toggle;
        }

        static (Button, UiGradient) Pill(RectTransform parent, string name, string text, Vector2 rightOffset)
        {
            var face = Rounded(parent, name, 20, Color.white, true);
            var gradient = Gradient(face, Hex("#35C7FF"), Hex("#0870E8"));
            var rect = face.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = rightOffset;
            rect.sizeDelta = new Vector2(220f, 92f);
            Border(face.transform, 20, Hex("#FFFFFF", 0.35f));
            var label = Text(rect, "Label", DisplayFont, 17, Color.white, TextAlignmentOptions.Center);
            label.text = text;
            Fit(label, 28f);
            UiKit.Shadow(label, Hex("#0A1240", 0.6f));
            label.rectTransform.Fill(8, 6, 8, 8);
            return (UiKit.Button(face.gameObject, rect), gradient);
        }

        static void ImportIcon(string name)
        {
            string path = $"{KitDir}/{name}.png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType == TextureImporterType.Sprite)
                return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        static Button LoginButton(RectTransform parent, string name, string key, Color top, Color bottom, Color ink, float y, string icon)
        {
            var face = Rounded(parent, name, 26, Color.white, true);
            Gradient(face, top, bottom);
            var rect = face.rectTransform;
            Center(rect, 0f, y, 680f, 104f);
            Border(face.transform, 26, Hex("#F7C94A"));
            var gloss = Rounded(face.transform, "Gloss", 22, White(0.16f));
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 1f);
            gloss.rectTransform.offsetMin = new Vector2(M(3), 0f);
            gloss.rectTransform.offsetMax = new Vector2(-M(3), -M(2.5f));
            var glyph = Image(rect, "Icon", null, Color.white);
            glyph.sprite = Kit(icon);
            glyph.preserveAspect = true;
            Left(glyph.rectTransform, 28f, 2f, 64f, 64f);
            var label = Text(rect, "Label", DisplayFont, 21, ink, TextAlignmentOptions.Center, key);
            Fit(label, 28f);
            label.rectTransform.Fill(42, 2, 8, 4);
            return UiKit.Button(face.gameObject, rect);
        }

        static void Fit(TMP_Text text, float min)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = min;
            text.fontSizeMax = Mathf.Max(min, text.fontSize);
            text.overflowMode = TextOverflowModes.Truncate;
        }

        static void Center(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }

        static void Left(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }
    }
}
