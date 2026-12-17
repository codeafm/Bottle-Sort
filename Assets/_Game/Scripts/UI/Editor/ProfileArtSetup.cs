using UnityEditor;
using UnityEngine;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Профиль в кабинете волшебника: нарисованный фон на весь экран, как у главного меню.
    public static class ProfileArtSetup
    {
        const string PrefabPath = "Assets/_Game/Prefabs/UI/Screens/ProfileScreen.prefab";
        const string Background = "Assets/_Game/Art/UI/profile_bg.png";

        [MenuItem("BottleSort/UI/Profile: Painted")]
        public static void Apply()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Background);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Background);

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var content = root.transform.Find("Content");
                var old = content.Find("Profile Backdrop");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                var backdrop = Node("Profile Backdrop", content);
                backdrop.SetAsFirstSibling();
                var image = Image(backdrop, "Art", null, Color.white);
                image.sprite = sprite;
                var size = new Vector2(sprite.rect.width, sprite.rect.height);
                image.rectTransform.sizeDelta = size;
                var cover = backdrop.gameObject.AddComponent<MenuLive>();
                Set(cover, "art", image.rectTransform);
                Set(cover, "artSize", size);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[ProfileArt] applied");
        }
    }
}
