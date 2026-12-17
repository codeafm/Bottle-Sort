using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI.Editor
{
    // Спокойный интерфейс по просьбе заказчика: без бегущих бликов, отблесков, ореолов и лучей.
    // Картинки бликов выключаем (Image.enabled), а не удаляем объекты: на них могут ссылаться экраны.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.CalmUiSetup.Apply
    public static class CalmUiSetup
    {
        static readonly string[] ShineSprites =
        {
            "Assets/_Game/Art/UI/shine.png",
            "Assets/_Game/Art/Menu/gloss_band.png",
            "Assets/_Game/Art/UI/glow.png",
            "Assets/_Game/Art/UI/rays.png"
        };

        static readonly string[] Scenes =
        {
            "Assets/_Game/Scenes/Splash.unity", "Assets/_Game/Scenes/Menu.unity", "Assets/_Game/Scenes/Game.unity"
        };

        [MenuItem("BottleSort/UI/Calm UI (no shine or glow)")]
        public static void Apply()
        {
            var shine = new HashSet<Texture>();
            foreach (string path in ShineSprites)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null)
                    shine.Add(texture);
            }

            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int count = Calm(root, shine);
                if (count > 0)
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                changed += count;
            }

            foreach (string path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int count = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    count += Calm(root, shine);
                    foreach (var backdrop in root.GetComponentsInChildren<ThemeBackdrop>(true))
                        count += AddPattern(backdrop);
                }
                if (count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                changed += count;
            }
            Debug.Log($"[CalmUi] switched off {changed} shine and glow images");
        }

        // Узор был импортирован набором спрайтов (Multiple), и Image получили пустой спрайт — белый фон.
        public static void FixPatternSprites()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(PatternPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PatternPath);

            foreach (string path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var backdrop in root.GetComponentsInChildren<ThemeBackdrop>(true))
                    {
                        var image = (Image)new SerializedObject(backdrop).FindProperty("pattern").objectReferenceValue;
                        if (image != null)
                            image.sprite = sprite;
                    }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            const string map = "Assets/_Game/Prefabs/UI/Screens/LevelMapScreen.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(map);
            foreach (var image in prefab.GetComponentsInChildren<Image>(true))
                if (image.name == "Pattern")
                    image.sprite = sprite;
            PrefabUtility.SaveAsPrefabAsset(prefab, map);
            PrefabUtility.UnloadPrefabContents(prefab);
            Debug.Log("[CalmUi] pattern sprite " + (sprite != null ? "set" : "MISSING"));
        }

        public static void PatternOverMenu()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Menu.unity", OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var backdrop in root.GetComponentsInChildren<ThemeBackdrop>(true))
                {
                    var so = new SerializedObject(backdrop);
                    so.FindProperty("patternOverWorld").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static int AddPattern(ThemeBackdrop backdrop)
        {
            var so = new SerializedObject(backdrop);
            var field = so.FindProperty("pattern");
            if (field.objectReferenceValue != null)
                return 0;
            var gradient = (RawImage)so.FindProperty("gradient").objectReferenceValue;
            var importer = (TextureImporter)AssetImporter.GetAtPath(PatternPath);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            var go = new GameObject("Pattern", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            go.layer = gradient.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(gradient.transform.parent, false);
            rect.SetSiblingIndex(gradient.transform.GetSiblingIndex() + 1);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PatternPath);
            image.raycastTarget = false;
            var fitter = go.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1080f / 2340f;
            field.objectReferenceValue = image;
            so.ApplyModifiedPropertiesWithoutUndo();
            return 1;
        }

        const string PatternPath = "Assets/_Game/Art/UI/ui_pattern.png";

        static int Calm(GameObject root, HashSet<Texture> shine)
        {
            int count = 0;
            foreach (var motion in root.GetComponentsInChildren<IdleMotion>(true))
            {
                var so = new SerializedObject(motion);
                if (so.FindProperty("kind").enumValueIndex != (int)IdleMotion.Kind.Sweep)
                    continue;
                motion.enabled = false;
                foreach (var image in motion.GetComponentsInChildren<Image>(true))
                    image.enabled = false;
                count++;
            }
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (!image.enabled || image.sprite == null || !shine.Contains(image.sprite.texture))
                    continue;
                image.enabled = false;
                count++;
            }
            return count;
        }
    }
}
