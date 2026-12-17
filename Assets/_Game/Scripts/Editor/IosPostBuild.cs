#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace BottleSort.Editor
{
    // Unity пересоздаёт Info.plist при каждой сборке, поэтому правки для App Store — здесь.
    public static class IosPostBuild
    {
        // После плагина уведомлений: он создаёт файл entitlements с push, мы дописываем в тот же файл.
        [PostProcessBuild(200)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS)
                return;
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            // Только HTTPS и шифрование системы — App Store Connect не спрашивает про экспорт при каждой загрузке.
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);

            // Game Center для входа и iCloud Documents — GKSavedGame хранит прогресс в iCloud Drive игрока.
            string projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            string mainTarget = project.GetUnityMainTargetGuid();
            string entitlements = project.GetBuildPropertyForAnyConfig(mainTarget, "CODE_SIGN_ENTITLEMENTS");
            if (string.IsNullOrEmpty(entitlements))
                entitlements = "Unity-iPhone.entitlements";
            var capabilities = new ProjectCapabilityManager(projectPath, entitlements, null, mainTarget);
            capabilities.AddGameCenter();
            capabilities.AddiCloud(false, true, false, true, null);
            capabilities.WriteToFile();
            project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "GameKit.framework", false);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AuthenticationServices.framework", false);
            project.WriteToFile(projectPath);
        }
    }
}
#endif
