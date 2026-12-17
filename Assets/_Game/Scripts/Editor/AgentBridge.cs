using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace BottleSort.Editor
{
    // Команды открытому редактору без перезапуска Unity: файл Temp/Agent/command.txt вида «номер|команда»,
    // ответ в result.txt вида «номер|текст», чтобы не спутать с ответом на прошлую команду.
    //   method BottleSort.UI.Editor.JourneySetup.Apply   — вызвать статический метод
    //   refresh                                          — подхватить изменённые файлы и дождаться компиляции
    //   tests PlayMode MockupCapture.CaptureAllScreens   — прогнать тесты (EditMode или PlayMode, фильтр по имени)
    [InitializeOnLoad]
    public static class AgentBridge
    {
        const string Folder = "Temp/Agent";
        static readonly string CommandPath = Path.Combine(Folder, "command.txt");
        static readonly string ResultPath = Path.Combine(Folder, "result.txt");
        static readonly string RefreshPending = Path.Combine(Folder, "refresh.pending");
        static double _nextPoll;
        static string _id = "";
        static string _compileErrors = "";

        static AgentBridge()
        {
            if (Application.isBatchMode)
                return;
            Directory.CreateDirectory(Folder);
            EditorApplication.update += Poll;
            CompilationPipeline.assemblyCompilationFinished += (assembly, messages) =>
            {
                foreach (var message in messages.Where(m => m.type == CompilerMessageType.Error))
                    _compileErrors += message.message + "\n";
            };
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new TestReport());
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _nextPoll)
                return;
            _nextPoll = EditorApplication.timeSinceStartup + 0.5;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            // refresh закончен, когда редактор пару секунд ничего не компилирует (в том числе после перезагрузки домена)
            if (File.Exists(RefreshPending))
            {
                if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(RefreshPending)).TotalSeconds < 3)
                    return;
                _id = File.ReadAllText(RefreshPending).Trim();
                File.Delete(RefreshPending);
                Write(_compileErrors.Length > 0 ? "error compile\n" + _compileErrors : "ok refreshed");
                return;
            }
            if (!File.Exists(CommandPath))
                return;
            string line = File.ReadAllText(CommandPath).Trim();
            File.Delete(CommandPath);
            int bar = line.IndexOf('|');
            _id = bar > 0 ? line.Substring(0, bar) : "";
            // Тесты PlayMode перезагружают домен: номер нужен и после перезагрузки
            File.WriteAllText(Path.Combine(Folder, "id.txt"), _id);
            string command = bar > 0 ? line.Substring(bar + 1) : line;
            if (File.Exists(ResultPath))
                File.Delete(ResultPath);
            try
            {
                Run(command);
            }
            catch (Exception exception)
            {
                Write("error " + (exception.InnerException ?? exception));
            }
        }

        static void Run(string command)
        {
            var parts = command.Split(new[] { ' ' }, 3, StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0])
            {
                case "refresh":
                    _compileErrors = "";
                    File.WriteAllText(RefreshPending, _id);
                    AssetDatabase.Refresh();
                    break;
                case "method":
                    int dot = parts[1].LastIndexOf('.');
                    var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(parts[1].Substring(0, dot))).FirstOrDefault(t => t != null);
                    if (type == null)
                        throw new ArgumentException("type not found: " + parts[1]);
                    type.GetMethod(parts[1].Substring(dot + 1), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                    Write("ok " + parts[1]);
                    break;
                case "tests":
                    var mode = parts[1] == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode;
                    var filter = new Filter { testMode = mode };
                    // groupNames — регулярные выражения по полному имени теста
                    if (parts.Length > 2)
                        filter.groupNames = new[] { System.Text.RegularExpressions.Regex.Escape(parts[2]) };
                    ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(filter));
                    break;
                default:
                    throw new ArgumentException("unknown command: " + command);
            }
        }

        static void Write(string text)
        {
            Directory.CreateDirectory(Folder);
            // Тесты PlayMode перезагружают домен, поэтому номер команды храним в файле
            string idFile = Path.Combine(Folder, "id.txt");
            if (_id.Length == 0 && File.Exists(idFile))
                _id = File.ReadAllText(idFile).Trim();
            File.WriteAllText(ResultPath, _id + "|" + text + "\n");
        }

        sealed class TestReport : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                string failures = string.Join("\n", Failed(result).Select(r => r.FullName + ": " + r.Message));
                Write($"tests {result.TestStatus} passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount}\n{failures}");
            }

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result) { }

            static System.Collections.Generic.IEnumerable<ITestResultAdaptor> Failed(ITestResultAdaptor result)
            {
                if (!result.HasChildren && result.TestStatus == TestStatus.Failed)
                    yield return result;
                foreach (var child in result.Children)
                    foreach (var failed in Failed(child))
                        yield return failed;
            }
        }
    }
}
