using System.Collections.Generic;
using BottleSort.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BottleSort.Editor.Vfx
{
    // Прогон переливания в play mode без рук: льёт синий из 1.2 в стакан 2.4, снимает серию кадров,
    // потом проигрывает на 2.4 эффект собранной бутылки (спираль, пробка) и снимает его,
    // в конце проверяет итоговые слои и что бутылка вернулась на место.
    // Из batchmode (без -quit): -executeMethod BottleSort.Editor.Vfx.VfxPlayModeCheck.Run
    [InitializeOnLoad]
    public static class VfxPlayModeCheck
    {
        const string Flag = "BottleSort.VfxPlayModeCheck";
        static double startedAt;
        static int step;
        static BottleView source, target;

        static VfxPlayModeCheck()
        {
            if (SessionState.GetBool(Flag, false))
                EditorApplication.playModeStateChanged += OnPlayMode;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene(VfxSandboxBuilder.ScenePath);
            SessionState.SetBool(Flag, true);
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode)
                return;
            // Шаг игрового времени как на телефоне, иначе в фоне кадры по 0.1–0.3 с и налив проскакивает между снимками
            Time.captureFramerate = 60;
            startedAt = Time.time;
            step = 0;
            EditorApplication.update += Tick;
        }

        // Кадры по ходу переливания: подъём, перелёт, наклон, струя, возврат и плескание после посадки
        static readonly float[] FrameTimes = { 0.15f, 0.25f, 0.35f, 0.45f, 0.6f, 0.8f, 0.92f, 1.05f, 1.2f };
        const float CompletedAt = 1.6f;
        static readonly float[] CompletedFrameTimes = { 0.1f, 0.25f, 0.4f, 0.55f, 0.7f, 0.8f, 0.9f, 1.1f, 1.5f };
        static int frame;
        static BottleView lifted, corked;

        static void Tick()
        {
            double t = Time.time - startedAt;
            if (step == 0 && t > 0.5)
            {
                step = 1;
                frame = 0;
                var views = new List<BottleView>(Object.FindObjectsByType<BottleView>(FindObjectsSortMode.None));
                source = views.Find(v => v.name.StartsWith("Bottle 1.2"));
                target = views.Find(v => v.name.StartsWith("Bottle 2.4"));
                lifted = views.Find(v => v.name.StartsWith("Bottle 1.1"));
                var animator = Object.FindFirstObjectByType<PourAnimator>();
                Debug.Log($"[PlayCheck] before: source={string.Join(",", source.Colors)} target={string.Join(",", target.Colors)}");
                animator.Play(source, target, new[] { 2, 0, 4 }, 0, new[] { 4, 4, 1, 1 }, 0,
                    () => Debug.Log("[PlayCheck] pour finished callback"));
                if (lifted != null)
                    lifted.SetState(BottleVisualState.Selected);
                startedAt = Time.time;
            }
            else if (step == 1 && frame < FrameTimes.Length && t > FrameTimes[frame])
            {
                if (frame == 4 && lifted != null)
                    lifted.SetState(BottleVisualState.Normal);
                Capture($"Docs/Screens/pour_seq_{frame}.png");
                Debug.Log($"[PlayCheck] frame {frame} at {t:0.00}s game {Time.time:0.00}, source rot={source.Body.eulerAngles.z:0}, stream={StreamInfo()}");
                frame++;
                if (frame == FrameTimes.Length)
                    step = 2;
            }
            else if (step == 2 && t > CompletedAt)
            {
                step = 3;
                frame = 0;
                target.PlayCompleted();
                var views = new List<BottleView>(Object.FindObjectsByType<BottleView>(FindObjectsSortMode.None));
                corked = views.Find(v => v.Shape == BottleShapeIds.Classic && v.LayerCount > 0 && v != source);
                if (corked != null)
                    corked.PlayCompleted();
            }
            else if (step == 3 && frame < CompletedFrameTimes.Length && t > CompletedAt + CompletedFrameTimes[frame])
            {
                Capture($"Docs/Screens/complete_seq_{frame}.png");
                frame++;
                if (frame == CompletedFrameTimes.Length)
                    step = 4;
            }
            else if (step == 4 && t > 4.2)
            {
                step = 5;
                bool ok = source.LayerCount == 3 && target.LayerCount == 4 && source.Body.localPosition.sqrMagnitude < 1e-4f
                          && Mathf.Abs(Mathf.DeltaAngle(source.Body.eulerAngles.z, 0f)) < 0.1f && !source.IsAnimating && !target.IsAnimating;
                Debug.Log($"[PlayCheck] after: source={string.Join(",", source.Colors)} target={string.Join(",", target.Colors)} " +
                          $"bodyPos={source.Body.localPosition} ok={ok}");
                EditorApplication.update -= Tick;
                SessionState.SetBool(Flag, false);
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        static string StreamInfo()
        {
            var streams = Object.FindObjectsByType<PourStream>(FindObjectsSortMode.None);
            if (streams.Length == 0)
                return "none";
            var r = streams[0].GetComponentInChildren<MeshRenderer>();
            var m = r.sharedMaterial;
            return $"grow={m.GetFloat("_Grow"):0.00} cut={m.GetFloat("_Cut"):0.00} len={m.GetFloat("_Length"):0.00} pos={r.transform.position} scale={r.transform.localScale} order={r.sortingOrder} enabled={r.enabled}";
        }

        static void Capture(string path)
        {
            Camera.main.aspect = 9f / 16f;
            var rt = new RenderTexture(1080, 1920, 24);
            Camera.main.targetTexture = rt;
            Camera.main.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            Camera.main.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
        }
    }
}
