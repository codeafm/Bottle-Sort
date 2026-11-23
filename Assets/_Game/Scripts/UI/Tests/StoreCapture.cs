using System.Collections;
using System.Collections.Generic;
using System.IO;
using BottleSort.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BottleSort.UI.Tests
{
    // Чистые кадры для скриншотов App Store: iPhone 6.9" (1290×2796) с вырезом, без баннера.
    // Запуск: -runTests -testPlatform PlayMode -testFilter StoreCapture (без -nographics). Кадры в Docs/Store/raw.
    [Explicit, Category("Store")]
    public sealed class StoreCapture
    {
        // Размер задаёт STORE_SIZE="ширина x высота x вырез сверху x полоса снизу" (пиксели), по умолчанию iPhone 6.9".
        static readonly int[] Size = ParseSize(System.Environment.GetEnvironmentVariable("STORE_SIZE"));
        static readonly int Width = Size[0], Height = Size[1], Top = Size[2], Bottom = Size[3];
        static readonly string OutputDir = Width == 1290 ? "Docs/Store/raw" : $"Docs/Store/raw-{Width}x{Height}";

        static int[] ParseSize(string value)
        {
            var parts = string.IsNullOrEmpty(value) ? new string[0] : value.Split('x');
            if (parts.Length != 4)
                return new[] { 1290, 2796, 177, 102 };
            return System.Array.ConvertAll(parts, int.Parse);
        }
        static readonly int[] Levels = { 12, 37, 40, 45, 78, 120, 128, 255, 640 };

        string _backup;
        Camera _camera;
        RenderTexture _target;

        [SetUp]
        public void SaveProgress()
        {
            _backup = File.Exists(PlayerData.SavePath) ? File.ReadAllText(PlayerData.SavePath) : null;
            PlayerData.DeleteSave();
        }

        [TearDown]
        public void RestoreProgress()
        {
            SafeAreaFitter.Simulated = null;
            if (_camera != null)
                _camera.targetTexture = null;
            if (_target != null)
                _target.Release();
            PlayerData.DeleteSave();
            if (_backup != null)
                File.WriteAllText(PlayerData.SavePath, _backup);
            PlayerData.Reload();
        }

        static void Progress(int highest)
        {
            var data = PlayerData.Current;
            data.coins = 2450;
            data.highestUnlocked = highest;
            data.tutorialGiftTaken = true;
            data.noAds = true;
            data.undoCount = 5;
            data.hintCount = 3;
            data.extraBottleCount = 2;
            data.Save();
        }

        [UnityTest]
        public IEnumerator Menu()
        {
            Progress(37);
            SceneManager.LoadScene(SceneLoader.MenuScene);
            yield return WaitRouter();
            var router = FindRouter();
            Prepare();
            yield return Settle(1.8f);
            yield return Shot("menu");
            router.Show(ScreenId.Levels, false);
            yield return Settle(1.2f);
            yield return Shot("levels");
        }

        [UnityTest]
        public IEnumerator GameLevels()
        {
            Progress(700);
            SceneManager.LoadScene(SceneLoader.GameScene);
            yield return WaitRouter();
            var router = FindRouter();
            Prepare();
            foreach (int level in Levels)
            {
                router.PlayLevel(level);
                var game = router.Get<GameScreen>();
                float deadline = Time.realtimeSinceStartup + 20f;
                while ((router.Current != game || game.IsBusy) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                yield return Settle(0.8f);
                yield return Shot($"level{level}");

                // Пара ходов и кадр посреди переливания.
                var busy = new HashSet<int>();
                for (int i = 0; i < 2; i++)
                {
                    if (!TryPour(game, busy, out _))
                        break;
                    yield return Settle(1.4f);
                }
                if (TryPour(game, busy, out _))
                {
                    yield return Settle(0.42f);
                    yield return Shot($"level{level}_pour");
                    yield return Settle(1.4f);
                }
            }
        }

        // Карта со звёздами, колесо, победа и переливание в нескольких фазах (чтобы выбрать кадр со струёй).
        [UnityTest]
        public IEnumerator Extras()
        {
            Progress(37);
            var data = PlayerData.Current;
            data.stars = new List<int>();
            for (int level = 1; level < 37; level++)
                data.stars.Add(level % 7 == 3 ? 2 : 3);
            data.wheelSpins = 1;
            data.wheelDate = "";
            data.Save();

            SceneManager.LoadScene(SceneLoader.MenuScene);
            yield return WaitRouter();
            var router = FindRouter();
            Prepare();
            yield return Settle(1.6f);

            router.Show(ScreenId.Levels, false);
            yield return Settle(1.2f);
            yield return Shot("x_levels");

            router.Show(ScreenId.Menu, false);
            yield return Settle(1f);
            data.wheelSpins = 1;
            router.ShowPopup(ScreenId.Wheel);
            yield return Settle(1.2f);
            yield return Shot("x_wheel");
            var wheel = router.Get<WheelPopup>();
            wheel.ShowSpinningFrame(-1290f);
            yield return Settle(0.3f);
            yield return Shot("x_wheel_spin");
            wheel.ShowRewardFrame(4);
            yield return Settle(0.9f);
            yield return Shot("x_wheel_reward");
        }

        [UnityTest]
        public IEnumerator ExtrasGame()
        {
            Progress(37);
            SceneManager.LoadScene(SceneLoader.GameScene);
            yield return WaitRouter();
            var router = FindRouter();
            Prepare();
            var first = router.Get<GameScreen>();
            float wait = Time.realtimeSinceStartup + 20f;
            while ((router.Current != first || first.IsBusy) && Time.realtimeSinceStartup < wait)
                yield return null;

            router.Get<WinScreen>().Setup(new WinResult { Level = 36, Stars = 3, Moves = 21, Reward = 170, IsBest = true });
            router.Show(ScreenId.Win, false);
            yield return Settle(1.6f);
            yield return Shot("x_win");

            foreach (int level in new[] { 37, 24 })
            {
                router.PlayLevel(level);
                var game = router.Get<GameScreen>();
                float deadline = Time.realtimeSinceStartup + 20f;
                while ((router.Current != game || game.IsBusy) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                yield return Settle(0.8f);
                var busy = new HashSet<int>();
                if (TryPour(game, busy, out _))
                {
                    yield return Settle(1.6f);
                }
                if (TryPour(game, busy, out _))
                {
                    float start = Time.realtimeSinceStartup;
                    foreach (float at in new[] { 0.5f, 0.62f, 0.74f, 0.86f, 0.98f })
                    {
                        while (Time.realtimeSinceStartup - start < at)
                            yield return null;
                        yield return Shot($"x_pour{level}_{(int)(at * 100)}");
                    }
                    yield return Settle(1.4f);
                }
            }
        }

        static bool TryPour(GameScreen game, HashSet<int> busy, out Move move)
        {
            var moves = new List<Move>();
            game.Session.State.GetLegalMoves(moves);
            foreach (var candidate in moves)
            {
                if (candidate.Kind != MoveKind.Pour)
                    continue;
                var from = game.Session.State[candidate.From];
                // Красивее, когда льётся в непустую бутылку того же цвета.
                if (game.Session.State[candidate.To].Count == 0 && moves.Count > 1)
                    continue;
                move = candidate;
                Tap(game, candidate.From);
                Tap(game, candidate.To);
                return from.Count > 0;
            }
            foreach (var candidate in moves)
                if (candidate.Kind == MoveKind.Pour)
                {
                    move = candidate;
                    Tap(game, candidate.From);
                    Tap(game, candidate.To);
                    return true;
                }
            move = default;
            return false;
        }

        static void Tap(GameScreen game, int index) =>
            game.Field.SlotAt(index).OnPointerDown(new PointerEventData(EventSystem.current));

        void Prepare()
        {
            _camera = Camera.main;
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            _target = new RenderTexture(Width, Height, 24);
            _camera.targetTexture = _target;
            float bottom = Bottom / (float)Height;
            float top = Top / (float)Height;
            SafeAreaFitter.Simulated = new Rect(0f, Screen.height * bottom, Screen.width, Screen.height * (1f - top - bottom));
        }

        static IEnumerator Settle(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
                yield return null;
        }

        static IEnumerator WaitRouter()
        {
            yield return null;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (FindRouter() == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsNotNull(FindRouter(), "router");
        }

        IEnumerator Shot(string name)
        {
            yield return null;
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _target;
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory(OutputDir);
            File.WriteAllBytes(Path.Combine(OutputDir, name + ".png"), texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        static ScreenRouter FindRouter()
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            return router != null && router.gameObject.scene == SceneManager.GetActiveScene() ? router : null;
        }
    }
}
