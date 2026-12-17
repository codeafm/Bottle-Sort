using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Главная на новой картинке мастерской: старые эффекты (кран, аквариум, лампы, звёзды) выключаем,
    // вместо них MenuLive — пузырьки, пар и налив в пятую бутылку. Точки сняты по картинке 1080×2335.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.MenuLiveSetup.Apply
    public static class MenuLiveSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/MainMenuScreen.prefab";
        const string MenuArt = "Assets/_Game/Art/Menu/";

        static readonly Color[] Colors =
        {
            new Color(0.95f, 0.09f, 0.07f), new Color(1f, 0.73f, 0.02f), new Color(0.23f, 0.82f, 0.07f), new Color(0f, 0.44f, 0.99f)
        };

        // Пар и пузырьки без пересборки сцены: правильный спрайт пара и цвета бутылок
        public static void FixSteam()
        {
            AssetDatabase.ImportAsset(MenuArt + "steam_puff.png", ImportAssetOptions.ForceUpdate);
            AsSprite(MenuArt + "steam_puff.png");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var live = root.GetComponentInChildren<MenuLive>(true);
                var so = new SerializedObject(live);
                so.FindProperty("steamSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(MenuArt + "steam_puff.png");
                so.FindProperty("bubbleSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(MenuArt + "bubble.png");
                var bottles = so.FindProperty("bottles");
                for (int i = 0; i < bottles.arraySize && i < Colors.Length; i++)
                    bottles.GetArrayElementAtIndex(i).FindPropertyRelative("color").colorValue = Colors[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[MenuLive] steam sprite " + (so.FindProperty("steamSprite").objectReferenceValue != null ? "set" : "MISSING"));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("BottleSort/UI/Menu: Live Bottles")]
        public static void Apply()
        {
            AsSprite(MenuArt + "steam_puff.png");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var workshop = root.GetComponentInChildren<MenuWorkshop>(true);
                var so = new SerializedObject(workshop);
                var art = (RectTransform)so.FindProperty("art").objectReferenceValue;
                workshop.enabled = false;
                for (int i = art.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(art.GetChild(i).gameObject);
                var shade = workshop.transform.Find("Bottom Shade");
                if (shade != null)
                    shade.gameObject.SetActive(false);

                var live = workshop.GetComponent<MenuLive>();
                if (live == null)
                    live = workshop.gameObject.AddComponent<MenuLive>();

                var fill = Image(art, "Pour Fill", "rounded", Color.white);
                fill.type = UnityEngine.UI.Image.Type.Sliced;
                fill.pixelsPerUnitMultiplier = 0.45f;
                var surface = Image(art, "Pour Surface", "circle", Color.white);
                var ripples = new List<Image>();
                for (int i = 0; i < 3; i++)
                {
                    var ripple = Image(art, "Ripple " + (i + 1), null, Color.white);
                    ripple.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuArt + "water_ring.png");
                    ripples.Add(ripple);
                }
                var stream = Image(art, "Pour Stream", null, Color.white);
                stream.material = AssetDatabase.LoadAssetAtPath<Material>(MenuArt + "WaterStream.mat");

                Set(live, "art", art);
                Set(live, "artSize", new Vector2(1080f, 2335f));
                Set(live, "bubbleSprite", AssetDatabase.LoadAssetAtPath<Sprite>(MenuArt + "bubble.png"));
                Set(live, "steamSprite", AssetDatabase.LoadAssetAtPath<Sprite>(MenuArt + "steam_puff.png"));
                Set(live, "stream", stream);
                Set(live, "fill", fill);
                Set(live, "surface", surface);
                Set(live, "ripples", ripples);

                var liveSo = new SerializedObject(live);
                var bottles = liveSo.FindProperty("bottles");
                Rect[] liquids =
                {
                    new Rect(178f, 1283f, 119f, 245f), new Rect(335f, 1283f, 117f, 245f),
                    new Rect(490f, 1283f, 117f, 245f), new Rect(645f, 1283f, 118f, 245f)
                };
                bottles.arraySize = liquids.Length;
                for (int i = 0; i < liquids.Length; i++)
                {
                    var bottle = bottles.GetArrayElementAtIndex(i);
                    bottle.FindPropertyRelative("liquid").rectValue = liquids[i];
                    bottle.FindPropertyRelative("mouthY").floatValue = 1192f;
                    bottle.FindPropertyRelative("color").colorValue = Colors[i];
                }
                liveSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[MenuLive] applied");
        }

        // Заказчику анимированный налив не понравился: остаются только пузырьки и пар, струя нарисована на картинке
        public static void RemovePour()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var live = root.GetComponentInChildren<MenuLive>(true);
                var so = new SerializedObject(live);
                foreach (string field in new[] { "stream", "fill", "surface" })
                {
                    var target = so.FindProperty(field).objectReferenceValue as Component;
                    if (target != null)
                        Object.DestroyImmediate(target.gameObject);
                }
                var ripples = so.FindProperty("ripples");
                for (int i = 0; i < ripples.arraySize; i++)
                    if (ripples.GetArrayElementAtIndex(i).objectReferenceValue is Component ripple)
                        Object.DestroyImmediate(ripple.gameObject);
                so.Update();
                so.FindProperty("ripples").arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void AsSprite(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // Новые картинки в проекте по умолчанию импортируются набором спрайтов (Multiple) — тогда спрайт пустой
            if (importer == null || importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single)
                return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }
}
