using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Колесо удачи на нарисованных деталях: диск с лампочками крутится вместе с призами, сверху указатель
    // и центр, снизу подставка, позади комната гадалки. Логика вращения не меняется.
    public static class WheelArtSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/WheelPopup.prefab";
        const string Art = "Assets/_Game/Art/UI/Wheel/";

        static Sprite WheelSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        [MenuItem("BottleSort/UI/Wheel: Painted Art")]
        public static void Apply()
        {
            foreach (string name in new[] { "wheel_bg", "wheel_disc", "wheel_pointer", "wheel_hub", "wheel_stand" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var content = root.transform.Find("Content");
                var stage = content.Find("Fit/Frame/Stage");
                var wheel = (RectTransform)stage.Find("Wheel");
                foreach (var old in new[] { (content, "Fortune Backdrop"), (stage, "Stand"), (wheel, "Hub"), (wheel.Find("Face"), "Disc"), (wheel.Find("Face"), "Lights") })
                {
                    // Повторные запуски могли оставить несколько копий — убираем все
                    for (var existing = old.Item1.Find(old.Item2); existing != null; existing = old.Item1.Find(old.Item2))
                        Object.DestroyImmediate(existing.gameObject);
                }

                // Фон комнаты на весь экран, за safe area тоже
                var bleed = Node("Fortune Backdrop", content);
                bleed.SetAsFirstSibling();
                bleed.anchorMin = Vector2.zero;
                bleed.anchorMax = Vector2.one;
                bleed.offsetMin = new Vector2(-300f, -300f);
                bleed.offsetMax = new Vector2(300f, 300f);
                var backdrop = Image(bleed, "Image", null, Color.white);
                backdrop.sprite = WheelSprite("wheel_bg");
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = backdrop.sprite.rect.width / backdrop.sprite.rect.height;

                var dimmer = stage.Find("Dimmer")?.GetComponent<Image>();
                if (dimmer != null)
                    dimmer.color = new Color(dimmer.color.r, dimmer.color.g, dimmer.color.b, 0.2f);

                foreach (string name in new[] { "Base", "Overlay", "Bulbs" })
                    wheel.Find(name)?.gameObject.SetActive(false);
                var face = wheel.Find("Face");
                face.Find("Sectors")?.gameObject.SetActive(false);
                var disc = Image(face, "Disc", null, Color.white);
                disc.sprite = WheelSprite("wheel_disc");
                disc.transform.SetAsFirstSibling();
                disc.rectTransform.anchorMin = disc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                disc.rectTransform.sizeDelta = new Vector2(900f, 900f);

                foreach (var amount in face.GetComponentsInChildren<TMP_Text>(true))
                {
                    amount.color = Color.white;
                    Outline(amount, Hex("#2A0E5C"), 0.3f);
                }

                // Иконки секторов — объёмные, как в остальной игре. Порядок как в WheelPopup.PrizeOfSector
                string[] icons = { "coins", "undo", "hint", "coins_bag", "bottle", "spin" };
                for (int i = 0; i < icons.Length; i++)
                {
                    var icon = face.Find($"Sector {i}/Icon")?.GetComponent<Image>();
                    if (icon == null)
                        continue;
                    icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Game/Art/UI/Icons3D/icon3d_{icons[i]}.png");
                    icon.color = Color.white;
                    icon.preserveAspect = true;
                    icon.rectTransform.sizeDelta = new Vector2(112f, 112f);
                    var gradient = icon.GetComponent<UiGradient>();
                    if (gradient != null)
                        gradient.enabled = false;
                }

                // Лампочки обода: свои огоньки поверх нарисованных, крутятся вместе с диском и бегают по кругу.
                // Точки сняты с картинки диска 570×570 (центр — середина), в колесе диск 900.
                Vector2[] lamps = { new Vector2(-247.9f, 25.1f), new Vector2(-209.7f, 131.4f), new Vector2(-116.7f, 215.6f), new Vector2(0.1f, 245.7f), new Vector2(117.5f, 215.5f), new Vector2(209.4f, 131.5f), new Vector2(246.7f, 24.8f), new Vector2(234.6f, -79.7f), new Vector2(183.8f, -164.6f), new Vector2(112.3f, -219.2f), new Vector2(-0.2f, -245.7f), new Vector2(-111.8f, -219.3f), new Vector2(-185.1f, -164.6f), new Vector2(-236.2f, -79.6f) };
                const float lampScale = 900f / 570f;
                var oldLights = face.Find("Lights");
                if (oldLights != null)
                    Object.DestroyImmediate(oldLights.gameObject);
                var lights = Node("Lights", face);
                lights.SetSiblingIndex(disc.transform.GetSiblingIndex() + 1);
                var cores = new System.Collections.Generic.List<Image>();
                var halos = new System.Collections.Generic.List<GameObject>();
                foreach (var lamp in lamps)
                {
                    var halo = Image(lights, "Glow", "glow", Hex("#FFD36A", 0.9f));
                    halo.rectTransform.anchoredPosition = lamp * lampScale;
                    halo.rectTransform.sizeDelta = new Vector2(96f, 96f);
                    var core = Image(lights, "Lamp", "circle", Hex("#FFF8D6"));
                    core.rectTransform.anchoredPosition = lamp * lampScale;
                    core.rectTransform.sizeDelta = new Vector2(34f, 34f);
                    cores.Add(core);
                    halos.Add(halo.gameObject);
                }
                var popup = root.GetComponent<WheelPopup>();
                Set(popup, "bulbs", cores);
                Set(popup, "bulbGlows", halos);

                var stand = Image(stage, "Stand", null, Color.white);
                stand.sprite = WheelSprite("wheel_stand");
                stand.preserveAspect = true;
                stand.rectTransform.anchorMin = stand.rectTransform.anchorMax = wheel.anchorMin;
                stand.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                stand.rectTransform.anchoredPosition = wheel.anchoredPosition + new Vector2(0f, -300f);
                stand.rectTransform.sizeDelta = new Vector2(720f, 720f * stand.sprite.rect.height / stand.sprite.rect.width);
                var spins = stage.Find("Spins") as RectTransform;
                if (spins != null && spins.anchoredPosition.y > wheel.anchoredPosition.y - 540f)
                    spins.anchoredPosition = new Vector2(spins.anchoredPosition.x, wheel.anchoredPosition.y - 565f);
                stand.transform.SetSiblingIndex(wheel.GetSiblingIndex());

                var pointer = (RectTransform)stage.Find("Pointer");
                // Старый указатель нарисован дочерними фигурами — прячем их, картинку ставим на сам узел
                for (int i = 0; i < pointer.childCount; i++)
                    pointer.GetChild(i).gameObject.SetActive(false);
                var pointerImage = pointer.GetComponent<Image>() ?? pointer.gameObject.AddComponent<Image>();
                pointerImage.enabled = true;
                pointerImage.raycastTarget = false;
                pointerImage.sprite = WheelSprite("wheel_pointer");
                pointerImage.color = Color.white;
                pointerImage.preserveAspect = true;
                var pointerGradient = pointer.GetComponent<UiGradient>();
                if (pointerGradient != null)
                    pointerGradient.enabled = false;
                // Стрелка качается на верхнем крае, как язычок: точка поворота наверху, остриё заходит на обод
                pointer.pivot = new Vector2(0.5f, 0.85f);
                pointer.sizeDelta = new Vector2(176f, 214f);
                pointer.anchoredPosition = wheel.anchoredPosition + new Vector2(0f, 335f + 214f * 0.85f);
                pointer.SetAsLastSibling();

                var rays = stage.Find("Rays")?.GetComponent<Image>();
                if (rays != null)
                    rays.color = Hex("#FFD27A", 0.18f);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[WheelArt] applied");
        }
    }
}
