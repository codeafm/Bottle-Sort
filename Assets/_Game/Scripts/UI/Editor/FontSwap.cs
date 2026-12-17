using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BottleSort.UI.Editor
{
    // Fredoka без кириллицы: русские буквы рисовались запасным шрифтом. Меняем исходник у тех же ассетов шрифтов
    // на Rubik, поэтому все тексты, их материалы и тени остаются на месте, меняется только начертание.
    public static class FontSwap
    {
        const string Dir = "Assets/_Game/Fonts/";

        [MenuItem("BottleSort/UI/Fonts: Rubik")]
        public static void Apply()
        {
            Swap("Fredoka-Bold SDF", "Rubik-ExtraBold", "Rubik-ExtraBold SDF");
            Swap("Nunito-Black SDF", "Rubik-ExtraBold", "Rubik-ExtraBold Text SDF");
            AssetDatabase.SaveAssets();
            Debug.Log("[FontSwap] done");
        }

        static void Swap(string assetName, string ttf, string newName)
        {
            string path = Dir + assetName + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset == null)
            {
                Debug.Log("[FontSwap] already swapped: " + assetName);
                return;
            }
            var font = AssetDatabase.LoadAssetAtPath<Font>(Dir + ttf + ".ttf");
            var so = new SerializedObject(asset);
            so.FindProperty("m_SourceFontFile").objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();

            FontEngine.InitializeFontEngine();
            FontEngine.LoadFontFace(font, Mathf.RoundToInt(asset.faceInfo.pointSize));
            var face = FontEngine.GetFaceInfo();
            face.pointSize = asset.faceInfo.pointSize;
            asset.faceInfo = face;
            asset.ClearFontAssetData(false);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            string error = AssetDatabase.RenameAsset(path, newName);
            if (!string.IsNullOrEmpty(error))
                Debug.LogError("[FontSwap] " + error);
        }
    }
}
