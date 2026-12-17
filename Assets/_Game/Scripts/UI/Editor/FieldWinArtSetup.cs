using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Игровое поле на фоне мастерской и праздничная победа: нарисованный фон, фиолетовая лента,
    // золотые и пустые звёзды, карточка награды. Окно наград пути — на той же карточке.
    public static class FieldWinArtSetup
    {
        const string Field = "Assets/_Game/Art/UI/Field/field_bg.png";
        const string Win = "Assets/_Game/Art/UI/Win/";
        const string GameScene = "Assets/_Game/Scenes/Game.unity";

        static Sprite WinSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Win + name + ".png");

        [MenuItem("BottleSort/UI/Field and Victory: Painted")]
        public static void Apply()
        {
            AsSprite(Field, Vector4.zero);
            AsSprite(Win + "win_bg.png", Vector4.zero);
            AsSprite(Win + "ribbon.png", Vector4.zero);
            AsSprite(Win + "star_on.png", Vector4.zero);
            AsSprite(Win + "star_off.png", Vector4.zero);
            AsSprite(Win + "card.png", new Vector4(70f, 70f, 70f, 70f));
            ApplyWin();
            ApplyRewardPopup();
            Debug.Log("[FieldWinArt] applied");
        }

        static void AsSprite(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        // Заказчик оставил на поле прежние фоны-темы: нарисованный фон убираем
        [MenuItem("BottleSort/UI/Field: Remove Painting")]
        public static void RemoveField()
        {
            var scene = SceneManager.GetSceneByPath(GameScene);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen)
                scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            try
            {
                foreach (var painting in Object.FindObjectsByType<Gameplay.FieldPainting>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (painting.gameObject.scene == scene)
                        Object.DestroyImmediate(painting.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (!wasOpen)
                    EditorSceneManager.CloseScene(scene, true);
            }
            Debug.Log("[FieldWinArt] field painting removed");
        }

        // Заказчик вернул на победе прежний фон с лучами: картинку убираем, лучи и свечение снова включаем
        [MenuItem("BottleSort/UI/Victory: Restore Background")]
        public static void RestoreWinBackground()
        {
            const string path = "Assets/_Game/Prefabs/UI/Screens/WinScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var content = root.transform.Find("Content");
                for (var backdrop = content.Find("Win Backdrop"); backdrop != null; backdrop = content.Find("Win Backdrop"))
                    Object.DestroyImmediate(backdrop.gameObject);
                var block = content.Find("Head/Block");
                foreach (string part in new[] { "Rays", "Glow" })
                    block.Find(part)?.gameObject.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[FieldWinArt] victory background restored");
        }

        // Карточка награды на победе: скруглённая тёмно-фиолетовая плашка с тонкой золотой рамкой, без камней по углам
        [MenuItem("BottleSort/UI/Victory: Soft Reward Card")]
        public static void SoftRewardCard()
        {
            const string path = "Assets/_Game/Prefabs/UI/Screens/WinScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var reward = root.transform.Find("Content/Head/Block/Reward");
                var image = reward.GetComponent<UnityEngine.UI.Image>();
                image.sprite = Sprite("rounded");
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 64f / M(22);
                image.color = Hex("#2A1260", 0.92f);
                var border = reward.Find("Border");
                if (border != null)
                {
                    border.gameObject.SetActive(true);
                    var line = border.GetComponent<UnityEngine.UI.Image>();
                    line.color = Hex("#FFC94A", 0.85f);
                    line.pixelsPerUnitMultiplier = 64f / M(22);
                }
                // Лента и звёзды были великоваты: делаем компактнее
                var block = root.transform.Find("Content/Head/Block");
                var ribbonBody = (RectTransform)block.Find("Ribbon/Body");
                ribbonBody.sizeDelta = new Vector2(700f, 284f);
                var ribbonLabel = (RectTransform)ribbonBody.Find("Label");
                ribbonLabel.offsetMin = new Vector2(120f, 98f);
                ribbonLabel.offsetMax = new Vector2(-120f, -56f);
                var stars = block.Find("Stars");
                stars.localScale = Vector3.one * 0.8f;

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void ApplyField()
        {
            var scene = SceneManager.GetSceneByPath(GameScene);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen)
                scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            try
            {
                Gameplay.BackgroundView background = null;
                foreach (var rootObject in scene.GetRootGameObjects())
                {
                    background = rootObject.GetComponentInChildren<Gameplay.BackgroundView>(true);
                    if (background != null)
                        break;
                }
                var old = background.transform.parent != null ? background.transform.parent.Find("Field Painting") : null;
                if (old == null)
                    foreach (var rootObject in scene.GetRootGameObjects())
                        if (rootObject.name == "Field Painting")
                            old = rootObject.transform;
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);

                var painting = new GameObject("Field Painting", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(painting, scene);
                painting.transform.SetParent(background.transform.parent, false);
                var renderer = painting.GetComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Field);
                renderer.sortingOrder = Gameplay.BackgroundView.SortingOrderBehindAll + 1;
                painting.AddComponent<Gameplay.FieldPainting>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (!wasOpen)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void ApplyWin()
        {
            const string path = "Assets/_Game/Prefabs/UI/Screens/WinScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var content = root.transform.Find("Content");
                var old = content.Find("Win Backdrop");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                var sprite = WinSprite("win_bg");
                var backdrop = Node("Win Backdrop", content);
                backdrop.SetAsFirstSibling();
                var image = Image(backdrop, "Art", null, Color.white);
                image.sprite = sprite;
                var size = new Vector2(sprite.rect.width, sprite.rect.height);
                image.rectTransform.sizeDelta = size;
                var cover = backdrop.gameObject.AddComponent<MenuLive>();
                Set(cover, "art", image.rectTransform);
                Set(cover, "artSize", size);

                var block = content.Find("Head/Block");
                // Лента: нарисованная вместо розовой, хвосты и тени у неё свои
                var ribbon = block.Find("Ribbon");
                foreach (string part in new[] { "TailLeft", "TailRight", "Body Shadow" })
                    ribbon.Find(part)?.gameObject.SetActive(false);
                var body = (RectTransform)ribbon.Find("Body");
                var bodyImage = body.GetComponent<UnityEngine.UI.Image>();
                bodyImage.sprite = WinSprite("ribbon");
                bodyImage.type = UnityEngine.UI.Image.Type.Simple;
                bodyImage.preserveAspect = true;
                bodyImage.color = Color.white;
                var bodyGradient = body.GetComponent<UiGradient>();
                if (bodyGradient != null)
                    bodyGradient.enabled = false;
                body.Find("Border")?.gameObject.SetActive(false);
                body.sizeDelta = new Vector2(860f, 348f);
                var label = (RectTransform)body.Find("Label");
                label.offsetMin = new Vector2(150f, 120f);
                label.offsetMax = new Vector2(-150f, -70f);

                var screen = root.GetComponent<WinScreen>();
                Set(screen, "starEarned", WinSprite("star_on"));
                Set(screen, "starEmpty", WinSprite("star_off"));
                foreach (var star in Stars(new SerializedObject(screen).FindProperty("stars")))
                {
                    star.sprite = WinSprite("star_on");
                    star.preserveAspect = true;
                    var starGradient = star.GetComponent<UiGradient>();
                    if (starGradient != null)
                        starGradient.enabled = false;
                }

                // Пространство и лучи старого экрана не нужны: на картинке свой салют
                foreach (string part in new[] { "Rays", "Glow" })
                    block.Find(part)?.gameObject.SetActive(false);

                CardPanel(block.Find("Reward"));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static System.Collections.Generic.IEnumerable<UnityEngine.UI.Image> Stars(SerializedProperty list)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.UI.Image image)
                    yield return image;
        }

        // Плашка награды на нарисованной карточке с золотой рамкой
        static void CardPanel(Transform panel)
        {
            if (panel == null)
                return;
            var image = panel.GetComponent<UnityEngine.UI.Image>();
            if (image == null)
                return;
            image.sprite = WinSprite("card");
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.2f;
            image.color = Color.white;
            var gradient = panel.GetComponent<UiGradient>();
            if (gradient != null)
                gradient.enabled = false;
            panel.Find("Border")?.gameObject.SetActive(false);
            panel.Find("Inset")?.gameObject.SetActive(false);
        }

        static void ApplyRewardPopup()
        {
            const string path = "Assets/_Game/Prefabs/UI/Screens/RewardPopup.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                CardPanel(root.transform.Find("Content/Panel"));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
