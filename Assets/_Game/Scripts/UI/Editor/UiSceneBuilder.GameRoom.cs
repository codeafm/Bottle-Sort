using System.Collections.Generic;
using BottleSort.Services;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Вкладка бонуса превращается в игровую комнату: сверху лента недели, ниже на нарисованных столах четыре
    // мини-игры, по нажатию открывается окно игры. Все размеры здесь в единицах Canvas (1080 по ширине).
    // Из batchmode: -executeMethod BottleSort.UI.Editor.UiSceneBuilder.ApplyGameRoom
    public static partial class UiSceneBuilder
    {
        const string RoomArtDir = "Assets/_Game/Art/UI/Room";
        const string RoomKitDir = "Assets/_Game/Art/UI/Kit";
        static readonly Vector2 RoomArtSize = new Vector2(1080f, 2335f);

        static Sprite RoomSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{RoomArtDir}/{name}.png");
        static Sprite KitSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{RoomKitDir}/{name}.png");
        static Sprite Icon3D(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Game/Art/UI/Icons3D/icon3d_{name}.png");

        [MenuItem("BottleSort/UI/Game Room")]
        public static void ApplyGameRoom()
        {
            LoadFonts();
            ImportRoomArt();
            string path = "Assets/_Game/Prefabs/UI/Screens/CalendarPopup.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var content = (RectTransform)root.transform.Find("Content");
                foreach (string old in new[] { "Room", "MiniGame", "Scroll Roll", "Scroll Tab" })
                {
                    var existing = content.Find(old);
                    if (existing != null)
                        Object.DestroyImmediate(existing.gameObject);
                }
                var panel = (RectTransform)content.Find("Panel");
                WeeklyStrip(panel);
                BuildScroll(root.GetComponent<CalendarPopup>(), content, panel);
                var overlay = BuildMiniGameOverlay(content);
                BuildRoom(content, overlay);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[GameRoom] applied");
        }

        static void ImportRoomArt()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { RoomArtDir }))
            {
                string file = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                    && !importer.mipmapEnabled)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        // Неделя одной полосой из семи карточек, кнопка «Забрать» под ними
        static void WeeklyStrip(RectTransform panel)
        {
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
            panel.anchoredPosition = new Vector2(0f, -70f);
            panel.sizeDelta = new Vector2(1010f, 500f);

            var ribbon = (RectTransform)panel.Find("Ribbon");
            ribbon.anchoredPosition = new Vector2(0f, -8f);
            ribbon.sizeDelta = new Vector2(640f, 136f);
            var subtitle = (RectTransform)panel.Find("Text");
            subtitle.anchorMin = new Vector2(0f, 1f);
            subtitle.anchorMax = new Vector2(1f, 1f);
            subtitle.pivot = new Vector2(0.5f, 1f);
            subtitle.offsetMin = new Vector2(40f, -150f);
            subtitle.offsetMax = new Vector2(-40f, -100f);
            subtitle.GetComponent<TMP_Text>().fontSize = 34f;

            const float w = 124f, h = 176f;
            for (int day = 1; day <= 7; day++)
            {
                var tile = (RectTransform)panel.Find("Day " + day);
                var glow = (RectTransform)panel.Find("Glow " + (day - 1));
                var position = new Vector2((day - 4) * 134f, -250f);
                tile.anchorMin = tile.anchorMax = new Vector2(0.5f, 1f);
                tile.pivot = new Vector2(0.5f, 0.5f);
                tile.anchoredPosition = position;
                tile.sizeDelta = new Vector2(w, h);
                tile.GetComponent<Image>().pixelsPerUnitMultiplier = 2.4f;
                if (glow != null)
                {
                    glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 1f);
                    glow.anchoredPosition = position;
                    glow.sizeDelta = new Vector2(w, h) * 1.5f;
                }
                var rays = tile.Find("Rays");
                if (rays != null)
                    rays.gameObject.SetActive(false);
                if (day == 7)
                    tile.GetComponent<Image>().sprite = KitSprite("card_gold");
                Pin((RectTransform)tile.Find("Label"), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(w - 12f, 36f));
                Pin((RectTransform)tile.Find("Coin"), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(78f, 78f));
                Pin((RectTransform)tile.Find("Amount"), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(w - 12f, 38f));
                foreach (string text in new[] { "Label", "Amount" })
                {
                    var label = tile.Find(text).GetComponent<TMP_Text>();
                    label.fontSizeMax = text == "Label" ? 26f : 30f;
                    label.fontSizeMin = 14f;
                }
                var check = (RectTransform)tile.Find("Check");
                check.sizeDelta = new Vector2(52f, 52f);
                check.anchoredPosition = new Vector2(10f, 10f);
            }

            var claim = (RectTransform)panel.Find("Claim");
            claim.anchorMin = new Vector2(0f, 0f);
            claim.anchorMax = new Vector2(1f, 0f);
            claim.pivot = new Vector2(0.5f, 0f);
            claim.offsetMin = new Vector2(200f, 34f);
            claim.offsetMax = new Vector2(-200f, 34f + 112f);
            var secondary = panel.Find("SecondaryButton") as RectTransform;
            if (secondary != null)
            {
                secondary.anchorMin = new Vector2(0f, 0f);
                secondary.anchorMax = new Vector2(1f, 0f);
                secondary.pivot = new Vector2(0.5f, 0f);
                secondary.offsetMin = new Vector2(200f, 34f);
                secondary.offsetMax = new Vector2(-200f, 34f + 112f);
            }
        }

        static void Pin(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Gold(TMP_Text text, string top = "#FFF6C8", string bottom = "#FFC03A")
        {
            text.color = Color.white;
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(Hex(top), Hex(top), Hex(bottom), Hex(bottom));
        }

        // Валик свитка: нарисованный свёрнутый пергамент, середина тянется по ширине, ручки по краям нет
        static RectTransform ScrollRoll(Transform parent, string name, float length)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{RoomArtDir}/scroll_roll.png");
            var border = new Vector4(180f, 0f, 180f, 0f);
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            var roll = Image(parent, name, null, Color.white);
            roll.sprite = RoomSprite("scroll_roll");
            roll.type = UnityEngine.UI.Image.Type.Sliced;
            roll.pixelsPerUnitMultiplier = 2f;
            roll.rectTransform.anchorMin = roll.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            roll.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            roll.rectTransform.sizeDelta = new Vector2(length, 101f);
            return roll.rectTransform;
        }

        static void BuildScroll(CalendarPopup screen, RectTransform content, RectTransform panel)
        {
            var group = panel.GetComponent<CanvasGroup>();
            if (group == null)
                group = panel.gameObject.AddComponent<CanvasGroup>();
            var scroll = content.GetComponent<WeeklyScroll>();
            if (scroll == null)
                scroll = content.gameObject.AddComponent<WeeklyScroll>();

            var roll = ScrollRoll(content, "Scroll Roll", panel.sizeDelta.x);
            roll.anchoredPosition = panel.anchoredPosition;
            roll.gameObject.SetActive(false);

            var tab = Node("Scroll Tab", content);
            tab.anchorMin = tab.anchorMax = new Vector2(0.5f, 1f);
            tab.SetSiblingIndex(roll.GetSiblingIndex());
            tab.pivot = new Vector2(0.5f, 0.5f);
            // Под полкой по центру, на гирлянде: там свиток хорошо виден
            tab.anchoredPosition = new Vector2(20f, -225f);
            tab.sizeDelta = new Vector2(250f, 114f);
            var hit = tab.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var halo = Image(tab, "Glow", "glow", Hex("#C98BFF", 0.85f));
            Pin(halo.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 240f));
            Motion(halo.gameObject, IdleMotion.Kind.Pulse, 1.8f, 0.08f);
            var scrollImage = Image(tab, "Scroll", null, Color.white);
            scrollImage.sprite = RoomSprite("scroll_tab");
            scrollImage.preserveAspect = true;
            scrollImage.rectTransform.anchorMin = Vector2.zero;
            scrollImage.rectTransform.anchorMax = Vector2.one;
            scrollImage.rectTransform.offsetMin = scrollImage.rectTransform.offsetMax = Vector2.zero;
            Motion(tab.gameObject, IdleMotion.Kind.Float, 2.4f, 5f);
            var tabButton = Button(hit.gameObject);
            tab.gameObject.SetActive(false);

            Set(scroll, "panel", panel);
            Set(scroll, "panelGroup", group);
            Set(scroll, "roll", roll);
            Set(scroll, "tab", tabButton);
            var so = new SerializedObject(scroll);
            so.FindProperty("sparks").FindPropertyRelative("star").objectReferenceValue = Sprite("star_big");
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(screen, "scroll", scroll);
        }

        // Точка картинки комнаты (пиксели 1080×2335, y сверху) в якорь внутри неё: столы едут вместе с фоном
        static Vector2 RoomAnchor(float x, float y) => new Vector2(x / RoomArtSize.x, 1f - y / RoomArtSize.y);

        static void BuildRoom(RectTransform content, MiniGameOverlay overlay)
        {
            var room = Node("Room", content);
            room.SetAsFirstSibling();
            var art = Image(room, "Art", null, Color.white);
            art.sprite = RoomSprite("room_bg");
            art.rectTransform.sizeDelta = RoomArtSize;
            var live = room.gameObject.AddComponent<MenuLive>();
            Set(live, "art", art.rectTransform);
            Set(live, "artSize", RoomArtSize);

            // Центры столешниц на картинке
            var tables = new[]
            {
                (MiniGame.Cups, new Vector2(266f, 1336f)), (MiniGame.Chests, new Vector2(817f, 1336f)),
                (MiniGame.Drop, new Vector2(263f, 1690f)), (MiniGame.Pairs, new Vector2(820f, 1690f))
            };
            var stations = new List<GameRoom.Station>();
            foreach (var (game, top) in tables)
                stations.Add(Station(art.rectTransform, game, top));

            BuildKitten(art.rectTransform);

            var gameRoom = room.gameObject.AddComponent<GameRoom>();
            var so = new SerializedObject(gameRoom);
            var list = so.FindProperty("stations");
            list.arraySize = stations.Count;
            for (int i = 0; i < stations.Count; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("game").enumValueIndex = (int)stations[i].game;
                item.FindPropertyRelative("button").objectReferenceValue = stations[i].button;
                item.FindPropertyRelative("price").objectReferenceValue = stations[i].price;
            }
            so.FindProperty("overlay").objectReferenceValue = overlay;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Котёнок сидит на полу между рядами столов: перед верхними, за нижними
        static void BuildKitten(RectTransform art)
        {
            const float height = 390f;
            var kittenSprite = RoomSprite("kitten");
            float width = height * kittenSprite.rect.width / kittenSprite.rect.height;
            var kitten = Node("Kitten", art);
            kitten.SetSiblingIndex(art.Find("Station Drop").GetSiblingIndex());
            kitten.anchorMin = kitten.anchorMax = RoomAnchor(540f, 1615f);
            kitten.pivot = new Vector2(0.5f, 0f);
            kitten.anchoredPosition = Vector2.zero;
            kitten.sizeDelta = new Vector2(width, height);

            var shadow = Image(kitten, "Shadow", "shadow", Hex("#1A0838", 0.5f));
            Pin(shadow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(width * 1.05f, 38f));
            var tail = Image(kitten, "Tail", null, Color.white);
            tail.sprite = RoomSprite("kitten_tail");
            tail.preserveAspect = true;
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tail.rectTransform.pivot = new Vector2(0.3f, 0.06f);
            tail.rectTransform.anchoredPosition = new Vector2(width * 0.28f, 22f);
            tail.rectTransform.sizeDelta = new Vector2(195f * tail.sprite.rect.width / tail.sprite.rect.height, 195f);
            var body = Image(kitten, "Body", null, Color.white);
            body.sprite = kittenSprite;
            body.rectTransform.anchorMin = Vector2.zero;
            body.rectTransform.anchorMax = Vector2.one;
            body.rectTransform.pivot = new Vector2(0.5f, 0f);
            body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;
            // Кончик палочки на картинке: 9 % слева, 40 % сверху
            var tip = Node("Wand Tip", kitten);
            tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0f);
            tip.anchoredPosition = new Vector2((0.09f - 0.5f) * width, 0.6f * height);
            var tipGlow = Image(kitten, "Wand Glow", "glow", Hex("#FF73E6", 0.7f));
            tipGlow.rectTransform.anchorMin = tipGlow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tipGlow.rectTransform.anchoredPosition = tip.anchoredPosition;
            tipGlow.rectTransform.sizeDelta = new Vector2(130f, 130f);
            var tipHalo = Image(kitten, "Wand Halo", null, Color.white);
            tipHalo.sprite = RoomSprite("kitten_spark");
            tipHalo.rectTransform.anchorMin = tipHalo.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tipHalo.rectTransform.anchoredPosition = tip.anchoredPosition;
            tipHalo.rectTransform.sizeDelta = new Vector2(60f, 60f);
            var button = Button(kitten.gameObject);

            var live = kitten.gameObject.AddComponent<RoomKitten>();
            Set(live, "tipGlow", tipGlow);
            Set(live, "tipHalo", tipHalo);
            Set(live, "body", body);
            Set(live, "eyesOpen", kittenSprite);
            Set(live, "eyesClosed", RoomSprite("kitten_blink"));
            Set(live, "tail", tail.rectTransform);
            Set(live, "wandTip", tip);
            Set(live, "spark", RoomSprite("kitten_spark"));
            Set(live, "button", button);
        }

        static GameRoom.Station Station(RectTransform art, MiniGame game, Vector2 tableTop)
        {
            var station = Node("Station " + game, art);
            station.anchorMin = station.anchorMax = RoomAnchor(tableTop.x, tableTop.y);
            station.pivot = new Vector2(0.5f, 0.5f);
            station.anchoredPosition = Vector2.zero;
            station.sizeDelta = Vector2.zero;

            var hit = Image(station, "Hit", null, Color.clear, true);
            Pin(hit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(460f, 440f));
            var button = Button(hit.gameObject);

            var props = Node("Props", station);
            Pin(props, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var demo = props.gameObject.AddComponent<StationDemo>();
            var pieces = new List<RectTransform>();
            Image glow = null;
            RectTransform demoDrop = null, demoPrize = null;
            Sprite closed = null, open = null;
            switch (game)
            {
                case MiniGame.Cups:
                    glow = Prop(props, "Glow", new Vector2(0f, -20f), 150f, Sprite("glow"));
                    glow.color = new Color(1f, 0.4f, 0.85f, 0.7f);
                    demoDrop = Prop(props, "room_drop", new Vector2(0f, 2f), 52f).rectTransform;
                    for (int i = -1; i <= 1; i++)
                        pieces.Add(Prop(props, "room_cup", new Vector2(i * 112f, 0f), 130f).rectTransform);
                    break;
                case MiniGame.Chests:
                    glow = Prop(props, "Glow", new Vector2(0f, -80f), 330f, Sprite("glow"));
                    glow.color = new Color(1f, 0.82f, 0.35f, 0.8f);
                    pieces.Add(Prop(props, "room_chest", new Vector2(-118f, 8f), 112f).rectTransform);
                    pieces.Add(Prop(props, "room_chest", new Vector2(0f, -6f), 124f).rectTransform);
                    pieces.Add(Prop(props, "room_chest", new Vector2(118f, 8f), 112f).rectTransform);
                    pieces[1].SetAsLastSibling();
                    var gem = Prop(props, "Prize", Vector2.zero, 80f, Icon3D("hint"));
                    gem.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    demoPrize = gem.rectTransform;
                    gem.gameObject.SetActive(false);
                    closed = RoomSprite("room_chest");
                    open = RoomSprite("room_chest_open");
                    break;
                case MiniGame.Drop:
                    Prop(props, "room_drop_board", new Vector2(0f, -36f), 186f);
                    glow = Prop(props, "Glow", new Vector2(0f, 60f), 90f, Sprite("glow"));
                    glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    var falling = Prop(props, "room_drop", new Vector2(0f, 104f), 30f);
                    falling.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    demoDrop = falling.rectTransform;
                    break;
                default:
                    for (int i = 0; i < 6; i++)
                    {
                        var card = Prop(props, "room_card_back", new Vector2((i % 3 - 1) * 92f, i < 3 ? 22f : -26f), 88f);
                        card.rectTransform.localScale = new Vector3(1f, 0.58f, 1f);
                        var face = Image(card.transform, "Face", null, Color.white);
                        face.sprite = Icon3D("bottle");
                        face.preserveAspect = true;
                        Pin(face.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 64f));
                        face.gameObject.SetActive(false);
                        pieces.Add(card.rectTransform);
                    }
                    closed = RoomSprite("room_card_back");
                    open = RoomSprite("room_card_front");
                    break;
            }
            Set(demo, "game", game);
            Set(demo, "pieces", pieces);
            Set(demo, "drop", demoDrop);
            Set(demo, "glow", glow);
            Set(demo, "prize", demoPrize);
            Set(demo, "closedSprite", closed);
            Set(demo, "openSprite", open);
            Set(demo, "offset", (int)game * 0.9f);
            Motion(props.gameObject, IdleMotion.Kind.Pulse, 2.6f, 0.025f, (int)game * 0.6f);

            // Табличка перед столом: монета слева, справа название игры и цена
            var plate = Image(station, "Price", null, Color.white);
            plate.sprite = RoomSprite("room_price");
            plate.preserveAspect = true;
            Pin(plate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(206f, 100f));
            var name = Text(plate.transform, "Name", DisplayFont, 1f, Hex("#FFE9B8"), TextAlignmentOptions.Center,
                "room_game_" + game.ToString().ToLowerInvariant());
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 24f;
            name.rectTransform.anchorMin = new Vector2(0.33f, 0.5f);
            name.rectTransform.anchorMax = new Vector2(0.95f, 0.88f);
            name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
            Outline(name, Hex("#4A2408"), 0.25f);
            Gold(name, "#FFF8DC", "#FFD36A");
            var price = Text(plate.transform, "Amount", DisplayFont, 1f, Color.white, TextAlignmentOptions.Center);
            price.fontSize = 32f;
            price.text = MiniGames.Price(game).ToString();
            price.rectTransform.anchorMin = new Vector2(0.33f, 0.1f);
            price.rectTransform.anchorMax = new Vector2(0.95f, 0.55f);
            price.rectTransform.offsetMin = price.rectTransform.offsetMax = Vector2.zero;
            Outline(price, Hex("#4A2408"), 0.25f);
            Gold(price, "#FFFFFF", "#FFE27A");

            return new GameRoom.Station { game = game, button = button, price = price };
        }

        static Image Prop(Transform parent, string sprite, Vector2 bottomCenter, float height, Sprite custom = null)
        {
            var image = Image(parent, sprite, null, Color.white);
            image.sprite = custom != null ? custom : RoomSprite(sprite);
            image.preserveAspect = true;
            float aspect = image.sprite.rect.width / image.sprite.rect.height;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.pivot = new Vector2(0.5f, 0f);
            image.rectTransform.anchoredPosition = bottomCenter;
            image.rectTransform.sizeDelta = new Vector2(height * aspect, height);
            return image;
        }

        static MiniGameOverlay BuildMiniGameOverlay(RectTransform content)
        {
            var root = Node("MiniGame", content);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var group = Group(root.gameObject);
            var overlay = root.gameObject.AddComponent<MiniGameOverlay>();

            var dimmer = Dimmer(root);
            dimmer.GetComponent<Image>().color = Hex("#12062E", 0.72f);

            var panel = Image(root, "Panel", null, Color.clear, true);
            panel.rectTransform.anchorMin = Vector2.zero;
            panel.rectTransform.anchorMax = Vector2.one;
            panel.rectTransform.offsetMin = panel.rectTransform.offsetMax = Vector2.zero;

            // Фон комнаты игры выходит за safe area и накрывает весь экран
            var bleed = Node("Bleed", panel.transform);
            bleed.anchorMin = Vector2.zero;
            bleed.anchorMax = Vector2.one;
            bleed.offsetMin = new Vector2(-300f, -300f);
            bleed.offsetMax = new Vector2(300f, 300f);
            var backdrop = Image(bleed, "Backdrop", null, Color.white);
            backdrop.sprite = RoomSprite("window_cups");
            var backdropFit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            backdropFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backdropFit.aspectRatio = 1024f / 1536f;
            var shade = Image(backdrop.transform, "Shade", null, Hex("#12062E", 0.25f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            var motes = Node("Magic", panel.transform);
            motes.anchorMin = Vector2.zero;
            motes.anchorMax = Vector2.one;
            motes.offsetMin = motes.offsetMax = Vector2.zero;
            var magicMotes = motes.gameObject.AddComponent<MagicMotes>();
            Set(magicMotes, "sprite", Sprite("star_big"));

            var ribbon = Image(panel.transform, "Ribbon", null, Color.white);
            ribbon.sprite = KitSprite("ribbon");
            ribbon.type = UnityEngine.UI.Image.Type.Sliced;
            Pin(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(640f, 140f));
            var title = Text(ribbon.transform, "Title", DisplayFont, 1f, Color.white, TextAlignmentOptions.Center, "room_game_cups");
            title.enableAutoSizing = true;
            title.fontSizeMin = 36f;
            title.fontSizeMax = 64f;
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.offsetMin = new Vector2(90f, 50f);
            title.rectTransform.offsetMax = new Vector2(-90f, -18f);
            UiKit.Shadow(title, Hex("#0A1240", 0.75f), -0.8f);

            var close = Image(panel.transform, "Close", null, Color.white, true);
            close.sprite = KitSprite("btn_close");
            close.preserveAspect = true;
            Pin(close.rectTransform, new Vector2(1f, 1f), new Vector2(-75f, -235f), new Vector2(104f, 104f));
            var closeButton = Button(close.gameObject);

            var coins = Image(panel.transform, "Coins", null, Color.white);
            coins.sprite = KitSprite("pill");
            coins.type = UnityEngine.UI.Image.Type.Sliced;
            Pin(coins.rectTransform, new Vector2(0f, 1f), new Vector2(160f, -235f), new Vector2(250f, 84f));
            var coin = Image(coins.transform, "Coin", null, Color.white);
            coin.sprite = KitSprite("coin");
            coin.preserveAspect = true;
            Pin(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(76f, 76f));
            var coinsLabel = Text(coins.transform, "Amount", DisplayFont, 1f, Hex("#5B3417"), TextAlignmentOptions.Center);
            coinsLabel.fontSize = 38f;
            coinsLabel.text = "0";
            coinsLabel.rectTransform.anchorMin = new Vector2(0.3f, 0f);
            coinsLabel.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            coinsLabel.rectTransform.offsetMin = coinsLabel.rectTransform.offsetMax = Vector2.zero;

            var rule = Text(panel.transform, "Rule", HeavyFont, 1f, Hex("#E6DAFF"), TextAlignmentOptions.Center, "room_rule_cups");
            rule.fontSize = 40f;
            rule.color = Color.white;
            Outline(rule, Hex("#2A1060"), 0.2f);
            rule.textWrappingMode = TextWrappingModes.Normal;
            Pin(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(900f, 90f));

            var area = Node("Board", backdrop.transform);
            Pin(area, new Vector2(0.5f, 0.4f), Vector2.zero, new Vector2(900f, 820f));
            var aura = Image(area, "Aura", "glow", Hex("#FFD36A", 0.35f));
            Pin(aura.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 1000f));
            var boards = new List<MiniGameBoard>
            {
                BoardNode<CupsBoard>(area), BoardNode<ChestsBoard>(area), BoardNode<DropBoard>(area), BoardNode<PairsBoard>(area)
            };

            var result = Text(panel.transform, "Result", DisplayFont, 1f, Hex("#FFD957"), TextAlignmentOptions.Center);
            result.fontSize = 56f;
            Pin(result.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 590f), new Vector2(860f, 80f));
            Outline(result, Hex("#5A2A00"), 0.22f);
            Gold(result);
            var prizeSlot = Node("PrizeSlot", panel.transform);
            Pin(prizeSlot, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(600f, 120f));

            var play = Image(panel.transform, "Play", null, Color.white, true);
            play.sprite = KitSprite("btn_green");
            play.type = UnityEngine.UI.Image.Type.Sliced;
            Pin(play.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 320f), new Vector2(600f, 150f));
            var playButton = Button(play.gameObject);
            var playLabel = Text(play.transform, "Label", DisplayFont, 1f, Color.white, TextAlignmentOptions.Center);
            playLabel.fontSize = 56f;
            playLabel.text = "Играть · 50";
            playLabel.rectTransform.anchorMin = Vector2.zero;
            playLabel.rectTransform.anchorMax = Vector2.one;
            playLabel.rectTransform.offsetMin = new Vector2(20f, 16f);
            playLabel.rectTransform.offsetMax = new Vector2(-20f, -8f);
            Outline(playLabel, Hex("#0E6B17"), 0.22f);

            var toast = BuildToast(root, 150);
            toast.transform.SetAsLastSibling();

            var so = new SerializedObject(overlay);
            var artProp = so.FindProperty("art");
            void SetArt(string field, Object value) => artProp.FindPropertyRelative(field).objectReferenceValue = value;
            SetArt("cup", RoomSprite("room_cup"));
            SetArt("drop", RoomSprite("room_drop"));
            SetArt("chest", RoomSprite("room_chest"));
            SetArt("chestOpen", RoomSprite("room_chest_open"));
            SetArt("cardBack", RoomSprite("room_card_back"));
            SetArt("cardFront", RoomSprite("room_card_front"));
            SetArt("peg", RoomSprite("room_peg"));
            SetArt("board", RoomSprite("window_drop_board"));
            SetArt("glow", Sprite("glow"));
            SetArt("rays", Sprite("rays"));
            SetArt("star", Sprite("star_big"));
            SetArt("shadow", Sprite("shadow"));
            SetArt("undo", Icon3D("undo"));
            SetArt("hint", Icon3D("hint"));
            SetArt("bottle", Icon3D("bottle"));
            SetArt("spin", Icon3D("spin"));
            SetArt("font", DisplayFont);
            so.ApplyModifiedPropertiesWithoutUndo();

            Set(overlay, "group", group);
            Set(overlay, "panel", panel.rectTransform);
            Set(overlay, "title", title.GetComponent<LocalizedText>());
            Set(overlay, "rule", rule.GetComponent<LocalizedText>());
            Set(overlay, "result", result);
            Set(overlay, "prizeSlot", prizeSlot);
            Set(overlay, "playButton", playButton);
            Set(overlay, "playLabel", playLabel);
            Set(overlay, "coinsLabel", coinsLabel);
            Set(overlay, "closeButton", closeButton);
            Set(overlay, "toast", toast);
            Set(overlay, "boards", boards);
            Set(overlay, "backdrop", backdrop);
            Set(overlay, "backdropFit", backdropFit);
            Set(overlay, "boardArea", area);
            Set(overlay, "motes", magicMotes);
            Set(overlay, "aura", aura);
            var overlaySo = new SerializedObject(overlay);
            string[] windows = { "window_cups", "window_chests", "window_chests", "window_pairs" };
            var backgrounds = overlaySo.FindProperty("backgrounds");
            backgrounds.arraySize = windows.Length;
            for (int i = 0; i < windows.Length; i++)
                backgrounds.GetArrayElementAtIndex(i).objectReferenceValue = RoomSprite(windows[i]);
            // Где поле на картинке: кубки на столе, сундуки перед стеной, доска по центру, карты на скатерти
            Vector2[] anchors = { new Vector2(0.5f, 0.37f), new Vector2(0.5f, 0.47f), new Vector2(0.5f, 0.53f), new Vector2(0.5f, 0.55f) };
            Color[] magic = { Hex("#FF8AE6"), Hex("#FFD36A"), Hex("#C79BFF"), Hex("#8FD8FF") };
            var anchorList = overlaySo.FindProperty("boardAnchors");
            var magicList = overlaySo.FindProperty("magic");
            anchorList.arraySize = magicList.arraySize = anchors.Length;
            for (int i = 0; i < anchors.Length; i++)
            {
                anchorList.GetArrayElementAtIndex(i).vector2Value = anchors[i];
                magicList.GetArrayElementAtIndex(i).colorValue = magic[i];
            }
            overlaySo.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return overlay;
        }

        static T BoardNode<T>(Transform area) where T : MiniGameBoard
        {
            var node = Node(typeof(T).Name, area);
            node.anchorMin = node.anchorMax = node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(900f, 820f);
            return node.gameObject.AddComponent<T>();
        }
    }
}
