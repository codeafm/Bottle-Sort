using System.Collections;
using System.Collections.Generic;
using System.IO;
using BottleSort.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BottleSort.UI.Tests
{
    // Кадры для рекламного ролика: настоящие уровни, которые игра проходит сама по решателю, с рукой-подсказкой.
    // Каждый кадр — JPG 1080×1920 при ровных 30 к/с (Time.captureFramerate), звук монтируется отдельно по events.txt.
    // Запуск: -runTests -testPlatform PlayMode -testFilter AdVideoCapture (без -nographics), AD_LANG=ru|en.
    // Кадры в Docs/Ad/frames-<язык>/<уровень>/.
    [Explicit, Category("Ad")]
    public sealed class AdVideoCapture
    {
        const int Width = 1080, Height = 1920, Fps = 30;
        static readonly int[] Levels = { 257, 45, 208, 280, 249, 331 };
        static readonly string Lang = System.Environment.GetEnvironmentVariable("AD_LANG") == "en" ? "en" : "ru";
        static readonly string OutputRoot = $"Docs/Ad/frames-{Lang}";

        string _backup;
        Camera _camera;
        RenderTexture _target;
        Texture2D _frame;
        RectTransform _hand;
        string _dir;
        int _frameIndex;
        List<string> _events;

        [SetUp]
        public void SaveProgress()
        {
            _backup = File.Exists(PlayerData.SavePath) ? File.ReadAllText(PlayerData.SavePath) : null;
            PlayerData.DeleteSave();
        }

        [TearDown]
        public void RestoreProgress()
        {
            Time.captureFramerate = 0;
            SafeAreaFitter.Simulated = null;
            if (_camera != null)
                _camera.targetTexture = null;
            if (_target != null)
                _target.Release();
            if (_frame != null)
                Object.Destroy(_frame);
            PlayerData.DeleteSave();
            if (_backup != null)
                File.WriteAllText(PlayerData.SavePath, _backup);
            PlayerData.Reload();
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Record()
        {
            var data = PlayerData.Current;
            data.coins = 2450;
            data.highestUnlocked = 700;
            data.tutorialGiftTaken = true;
            data.noAds = true;
            data.undoCount = 5;
            data.hintCount = 3;
            data.extraBottleCount = 2;
            data.Save();
            Loc.Set(Lang == "en" ? Language.En : Language.Ru);

            SceneManager.LoadScene(SceneLoader.GameScene);
            yield return WaitRouter();
            var router = FindRouter();
            Prepare();
            Time.captureFramerate = Fps;

            foreach (int level in Levels)
            {
                router.PlayLevel(level);
                var game = router.Get<GameScreen>();
                float deadline = Time.realtimeSinceStartup + 30f;
                while ((router.Current != game || game.IsBusy) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                yield return Frames(Fps / 2, false);

                var solution = Solver.Solve(game.Session.State.Clone());
                Assert.IsTrue(solution.IsSolved, $"level {level} has no solution");

                Begin(level);
                yield return Frames(Fps / 2, true);
                foreach (var move in solution.Moves)
                {
                    while (game.IsAnimating)
                        yield return Frames(1, true);
                    yield return TapWithHand(game, move.From);
                    if (move.Kind == MoveKind.Pour)
                    {
                        yield return TapWithHand(game, move.To);
                        _events.Add($"{_frameIndex}\tpour");
                    }
                    else
                        _events.Add($"{_frameIndex}\tflip");
                }
                HideHand();
                while (game.IsAnimating)
                    yield return Frames(1, true);
                _events.Add($"{_frameIndex}\twin");
                yield return Frames(Fps * 4, true);
                End();
            }
        }

        // Рука подлетает к бутылке, нажимает, ход отдаётся игре в момент касания.
        IEnumerator TapWithHand(GameScreen game, int index)
        {
            var slot = game.Field.SlotAt(index);
            var anchor = slot.HandAnchor != null ? (Transform)slot.HandAnchor : slot.transform;
            Vector3 target = _hand.parent.InverseTransformPoint(anchor.position);
            Vector3 start = _hand.gameObject.activeSelf ? _hand.localPosition : target + new Vector3(160f, -220f, 0f);
            _hand.gameObject.SetActive(true);
            const int fly = 7, press = 4;
            for (int i = 1; i <= fly; i++)
            {
                float t = i / (float)fly;
                t = 1f - (1f - t) * (1f - t);
                _hand.localPosition = Vector3.Lerp(start, target, t);
                _hand.localScale = Vector3.one;
                yield return Frames(1, true);
            }
            for (int i = 1; i <= press; i++)
            {
                _hand.localScale = Vector3.one * Mathf.Lerp(1f, 0.84f, i / (float)press);
                yield return Frames(1, true);
            }
            slot.OnPointerDown(new PointerEventData(EventSystem.current));
            _events.Add($"{_frameIndex}\ttap");
            for (int i = 1; i <= press; i++)
            {
                _hand.localScale = Vector3.one * Mathf.Lerp(0.84f, 1f, i / (float)press);
                yield return Frames(1, true);
            }
        }

        void HideHand() => _hand.gameObject.SetActive(false);

        void Begin(int level)
        {
            _dir = Path.Combine(OutputRoot, level.ToString());
            if (Directory.Exists(_dir))
                Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _frameIndex = 0;
            _events = new List<string>();
        }

        void End()
        {
            File.WriteAllLines(Path.Combine(_dir, "events.txt"), _events);
            _dir = null;
        }

        // Время игры идёт ровно на кадр за кадр, поэтому анимации в ролике идут с настоящей скоростью.
        IEnumerator Frames(int count, bool record)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
                if (record && _dir != null)
                    WriteFrame();
            }
        }

        void WriteFrame()
        {
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _target;
            _frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            _frame.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(_dir, $"{_frameIndex:D5}.jpg"), _frame.EncodeToJPG(93));
            _frameIndex++;
        }

        void Prepare()
        {
            _camera = Camera.main;
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            _target = new RenderTexture(Width, Height, 24);
            _camera.targetTexture = _target;
            _frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            SafeAreaFitter.Simulated = new Rect(0f, 0f, Screen.width, Screen.height * (1f - 70f / Height));
            _hand = CreateHand(canvas);
        }

        static RectTransform CreateHand(Canvas canvas)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes("Assets/_Game/Art/UI/hand.png"));
            // Кончик пальца — левый верхний край картинки.
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.36f, 0.84f));

            var layer = new GameObject("AdHandLayer", typeof(RectTransform), typeof(Canvas));
            layer.transform.SetParent(canvas.transform, false);
            var layerCanvas = layer.GetComponent<Canvas>();
            layerCanvas.overrideSorting = true;
            layerCanvas.sortingOrder = 30000;
            var layerRect = (RectTransform)layer.transform;
            layerRect.anchorMin = Vector2.zero;
            layerRect.anchorMax = Vector2.one;
            layerRect.offsetMin = layerRect.offsetMax = Vector2.zero;

            var hand = new GameObject("AdHand", typeof(RectTransform), typeof(Image));
            hand.transform.SetParent(layer.transform, false);
            var image = hand.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            var rect = (RectTransform)hand.transform;
            rect.sizeDelta = new Vector2(190f, 190f);
            rect.pivot = new Vector2(0.36f, 0.84f);
            hand.SetActive(false);
            return rect;
        }

        static IEnumerator WaitRouter()
        {
            yield return null;
            float deadline = Time.realtimeSinceStartup + 8f;
            while (FindRouter() == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsNotNull(FindRouter(), "router");
        }

        static ScreenRouter FindRouter()
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            return router != null && router.gameObject.scene == SceneManager.GetActiveScene() ? router : null;
        }
    }
}
