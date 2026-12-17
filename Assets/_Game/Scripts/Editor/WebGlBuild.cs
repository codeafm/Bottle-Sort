using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BottleSort.Editor
{
    // Сборка для Playgama: шаблон Bridge из Assets/WebGLTemplates, архив с index.html в корне.
    public static class WebGlBuild
    {
        const string OutputPath = "Builds/WebGL/BottleSort";
        const string ArchivePath = "Builds/WebGL/BottleSort-playgama.zip";

        [MenuItem("Bottle Sort/Build WebGL (Playgama)")]
        public static void Build()
        {
            PlayerSettings.WebGL.template = "PROJECT:Bridge";
            // Сервер площадки может не отдавать Content-Encoding, распаковку берёт на себя загрузчик (требование 5.1.1).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.showDiagnostics = false;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;

            if (Directory.Exists(OutputPath))
                Directory.Delete(OutputPath, true);
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });

            bool ok = report.summary.result == BuildResult.Succeeded;
            if (ok)
            {
                Zip(OutputPath, ArchivePath);
                MakeYandexCopy();
            }
            Debug.Log($"WebGL build: {report.summary.result}, {report.summary.totalErrors} errors, size {report.summary.totalSize / (1024 * 1024)} MB");
            if (Application.isBatchMode)
                EditorApplication.Exit(ok ? 0 : 1);
        }

        const string YandexPath = "Builds/WebGL/BottleSort-yandex";
        const string YandexArchivePath = "Builds/WebGL/BottleSort-yandex.zip";
        const string CdnBridge = "bridgeScript.src = 'https://bridge.playgama.com/v2/stable/playgama-bridge.js'";

        // Яндекс не пускает внешние скрипты и запросы: Bridge берём из архива, аналитику Playgama выключаем.
        // Площадку Bridge узнаёт по адресу (yandex.net) и сам подключает /sdk.js Яндекса.
        static void MakeYandexCopy()
        {
            if (Directory.Exists(YandexPath))
                Directory.Delete(YandexPath, true);
            CopyDirectory(OutputPath, YandexPath);

            string loader = Path.Combine(YandexPath, "playgama-bridge-unity.js");
            string script = File.ReadAllText(loader);
            if (!script.Contains(CdnBridge))
                throw new BuildFailedException("WebGL: the Bridge loader changed, the Yandex copy needs a new patch");
            script = script.Replace(CdnBridge, "bridgeScript.src = './playgama-bridge.js'");
            File.WriteAllText(loader, script);

            string index = Path.Combine(YandexPath, "index.html");
            File.WriteAllText(index, File.ReadAllText(index).Replace("<link rel=\"preconnect\" href=\"https://bridge.playgama.com\">", ""));

            string config = Path.Combine(YandexPath, "playgama-bridge-config.json");
            File.WriteAllText(config, File.ReadAllText(config).Replace("\"sendAnalyticsEvents\": true", "\"sendAnalyticsEvents\": false"));

            Zip(YandexPath, YandexArchivePath);
        }

        static void Zip(string directory, string archive)
        {
            if (File.Exists(archive))
                File.Delete(archive);
            ZipFile.CreateFromDirectory(directory, archive, System.IO.Compression.CompressionLevel.Optimal, false);
        }

        static void CopyDirectory(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from))
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
            foreach (string directory in Directory.GetDirectories(from))
                CopyDirectory(directory, Path.Combine(to, Path.GetFileName(directory)));
        }
    }
}
