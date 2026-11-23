using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BottleSort.UI.Tests
{
    // Карточка «Новое!»: на уровне, где вводят ткань, она выходит один раз и закрывается «Понятно».
    // Кадр с ней — в Docs/Screens/feature_card.jpg.
    public sealed class FeatureCardTests
    {
        const int ClothIntroLevel = 51;
        string _backup;

        [SetUp]
        public void SaveProgress()
        {
            _backup = File.Exists(PlayerData.SavePath) ? File.ReadAllText(PlayerData.SavePath) : null;
            PlayerData.DeleteSave();
            var data = PlayerData.Current;
            data.highestUnlocked = ClothIntroLevel;
            data.tutorialGiftTaken = true;
            data.Save();
        }

        [TearDown]
        public void RestoreProgress()
        {
            PlayerData.DeleteSave();
            if (_backup != null)
                File.WriteAllText(PlayerData.SavePath, _backup);
            PlayerData.Reload();
        }

        [UnityTest]
        public IEnumerator ClothIntro_ShowsCardOnce()
        {
            SceneManager.LoadScene(SceneLoader.GameScene);
            yield return null;
            ScreenRouter router = null;
            yield return WaitUntil(() => (router = Object.FindFirstObjectByType<ScreenRouter>()) != null, 5f, "router");
            var game = router.Get<GameScreen>();
            yield return WaitUntil(() => router.Current == game && !game.IsBusy && game.Level == ClothIntroLevel, 20f, "level");

            var card = game.GetComponentInChildren<FeatureCard>(true);
            Assert.IsNotNull(card, "card is missing in GameScreen");
            Assert.IsTrue(card.IsOpen, "cloth card did not open");
            Assert.Contains("cloth", PlayerData.Current.seenFeatures);
            yield return new WaitForSecondsRealtime(0.6f);
            Shot(Path.Combine("Docs", "Screens", "feature_card.jpg"));

            card.Close();
            Assert.IsFalse(card.IsOpen);

            router.PlayLevel(ClothIntroLevel);
            yield return null;
            yield return WaitUntil(() => !game.IsBusy, 20f, "level again");
            Assert.IsFalse(card.IsOpen, "card came back on the second attempt");
        }

        static void Shot(string path)
        {
            var camera = Camera.main;
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            var target = new RenderTexture(1080, 1920, 24);
            camera.targetTexture = target;
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            File.WriteAllBytes(path, texture.EncodeToJPG(85));
            Object.Destroy(texture);
            target.Release();
        }

        static IEnumerator WaitUntil(Func<bool> condition, float seconds, string what)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail("Timed out waiting for " + what);
                yield return null;
            }
        }
    }
}
