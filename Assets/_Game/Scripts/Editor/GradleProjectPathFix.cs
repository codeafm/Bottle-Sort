using System.IO;
using UnityEditor.Android;

namespace BottleSort.Editor
{
    // Android Resolver при каждом обновлении зависимостей пишет в settings.gradle путь как "file:///" + путь проекта.
    // С пробелом в "Bottle Sort" Gradle такой URI не читает и падает на checkReleaseDuplicateClasses.
    // Меняем строку на нормальный URI уже в собранном Gradle-проекте, чтобы правка не зависела от шаблона.
    public sealed class GradleProjectPathFix : IPostGenerateGradleAndroidProject
    {
        const string ResolverLineStart = "def unityProjectPath = $/file:///";

        public int callbackOrder => 1000;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string settings = Path.Combine(Path.GetDirectoryName(unityLibraryPath.TrimEnd('/', '\\')), "settings.gradle");
            if (!File.Exists(settings))
                return;

            string[] lines = File.ReadAllLines(settings);
            bool changed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                int at = lines[i].IndexOf(ResolverLineStart);
                if (at < 0)
                    continue;
                string projectPath = lines[i].Substring(at + ResolverLineStart.Length);
                projectPath = projectPath.Substring(0, projectPath.IndexOf("/$"));
                lines[i] = lines[i].Substring(0, at) +
                    "def unityProjectPath = new File($/" + projectPath + "/$).toURI().toString().replaceAll('/$', '')";
                changed = true;
            }
            if (changed)
                File.WriteAllLines(settings, lines);
        }
    }
}
