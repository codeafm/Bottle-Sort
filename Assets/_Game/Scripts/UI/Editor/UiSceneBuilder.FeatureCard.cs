using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BottleSort.UI.Editor.UiKit;

namespace BottleSort.UI.Editor
{
    // Карточка «Новое!» в готовом префабе GameScreen: панель сверху поверх шапки (бутылки поля рисуются
    // поверх интерфейса, поэтому туда, где их нет), золотая плашка,
    // название фишки, правило и зелёная «Понятно». Остальной префаб не трогает.
    // Из batchmode: -executeMethod BottleSort.UI.Editor.UiSceneBuilder.ApplyFeatureCard
    public static partial class UiSceneBuilder
    {
        const string GamePrefabPath = PrefabsDir + "/Screens/GameScreen.prefab";

        [MenuItem("BottleSort/UI/Game: Feature Card")]
        public static void ApplyFeatureCard()
        {
            LoadFonts();
            var root = PrefabUtility.LoadPrefabContents(GamePrefabPath);
            try
            {
                var screen = root.GetComponent<GameScreen>();
                var content = (RectTransform)root.transform.Find("Content");
                DestroyChild(content, "FeatureCard");
                var card = BuildFeatureCard(content);
                Set(screen, "featureCard", card);
                PrefabUtility.SaveAsPrefabAsset(root, GamePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[UiSceneBuilder] Feature card added to " + GamePrefabPath);
        }

        static FeatureCard BuildFeatureCard(RectTransform content)
        {
            var root = Node("FeatureCard", content).Fill();
            var group = Group(root.gameObject, 0f, false);
            var card = root.gameObject.AddComponent<FeatureCard>();

            var dim = Image(root, "Backdrop", null, new Color(0.01f, 0.03f, 0.1f, 0.45f), true);
            dim.rectTransform.Fill();
            var backdrop = dim.gameObject.AddComponent<Button>();
            backdrop.transition = Selectable.Transition.None;

            var panel = Rounded(root, "Panel", 26, Color.white, true);
            panel.rectTransform.TopBand(6, 214, 14, 14);
            Gradient(panel, Hex("#1A4A9E"), Hex("#081E4A"));
            Border(panel.transform, 26, Hex("#8FD4FF", 0.55f));
            SoftShadow(panel.rectTransform, 10, 30, 0.5f);

            var badge = Pill(panel.transform, "New", 28, 14, 14, 2, 13, Hex("#4A2600"), out _, "feature_new");
            badge.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(90, 28), new Vector2(0.5f, 1f));
            Gradient(badge, Hex("#FFE07A"), Hex("#FFB020"));

            var title = Text(panel.transform, "Title", DisplayFont, 26, Color.white, TextAlignmentOptions.Center);
            title.rectTransform.TopBand(44, 34, 20, 20);
            Shadow(title, Hex("#001446", 0.8f), -0.8f);
            title.text = Loc.Get("feature_cloth");

            var rule = Text(panel.transform, "Rule", BodyFont, 15, White(0.92f), TextAlignmentOptions.Top);
            rule.rectTransform.TopBand(80, 62, 22, 22);
            rule.textWrappingMode = TextWrappingModes.Normal;
            rule.enableAutoSizing = true;
            rule.fontSizeMax = rule.fontSize;
            rule.fontSizeMin = M(11);
            rule.text = Loc.Get("feature_cloth_rule");

            var ok = ColorButton(panel.transform, "Ok", Hex("#B6FF6E"), Hex("#17A523"), 24, Hex("#0E6B17"), 5, out var okFace);
            ((RectTransform)ok.transform).Place(new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(170, 48), new Vector2(0.5f, 0f));
            var okLabel = Text(okFace, "Label", DisplayFont, 20, Color.white, TextAlignmentOptions.Center, "feature_ok");
            okLabel.rectTransform.Fill();
            Shadow(okLabel, Hex("#0E6B17"), -0.8f);

            Set(card, "group", group);
            Set(card, "panel", panel.rectTransform);
            Set(card, "title", title);
            Set(card, "rule", rule);
            Set(card, "okButton", ok);
            Set(card, "backdrop", backdrop);
            return card;
        }
    }
}
