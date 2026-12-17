using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Окно «Нет подключения к интернету» для OfflineGuard: свой Canvas поверх всего, затемнение,
    // синяя панель как у карточки «Новое!», значок, заголовок, текст и зелёная «Повторить».
    // Префаб в Prefabs/UI/Resources, его можно править руками; повторный запуск пересоздаёт его.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.UiSceneBuilder.BuildOfflineOverlay
    public static partial class UiSceneBuilder
    {
        const string OfflinePrefabPath = PrefabsDir + "/Resources/OfflineOverlay.prefab";

        [MenuItem("BottleSort/UI/Offline Overlay")]
        public static void BuildOfflineOverlay()
        {
            LoadFonts();
            var root = new GameObject("OfflineOverlay", typeof(RectTransform));
            try
            {
                root.layer = LayerMask.NameToLayer("UI");
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;
                root.AddComponent<GraphicRaycaster>();
                var group = Group(root, 0f, false);
                var guard = root.AddComponent<OfflineGuard>();

                var dim = Image(root.transform, "Backdrop", null, new Color(0.01f, 0.02f, 0.08f, 0.82f), true);
                dim.rectTransform.Fill();

                var panel = Rounded(root.transform, "Panel", 26, Color.white, true);
                panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 330));
                Gradient(panel, Hex("#1A4A9E"), Hex("#081E4A"));
                Border(panel.transform, 26, Hex("#8FD4FF", 0.55f));
                SoftShadow(panel.rectTransform, 10, 30, 0.5f);

                var icon = Image(panel.transform, "Icon", "icon_globe", Hex("#8FD4FF"));
                icon.preserveAspect = true;
                icon.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(64, 64), new Vector2(0.5f, 1f));

                var title = Text(panel.transform, "Title", DisplayFont, 24, Color.white, TextAlignmentOptions.Center, "offline_title");
                title.rectTransform.TopBand(98, 60, 20, 20);
                title.textWrappingMode = TextWrappingModes.Normal;
                Shadow(title, Hex("#001446", 0.8f), -0.8f);

                var text = Text(panel.transform, "Text", BodyFont, 15, White(0.9f), TextAlignmentOptions.Top, "offline_text");
                text.rectTransform.TopBand(164, 56, 24, 24);
                text.textWrappingMode = TextWrappingModes.Normal;

                var retry = ColorButton(panel.transform, "Retry", Hex("#B6FF6E"), Hex("#17A523"), 24, Hex("#0E6B17"), 5, out var face);
                ((RectTransform)retry.transform).Place(new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(200, 52), new Vector2(0.5f, 0f));
                var label = Text(face, "Label", DisplayFont, 21, Color.white, TextAlignmentOptions.Center, "offline_retry");
                label.rectTransform.Fill();
                Shadow(label, Hex("#0E6B17"), -0.8f);

                Set(guard, "group", group);
                Set(guard, "panel", panel.rectTransform);
                Set(guard, "retry", retry);
                Set(guard, "retryLabel", label.GetComponent<LocalizedText>());
                PrefabUtility.SaveAsPrefabAsset(root, OfflinePrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[UiSceneBuilder] Offline overlay saved to " + OfflinePrefabPath);
        }
    }
}
