using System.IO;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace BottleSort.Editor
{
    // Проверка, что код собирается под Android, без переключения платформы проекта (переимпорт текстур долгий).
    // Из batchmode: -executeMethod BottleSort.Editor.CompileCheck.Android
    public static class CompileCheck
    {
        public static void Android()
        {
            string output = Path.Combine("Temp", "CompileCheckAndroid");
            var settings = new ScriptCompilationSettings { target = BuildTarget.Android, group = BuildTargetGroup.Android };
            var result = PlayerBuildInterface.CompilePlayerScripts(settings, output);
            bool ok = result.assemblies != null && result.assemblies.Count > 0;
            Debug.Log($"[CompileCheck] Android: {(ok ? "OK" : "FAILED")}, assemblies {result.assemblies?.Count ?? 0}");
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
