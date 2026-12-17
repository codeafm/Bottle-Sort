using System.Collections;
using System.Collections.Generic;
using System.IO;
using BottleSort.Core;
using BottleSort.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BottleSort.UI.Tests
{
    // Снимки экранов игры в тех же состояниях, что Docs/Mockup/png: 1080×2337, монеты 1 250, уровень 24,
    // раскладки уровней из Game.dc.html. Сравнение и склейки делает Tools/UiArt/compare_mockup.py.
    // Запуск: -runTests -testPlatform PlayMode -testFilter MockupCapture (без -nographics).
    [Explicit, Category("MockupCompare")]
    public sealed class MockupCapture
    {
        const int Width = 1080;
        const int Height = 2337;
        // Вырез iPhone: в макете под статус-бар 54 pt, из них 44 pt — safe area, 10 — отступ экрана.
        const float TopInsetPoints = 44f;
        const float PointsToPixels = Width / 390f;
        const string OutputDir = "Logs/MockupCompare";

        string _backup;
        RenderTexture _target;
        Camera _camera;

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

        [UnityTest]
        public IEnumerator CaptureAllScreens()
        {
            var data = PlayerData.Current;
            data.coins = 1250;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.undoCount = 3;
            data.hintCount = 2;
            data.extraBottleCount = 1;
            // Бейджи меню как в макете: подарок дня не забран, у колеса два вращения.
            data.giftDate = "";
            data.wheelSpins = 2;
            int[] stars = { 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 2, 3, 1 };
            data.stars = new List<int>(stars);
            data.Save();
            SimulateNotch();

            yield return Open(SceneLoader.SplashScene);
            Router.Get<SplashScreen>().Freeze(4, 0.41f);
            yield return Settle(0.4f);
            yield return Shot("00_splash");

            // Заставка уже грузит меню, переход идёт через неё.
            Router.Show(ScreenId.Menu, false);
            yield return Arrive();
            // Меню после заставки появляется по частям, ждём, пока всё встанет.
            yield return Settle(1.4f);
            yield return Shot("01_main");

            Router.Show(ScreenId.Levels, false);
            yield return Settle(0.6f);
            yield return Shot("02_levels");

            yield return Level(MockupLevels.Normal(), "03a_game_normal");
            yield return Level(MockupLevels.Special(), "03b_game_special");
            yield return Level(MockupLevels.Big(), "03c_game_big");

            Router.Get<WinScreen>().Setup(new WinResult { Level = 24, Stars = 3, Moves = 18, Reward = 170, IsBest = true });
            Router.Show(ScreenId.Win, false);
            yield return Settle(1.4f);
            yield return Shot("04_win");

            data.owned.Add("wine");
            data.owned.Add("flask");
            data.owned.Add("violet");
            data.bottleSkin = "wine";
            data.theme = "violet";
            data.Save();
            Router.Show(ScreenId.Shop, false);
            yield return Arrive();
            yield return Settle(0.6f);
            yield return Shot("05_shop");
            data.bottleSkin = "classic";
            data.theme = "auto";
            data.Save();

            for (int level = 1; level <= 3; level++)
            {
                Router.PlayLevel(level);
                yield return WaitReady();
                yield return Settle(1.2f);
                yield return Shot($"1{level - 1}_tutorial_{level}");
            }

            string[] names = { "20_level_100", "21_level_200", "22_level_500", "23_level_1000", "24_level_1500", "25_level_2000" };
            var generated = MockupLevels.Late();
            for (int i = 0; i < generated.Count; i++)
                yield return Level(generated[i], names[i]);
        }

        // Все ловушки в игре: по уровню на каждую, для обзора и доработки вида.
        // Возврат на главную по вкладкам: картинка мастерской должна встать на весь экран
        [UnityTest]
        public IEnumerator CaptureMenuReturn()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.Save();
            SimulateNotch();
            yield return Open(SceneLoader.SplashScene);
            Router.Show(ScreenId.Menu, false);
            yield return Arrive();
            yield return Settle(1.4f);
            Router.Slide(ScreenId.Shop, -1);
            yield return Settle(0.8f);
            Router.Slide(ScreenId.Menu, 1);
            yield return Settle(0.8f);
            yield return Shot("menu_return_shop");
            Router.Show(ScreenId.Levels);
            yield return Settle(0.8f);
            Router.Show(ScreenId.Menu);
            yield return Settle(0.8f);
            yield return Shot("menu_return_levels");
        }

        [UnityTest]
        public IEnumerator CaptureGameRoom()
        {
            LogAssert.ignoreFailingMessages = true;
            var data = PlayerData.Current;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.coins = 2000;
            data.Save();
            SimulateNotch();
            yield return Open(SceneLoader.SplashScene);
            Router.Show(ScreenId.Menu, false);
            yield return Arrive();
            yield return Settle(1f);
            Router.Show(ScreenId.Calendar, false);
            yield return Settle(1f);
            yield return Shot("room_00");
            var flagsAll = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var calendar = Router.Get<CalendarPopup>();
            typeof(CalendarPopup).GetMethod("Claim", flagsAll).Invoke(calendar, new object[] { 1 });
            yield return Settle(0.95f);
            yield return Shot("room_scroll_mid");
            yield return Settle(6f);
            yield return Shot("room_scroll_done");

            var overlay = Object.FindAnyObjectByType<MiniGameOverlay>(FindObjectsInactive.Include);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var play = typeof(MiniGameOverlay).GetMethod("Play", flags);
            foreach (MiniGame game in System.Enum.GetValues(typeof(MiniGame)))
            {
                overlay.Open(game);
                yield return Settle(0.6f);
                yield return Shot($"room_{game}_idle");
                play.Invoke(overlay, null);
                var board = overlay.GetComponentInChildren<MiniGameBoard>();
                if (game == MiniGame.Cups)
                {
                    yield return Settle(4.5f);
                    typeof(CupsBoard).GetMethod("Choose", flags).Invoke(board, new object[] { 1 });
                }
                else if (game == MiniGame.Chests)
                {
                    yield return Settle(0.5f);
                    typeof(ChestsBoard).GetMethod("Choose", flags).Invoke(board, new object[] { 0 });
                }
                else if (game == MiniGame.Pairs)
                {
                    var flip = typeof(PairsBoard).GetMethod("Flip", flags);
                    for (int i = 0; i < 4; i++)
                    {
                        flip.Invoke(board, new object[] { i });
                        yield return Settle(0.9f);
                    }
                }
                yield return Settle(1.2f);
                yield return Shot($"room_{game}_reveal");
                yield return Settle(4f);
                yield return Shot($"room_{game}_done");
                overlay.Close();
                yield return Settle(0.4f);
            }
        }

        [UnityTest]
        public IEnumerator CaptureTrapGallery()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 2000;
            data.tutorialGiftTaken = true;
            foreach (var feature in LevelParams.IntroLevel.Keys)
                data.seenFeatures.Add(feature);
            data.Save();
            SimulateNotch();

            yield return Open(SceneLoader.MenuScene);
            Router.PlayLevel(24);
            yield return Arrive();
            yield return WaitReady();
            foreach (int level in new[] { 81, 82 })
            {
                Router.PlayLevel(level);
                yield return WaitReady();
                yield return Settle(0.9f);
                yield return Shot($"trap_{level}");
            }
        }

        // Камень, цепь и бомба уровней 2001+ и финал 2500, где они вместе
        [UnityTest]
        public IEnumerator CaptureHardTraps()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 2500;
            data.tutorialGiftTaken = true;
            foreach (var feature in LevelParams.IntroLevel.Keys)
                data.seenFeatures.Add(feature);
            data.Save();
            SimulateNotch();

            yield return Open(SceneLoader.MenuScene);
            Router.PlayLevel(24);
            yield return Arrive();
            yield return WaitReady();
            foreach (int level in new[] { 61, 2001, 2003, 2201 })
            {
                Router.PlayLevel(level);
                yield return WaitReady();
                yield return Settle(0.9f);
                yield return Shot($"hard_{level}");
            }
        }

        // Галерея уровней разных типов и размеров: проверить раскладку рядов и формы бутылок.
        [UnityTest]
        public IEnumerator CaptureLevelGallery()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 2000;
            data.tutorialGiftTaken = true;
            // Карточки «новая фишка» не нужны на снимках раскладки.
            foreach (var feature in LevelParams.IntroLevel.Keys)
                data.seenFeatures.Add(feature);
            data.Save();
            SimulateNotch();

            yield return Open(SceneLoader.MenuScene);
            Router.PlayLevel(24);
            yield return Arrive();
            yield return WaitReady();
            foreach (int level in new[] { 61, 66, 73, 92, 103, 110, 230, 410, 640, 1210, 1500, 1830 })
            {
                Router.PlayLevel(level);
                yield return WaitReady();
                yield return Settle(0.8f);
                var field = Object.FindAnyObjectByType<GameScreen>().transform.Find("Content/Field");
                var board = field.Find("Board");
                Debug.Log($"[Gallery] L{level} field {((RectTransform)field).rect.size} board {((RectTransform)board).sizeDelta} scale {board.localScale.x:0.00}");
                yield return Shot($"gallery_{level}");
            }
        }

        // Шапка игры как в референсе и раскрытый столбик настроек.
        [UnityTest]
        public IEnumerator CaptureGameHud()
        {
            var data = PlayerData.Current;
            data.coins = 1250;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.undoCount = 3;
            data.hintCount = 2;
            data.extraBottleCount = 1;
            data.Save();
            SimulateNotch();

            yield return Open(SceneLoader.MenuScene);
            Router.PlayLevel(24);
            yield return Arrive();
            yield return WaitReady();
            yield return Settle(1.2f);
            var fieldRect = (RectTransform)Object.FindAnyObjectByType<GameScreen>().transform.Find("Content/Field");
            Debug.Log($"[GameHudCapture] field {fieldRect.rect} offsetMin {fieldRect.offsetMin} offsetMax {fieldRect.offsetMax} anchors {fieldRect.anchorMin} {fieldRect.anchorMax}");
            yield return Shot("game_hud");
            Object.FindAnyObjectByType<GameSettingsMenu>().SetOpen(true);
            yield return Settle(0.6f);
            yield return Shot("game_settings");
            Object.FindAnyObjectByType<GameSettingsMenu>().SetOpen(false, false);

            var chest = Object.FindAnyObjectByType<ChestOpening>(FindObjectsInactive.Include);
            chest.Play(new RewardBundle(150, 1, 1, 1), 2, null);
            yield return Settle(1.2f);
            yield return Shot("chest_closed");
            chest.transform.Find("Dim").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Settle(0.75f);
            yield return Shot("chest_burst");
            yield return Settle(1.6f);
            yield return Shot("chest_open");
        }

        // Рейтинг с придуманными игроками: в редакторе Firestore недоступен, а строки посмотреть нужно.
        [UnityTest]
        public IEnumerator CaptureRatingRows()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.Save();
            SimulateNotch();
            yield return Open(SceneLoader.MenuScene);
            yield return Settle(0.6f);
            Router.Show(ScreenId.Rating);
            yield return Settle(0.6f);
            var screen = Object.FindAnyObjectByType<RatingScreen>();
            string[] names = { "Honey", "Алишер", "Marta", "Dilnoza", "Lucas", "Игорь", "Aigerim", "Kenji", "Сабина", "Omar" };
            string[] countries = { "RU", "UZ", "DE", "TJ", "BR", "RU", "KZ", "JP", "TJ", "EG" };
            var entries = new List<Leaderboard.Entry>();
            for (int i = 0; i < names.Length; i++)
                entries.Add(new Leaderboard.Entry { uid = "u" + i, name = names[i], avatar = "avatar_" + (i % 12 + 1), frame = "frame_avatar",
                    country = countries[i], score = 3400 - i * 237, level = 1200 - i * 80 });
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(RatingScreen).GetMethod("Show", flags, null, new[] { typeof(List<Leaderboard.Entry>) }, null).Invoke(screen, new object[] { entries });
            typeof(RatingScreen).GetField("status", flags).GetValue(screen).GetType();
            ((Component)typeof(RatingScreen).GetField("status", flags).GetValue(screen)).gameObject.SetActive(false);
            typeof(RatingScreen).GetMethod("RefreshMe", flags).Invoke(screen, new object[] { 57 });
            yield return Settle(1.2f);
            yield return Shot("rating_rows");
        }

        // Настройки: кнопки входа с иконками и, отдельным кадром, карточка вошедшего аккаунта.
        [UnityTest]
        public IEnumerator CaptureSettingsAccount()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.Save();
            SimulateNotch();
            yield return Open(SceneLoader.MenuScene);
            yield return Settle(0.8f);
            Router.Show(ScreenId.Settings);
            yield return Settle(0.8f);
            yield return Shot("settings_account");
            var popup = Object.FindAnyObjectByType<SettingsPopup>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            T Field<T>(string name) => (T)typeof(SettingsPopup).GetField(name, flags).GetValue(popup);
            Field<UnityEngine.UI.Button>("appleButton").gameObject.SetActive(false);
            Field<UnityEngine.UI.Button>("googleButton").gameObject.SetActive(false);
            Field<GameObject>("accountCard").SetActive(true);
            Field<TMPro.TMP_Text>("accountName").text = "Firuz";
            yield return Settle(0.3f);
            yield return Shot("settings_signed");
        }

        // Подсказка «подарок уже получен» в меню.
        [UnityTest]
        public IEnumerator CaptureGiftToast()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.giftDate = System.DateTime.Now.ToString("yyyy-MM-dd");
            data.Save();
            SimulateNotch();
            yield return Open(SceneLoader.MenuScene);
            yield return Settle(1f);
            var menu = Object.FindAnyObjectByType<MainMenuScreen>();
            typeof(MainMenuScreen).GetMethod("OpenDailyGift", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(menu, null);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Shot("gift_toast");
        }

        // Что ловит нажатие на «Понятно» в карточке новой фишки.
        [UnityTest]
        public IEnumerator ProbeFeatureCardButton()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 2000;
            data.tutorialGiftTaken = true;
            data.seenFeatures.Clear();
            data.featureCardsVersion = 99;
            data.Save();
            SimulateNotch();
            yield return Open(SceneLoader.MenuScene);
            Router.PlayLevel(121);
            yield return Arrive();
            yield return WaitReady();
            yield return Settle(1.2f);
            var card = Object.FindAnyObjectByType<FeatureCard>(FindObjectsInactive.Include);
            Debug.Log($"[Probe] card open={card != null && card.IsOpen}");
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var ok = (UnityEngine.UI.Button)typeof(FeatureCard).GetField("okButton", flags).GetValue(card);
            var rect = (RectTransform)ok.transform;
            var canvas = ok.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center));
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = point };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            Debug.Log($"[Probe] button at {point}, interactable={ok.interactable}, hits={hits.Count}");
            foreach (var hit in hits)
                Debug.Log($"[Probe] hit {HierarchyPath(hit.gameObject.transform)} canvas={hit.module?.name} depth={hit.depth} order={hit.sortingOrder}");
            yield return Shot("probe_card");
            foreach (var hit in hits)
                foreach (var component in hit.gameObject.GetComponents<Component>())
                    Debug.Log($"[Probe] {hit.gameObject.name}: {component.GetType().Name}");
            Debug.Log($"[Probe] ok listeners={ok.onClick.GetPersistentEventCount()} okObject={ok.gameObject.name} sameAsHit={ok.gameObject == hits[1].gameObject}");
            var group = card.GetComponent<CanvasGroup>();
            Debug.Log($"[Probe] before tap alpha={group?.alpha} timeScale={Time.timeScale}");
            UnityEngine.EventSystems.ExecuteEvents.Execute(hits[0].gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(hits[0].gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
            UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(1f);
            Debug.Log($"[Probe] after tap open={card.IsOpen} alpha={group?.alpha} active={card.gameObject.activeInHierarchy}");
            yield return Shot("probe_after");
            var calls = typeof(UnityEngine.Events.UnityEventBase).GetField("m_Calls", flags).GetValue(ok.onClick);
            var runtime = calls.GetType().GetField("m_RuntimeCalls", flags).GetValue(calls) as System.Collections.IList;
            Debug.Log($"[Probe] IsInteractable={ok.IsInteractable()}");
            foreach (var g in ok.GetComponentsInParent<CanvasGroup>(true))
                Debug.Log($"[Probe] group {HierarchyPath(g.transform)} interactable={g.interactable} blocks={g.blocksRaycasts} ignoreParent={g.ignoreParentGroups} alpha={g.alpha}");
            Debug.Log($"[Probe] runtime listeners={runtime?.Count} cardEnabled={card.enabled} cards={Object.FindObjectsByType<FeatureCard>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
            ok.onClick.Invoke();
            yield return null;
            Debug.Log($"[Probe] after invoke open={card.IsOpen}");
        }

        static string HierarchyPath(Transform t) => t.parent == null ? t.name : HierarchyPath(t.parent) + "/" + t.name;

        // Падающая звезда за окном меню: кадр в полёте и кадр вспышки.
        [UnityTest]
        public IEnumerator CaptureMeteor()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.Save();
            SimulateNotch();
            yield return Open(SceneLoader.MenuScene);
            yield return Settle(0.5f);
            var workshop = Object.FindAnyObjectByType<MenuWorkshop>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var tail = (UnityEngine.UI.Image)typeof(MenuWorkshop).GetField("meteorTail", flags).GetValue(workshop);
            var flash = (UnityEngine.UI.Image)typeof(MenuWorkshop).GetField("meteorFlash", flags).GetValue(workshop);
            float until = Time.unscaledTime + 15f;
            while (!tail.enabled && Time.unscaledTime < until)
                yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("meteor_fly");
            while (!flash.enabled && Time.unscaledTime < until)
                yield return null;
            yield return new WaitForSecondsRealtime(0.12f);
            yield return Shot("meteor_flash");
        }

        // Вкладки нового меню с нижней навигацией: главная, магазин, колесо, бонус, рейтинг и профиль.
        [UnityTest]
        public IEnumerator CaptureMenuTabs()
        {
            var data = PlayerData.Current;
            data.coins = 1250;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.wheelSpins = 1;
            data.wheelDate = "";
            data.stars = new List<int> { 3, 3, 3, 2, 3, 3, 1, 3, 3, 3, 3, 3, 3, 2, 3, 3, 3, 3, 3, 3, 2, 3, 1 };
            data.Save();
            SimulateNotch();

            yield return Open(SceneLoader.MenuScene);
            yield return Settle(1.6f);
            yield return Shot("tab_home");
            foreach (var (id, name) in new[] { (ScreenId.Shop, "tab_shop"), (ScreenId.Wheel, "tab_wheel"),
                         (ScreenId.Calendar, "tab_bonus"), (ScreenId.Rating, "tab_rating"), (ScreenId.Profile, "profile") })
            {
                Router.Show(id, false);
                yield return Settle(0.6f);
                yield return Shot(name);
            }

            Router.Show(ScreenId.Menu, false);
            Router.ShowPopup(ScreenId.Settings);
            yield return Settle(0.8f);
            yield return Shot("settings");
            Router.ClosePopup(Router.Get<SettingsPopup>());

            Router.Show(ScreenId.Profile, false);
            Router.ShowPopup(ScreenId.EditProfile);
            yield return Settle(0.8f);
            yield return Shot("edit_profile");
            Object.FindAnyObjectByType<EditProfilePopup>().transform.Find("Content/Panel/Tab 2").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Settle(0.5f);
            yield return Shot("edit_profile_name");
            Router.ClosePopup(Router.Get<EditProfilePopup>());

            // Вид строк рейтинга на примере (только для снимка; в игре строки приходят из Firestore).
            var rating = Router.Get<RatingScreen>();
            Router.Show(ScreenId.Rating, false);
            var sample = new List<Leaderboard.Entry>();
            string[] names = { "Алина", "Max", "Тимур", "Sofia", "Игрок 3446", "Денис", "Emma" };
            string[] countries = { "RU", "DE", "KZ", "IT", "RU", "UZ", "US" };
            for (int i = 0; i < names.Length; i++)
                sample.Add(new Leaderboard.Entry { uid = "u" + i, name = names[i], country = countries[i], score = 980 - i * 97, frame = "frame_avatar" });
            typeof(RatingScreen).GetMethod("Show", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(rating, new object[] { sample });
            rating.transform.Find("Content/Status").gameObject.SetActive(false);
            yield return Settle(1f);
            yield return Shot("tab_rating_rows");
        }

        // Три кадра Wheel.dc.html: покой (1 попытка), вращение (rotate 1290°) и выигрыш джекпота (сектор +150 под стрелкой).
        [UnityTest]
        public IEnumerator CaptureWheel()
        {
            var data = PlayerData.Current;
            data.coins = 1250;
            data.highestUnlocked = 24;
            data.tutorialGiftTaken = true;
            data.wheelSpins = 1;
            data.wheelDate = "";
            data.Save();
            SimulateNotch();

            yield return Open(SceneLoader.MenuScene);
            yield return Settle(1.4f);
            data.wheelSpins = 1;
            Router.ShowPopup(ScreenId.Wheel);
            yield return Settle(1f);
            yield return Shot("06_wheel_live");

            var wheel = Router.Get<WheelPopup>();
            data.wheelSpins = 0;
            wheel.ShowSpinningFrame(-1290f);
            yield return Settle(0.3f);
            yield return Shot("06_wheel_spin");

            wheel.ShowRewardFrame(4);
            yield return Settle(0.9f);
            yield return Shot("06_wheel_reward");
        }

        static ScreenRouter Router => FindRouter();

        static void SimulateNotch()
        {
            float top = TopInsetPoints * PointsToPixels / Height;
            SafeAreaFitter.Simulated = new Rect(0f, 0f, Screen.width, Screen.height * (1f - top));
        }

        IEnumerator Open(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return Arrive();
        }

        // Дождаться конца перехода между сценами; в новой сцене свои камера и канвас, их снова переводим на телефон.
        IEnumerator Arrive()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while ((SceneLoader.IsBusy || Router == null || Router.Current == null) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsNotNull(Router, "router");
            Assert.IsNotNull(Router.Current, "first screen");
            if (_camera != Camera.main)
            {
                RenderToPhone();
                yield return null;
            }
        }

        IEnumerator Level(GeneratedLevel level, string name)
        {
            LevelLoader.Put(level.Spec.Number, level);
            Router.PlayLevel(level.Spec.Number);
            yield return WaitReady();
            yield return Settle(0.8f);
            yield return Shot(name);
        }

        IEnumerator WaitReady()
        {
            // Из меню уровень открывается в сцене Game: сначала ждём сам переход.
            yield return null;
            yield return Arrive();
            var game = Router.Get<GameScreen>();
            Assert.IsNotNull(game, "game scene");
            float deadline = Time.realtimeSinceStartup + 20f;
            while ((Router.Current != game || game.IsBusy) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(game.IsBusy, "level did not start");
        }

        static IEnumerator Settle(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
                yield return null;
        }

        static ScreenRouter FindRouter()
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            return router != null && router.gameObject.scene == SceneManager.GetActiveScene() ? router : null;
        }

        // Overlay-канвас камера не рисует, поэтому на всё время съёмки переводим его в Screen Space - Camera,
        // а камера рисует в текстуру размера телефона: раскладка сразу считается под 1080×2337.
        void RenderToPhone()
        {
            if (_target != null)
                _target.Release();
            _camera = Camera.main;
            _target = new RenderTexture(Width, Height, 24);
            _camera.targetTexture = _target;
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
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
    }

    // Раскладки уровней из Game.dc.html (LEVELS и build()), включая его генератор на LCG.
    static class MockupLevels
    {
        static readonly string[] Mixed = { "wine", "jug", "teapot", "flask", "potion", "glass", "jar" };

        public static GeneratedLevel Normal() => Make(24, 4, false, new[] { "RBGY", "YRPB", "GCRP", "BPCC", "PGYR", "CYBG", "", "" });

        public static GeneratedLevel Special() => Make(30, 4, true, new[] { "KBGY", "YKPB", "GCKP", "BPCC", "PGYK", "CYBG", "", "" });

        public static GeneratedLevel Big()
        {
            var layout = new[] { "RBYG", "PCOR", "BYGP", "CORB", "YGPC", "ORBY", "GPCO", "", "" };
            return Make(45, 4, false, layout, bigIndex: 8);
        }

        public static List<GeneratedLevel> Late() => new List<GeneratedLevel>
        {
            Generated(100, 4, false, "RBYGPCOK", 2, 2, -1, 0, false, false, 100),
            Generated(200, 4, false, "RBYGPCOKL", 2, 1, 2, 3, false, false, 200),
            Generated(500, 5, true, "RBYGPCOKL", 2, 2, -1, 0, false, false, 500),
            Generated(1000, 4, true, "RBYGPCOKLN", 2, 2, -1, 0, true, false, 1000),
            Generated(1500, 4, false, "RBYGPCOKLN", 1, 2, 6, 4, false, true, 1500),
            Generated(2000, 5, true, "RBYGPCOKLNWD", 2, 3, 4, 5, true, false, 2000)
        };

        static GeneratedLevel Generated(int number, int unit, bool mixed, string colors, int empty, int hidden,
            int frozenAt, int frozenTurns, bool lockLast, bool big, int seed)
        {
            // Тот же генератор, что в макете: double-арифметика как в JS, иначе раскладка разъедется.
            double state = seed * 7919.0 + 13.0;
            double Next()
            {
                state = (state * 1103515245.0 + 12345.0) % 2147483648.0;
                return state / 2147483648.0;
            }

            var pool = new List<char>();
            foreach (char c in colors)
                for (int k = 0; k < unit; k++)
                    pool.Add(c);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = (int)System.Math.Floor(Next() * (i + 1));
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            var bottles = new List<List<char>>();
            for (int i = 0; i < pool.Count; i += unit)
                bottles.Add(pool.GetRange(i, unit));
            for (int i = 0; i < bottles.Count; i++)
            {
                var b = bottles[i];
                if (b.TrueForAll(c => c == b[0]))
                {
                    var next = bottles[(i + 1) % bottles.Count];
                    (b[0], next[0]) = (next[0], b[0]);
                }
            }
            for (int e = 0; e < empty; e++)
                bottles.Add(new List<char>());

            var layout = new List<string>();
            foreach (var b in bottles)
                layout.Add(new string(b.ToArray()));
            int bigIndex = -1;
            if (big)
            {
                bigIndex = 1;
                layout.Insert(1, "");
            }

            var level = Make(number, unit, mixed, layout.ToArray(), bigIndex);
            var levelState = level.State;
            for (int i = 0; i < levelState.BottleCount; i++)
            {
                var bottle = levelState[i];
                bottle.HiddenCount = System.Math.Min(hidden, System.Math.Max(bottle.Count - 1, 0));
                if (i == frozenAt)
                    bottle.FrozenTurns = frozenTurns;
                if (lockLast && i == levelState.BottleCount - 1)
                    bottle.IsLocked = true;
            }
            return level;
        }

        static GeneratedLevel Make(int number, int unit, bool mixed, string[] layout, int bigIndex = -1)
        {
            var bottles = new List<Bottle>();
            for (int i = 0; i < layout.Length; i++)
            {
                bool flask = i == bigIndex;
                string shape = flask ? LevelGenerator.FlaskShape : mixed ? Mixed[i % Mixed.Length] : Bottle.DefaultShape;
                var bottle = new Bottle(flask ? unit * 2 : unit, shape);
                foreach (char letter in layout[i])
                    bottle.Push(Palette.FromLetter(letter));
                bottles.Add(bottle);
            }
            var state = new LevelState(unit, bottles);
            return new GeneratedLevel
            {
                Spec = new LevelSpec { Number = number, Unit = unit, Colors = state.CountColors(), BigFlask = bigIndex >= 0 },
                State = state,
                Par = 20,
                ParExact = true,
                Solution = new List<Move>(),
                PassedAllFilters = true
            };
        }
    }
}
