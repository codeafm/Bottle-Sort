using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using BottleSort.Core;
using BottleSort.Gameplay;
using BottleSort.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BottleSort.UI.Tests
{
    // Кадры для скриншотов магазина: настоящая игра, но без шапки и бустеров, чтобы бутылки заняли весь слайд.
    // Фон темнее обычного, на нём яркая вода читается даже в маленьком превью магазина.
    // Низ слайда закрывает волна с подписью (Store/Screenshots/template_v3.html), поэтому safe area снизу
    // поднята над ней. В marks.json — где на кадре главные бутылки: туда шаблон ставит руку, стрелку и сияние.
    // Запуск: -runTests -testPlatform PlayMode -testFilter StoreScreenshotCapture (без -nographics).
    [Explicit, Category("Store")]
    public sealed class StoreScreenshotCapture
    {
        // Обычные снимки экрана (без волны и подписей) — в plain, кадры для слайдов — в source_v4.
        bool _plain;
        // STORE_LANG=en — английский интерфейс для английской страницы App Store, только размер App Store.
        static readonly bool English = System.Environment.GetEnvironmentVariable("STORE_LANG") == "en";
        string OutputDir => _plain ? (English ? "Store/Screenshots/plain_en" : "Store/Screenshots/plain") : "Store/Screenshots/source_v4";
        // Слайды 2.0.7 с ловушками: гипс и кокон, камень и цепи, бархат и лёд, ящики с пипеткой.
        const int PlasterLevel = 200;
        const int StoneLevel = 216;
        const int VelvetLevel = 101;
        const int CrateLevel = 800;
        // Уровни в два ряда: в три ряда поле над волной выходит мелким.
        const int PourLevel = 257;
        const int FlaskLevel = 45;
        const int RescueLevel = 208;
        const int ShapesLevel = 280;
        // Две ткани и лёд.
        const int ClothLevel = 331;
        // Лёд и замок с ключом.
        const int IceLevel = 249;
        // Пока идут подготовительные ходы, время ускорено.
        const float FastForward = 4f;

        struct Size
        {
            public string Dir;
            public int Width;
            public int Height;
            public int Top;
            public int Bottom;
        }

        Size[] Sizes => _plain ? (English ? new[] { PlainSizes[1] } : PlainSizes) : SlideSizes;

        // Как на телефоне: сверху место под статус-бар, снизу под полоску жестов.
        static readonly Size[] PlainSizes =
        {
            new Size { Dir = "rustore", Width = 1080, Height = 1920, Top = 60, Bottom = 30 },
            new Size { Dir = "appstore_6.7", Width = 1290, Height = 2796, Top = 150, Bottom = 70 }
        };

        static readonly Size[] SlideSizes =
        {
            new Size { Dir = "rustore", Width = 1080, Height = 1920, Top = 150, Bottom = 400 },
            new Size { Dir = "appstore_6.7", Width = 1290, Height = 2796, Top = 300, Bottom = 600 }
        };

        static readonly int[] BrightColors =
            { Palette.Red, Palette.Yellow, Palette.Green, Palette.Cyan, Palette.Orange, Palette.Pink, Palette.Lime };

        // Те же темы, что в игре, только глубже: тёмная середина, почти чёрные края.
        static readonly (Theme theme, string center, string middle, string edge, string halo, string spark)[] BrightThemes =
        {
            (Theme.Navy, "#2347A8", "#122463", "#060B2A", "#4F8DFF", "#B4D2FF"),
            (Theme.Violet, "#5A2BB8", "#2C1268", "#10052B", "#A879FF", "#E2C8FF"),
            (Theme.Teal, "#0E7088", "#073E50", "#021C25", "#3FD8EA", "#B4F6FF"),
            (Theme.Rose, "#972062", "#550C37", "#250418", "#FF6AAE", "#FFC4DE"),
            (Theme.Emerald, "#16765A", "#0A4232", "#031C15", "#4CF0B8", "#C0FFE2"),
            (Theme.Amber, "#9A5A12", "#5A3008", "#251302", "#FFC765", "#FFE2A8")
        };

        string _backup;
        Array _themes;
        object[] _originalThemes;
        Camera _camera;
        RenderTexture _target;
        Size _size;
        ScreenRouter _router;
        GameScreen _game;
        readonly List<string> _marks = new List<string>();
        readonly List<string> _slideMarks = new List<string>();

        [SetUp]
        public void Prepare()
        {
            _backup = File.Exists(PlayerData.SavePath) ? File.ReadAllText(PlayerData.SavePath) : null;
            PlayerData.DeleteSave();
            var data = PlayerData.Current;
            data.coins = 2480;
            data.highestUnlocked = 120;
            data.tutorialGiftTaken = true;
            data.undoCount = 4;
            data.hintCount = 3;
            data.extraBottleCount = 2;
            data.noAds = true;
            data.language = English ? nameof(Language.En) : nameof(Language.Ru);
            Loc.Set(English ? Language.En : Language.Ru);
            // Карточки «Новое!» закрыли бы поле.
            data.featureCardsVersion = 1;
            data.seenFeatures.AddRange(new[]
            {
                LevelParams.Hidden, LevelParams.Ice, LevelParams.Lock, LevelParams.Tint, LevelParams.Cloth,
                LevelParams.ColoredLock, LevelParams.Pipette, LevelParams.Hourglass, LevelParams.FiveLayers, LevelParams.MoveLimit,
                LevelParams.Plaster, LevelParams.Cocoon
            });
            data.Save();
            BrightenThemes();
            Time.captureDeltaTime = 1f / 60f;
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            SafeAreaFitter.Simulated = null;
            if (_originalThemes != null)
                for (int i = 0; i < _originalThemes.Length; i++)
                    _themes.SetValue(_originalThemes[i], i);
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
        public IEnumerator Slides()
        {
            yield return OpenGame();
            foreach (var size in Sizes)
            {
                UseSize(size);
                _marks.Clear();
                yield return PourSlide();
                yield return ClothSlide();
                yield return RescueSlide("03", RescueLevel);
                yield return IceSlide();
                yield return ShapesSlide("05", ShapesLevel);
                yield return FlaskSlide("06");
                File.WriteAllText(Path.Combine(OutputDir, size.Dir, "marks.json"), "{\n" + string.Join(",\n", _marks) + "\n}\n");
            }
        }

        const int HiddenLevel = 43;

        // Обычные снимки игры целиком — с шапкой и бустерами, в момент налива.
        [UnityTest]
        public IEnumerator PlainTraps()
        {
            _plain = true;
            yield return OpenGame();
            foreach (var size in Sizes)
            {
                UseSize(size);
                _marks.Clear();
                // Поле перестраивается под новый размер экрана только со следующего уровня — открываем любой и ждём.
                yield return OpenLevel(HiddenLevel, Theme.Navy);
                yield return Frames(0.5f);
                yield return PourSlide();
                yield return TrapSlide("02", HiddenLevel, Theme.Navy, b => b.HiddenCount > 0, 3);
                yield return TrapSlide("03", PlasterLevel, Theme.Amber, b => b.IsPlaster || b.IsCocoon, 2);
                yield return TrapSlide("04", StoneLevel, Theme.Navy, b => (b.FrozenTurns > 0 && !b.IsPlaster) || (b.IsLocked && !b.IsCocoon), 2);
                yield return TrapSlide("05", VelvetLevel, Theme.Violet, b => b.ClothLeft > 0 || b.FrozenTurns > 0, 2);
                yield return TrapSlide("06", CrateLevel, Theme.Emerald, b => b.ClothLeft > 0 || b.PourLimit > 0, 2);
            }
        }

        [UnityTest]
        public IEnumerator PlainMenus()
        {
            _plain = true;
            yield return MenuScreens();
        }

        // Набор 2.0.7: 01 налив, 02–05 ловушки. Рейтинг, меню и магазин снимает MenuScreens.
        [UnityTest]
        public IEnumerator TrapSlides()
        {
            yield return OpenGame();
            foreach (var size in Sizes)
            {
                UseSize(size);
                _marks.Clear();
                yield return PourSlide();
                yield return TrapSlide("02", PlasterLevel, Theme.Amber, b => b.IsPlaster || b.IsCocoon, 2);
                yield return TrapSlide("03", StoneLevel, Theme.Navy, b => (b.FrozenTurns > 0 && !b.IsPlaster) || (b.IsLocked && !b.IsCocoon), 2);
                yield return TrapSlide("04", VelvetLevel, Theme.Violet, b => b.ClothLeft > 0 || b.FrozenTurns > 0, 2);
                yield return TrapSlide("05", CrateLevel, Theme.Emerald, b => b.ClothLeft > 0 || b.PourLimit > 0, 2);
                File.WriteAllText(Path.Combine(OutputDir, size.Dir, "marks.json"), "{\n" + string.Join(",\n", _marks) + "\n}\n");
            }
        }

        // Пока ловушки целы, рядом идёт яркий налив; первая ловушка — рамка «trap» для сияния на слайде.
        IEnumerator TrapSlide(string name, int level, Theme theme, Func<Bottle, bool> isTrap, int minTraps)
        {
            yield return OpenLevel(level, theme);
            var solution = Solution(level);
            int Traps(LevelState state)
            {
                int count = 0;
                for (int i = 0; i < state.BottleCount; i++)
                    if (isTrap(state[i]))
                        count++;
                return count;
            }
            // Наклонённая бутылка висит над целью и её соседом — ловушки там не должно быть, иначе её загородит.
            bool Clear(LevelState state, Move move)
            {
                var target = Slot(move.To);
                for (int i = 0; i < state.BottleCount; i++)
                {
                    if (!isTrap(state[i]))
                        continue;
                    var trapRect = Slot(i);
                    bool sameRow = Mathf.Abs(trapRect.center.y - target.center.y) < target.height * 0.5f;
                    if (sameRow && Mathf.Abs(trapRect.center.x - target.center.x) < target.width * 1.6f)
                        return false;
                }
                return true;
            }
            int index = Pick(solution, 0, 16, (state, move) => Traps(state) >= minTraps && !isTrap(state[move.From]) &&
                !isTrap(state[move.To]) && state.PourAmount(move) >= 1 && Array.IndexOf(BrightColors, state[move.From].TopColor) >= 0 &&
                Clear(state, move));
            if (index < 0)
                index = Pick(solution, 0, 16, (state, move) => Traps(state) >= minTraps && !isTrap(state[move.From]) &&
                    !isTrap(state[move.To]) && Clear(state, move));
            if (index < 0)
                index = Pick(solution, 0, 14, (state, move) => Traps(state) >= 1);
            Assert.GreaterOrEqual(index, 0, "traps are gone too early on level " + level);
            yield return PlayTo(solution, index);
            var now = _game.Session.State;
            int trap = -1;
            for (int i = 0; i < now.BottleCount && trap < 0; i++)
                if (isTrap(now[i]))
                    trap = i;
            yield return CapturePour(solution[index], name, 0.5f, null, trap >= 0 ? ("trap", Slot(trap)) : default);
        }

        // 06 рейтинг с флагами (игроки придуманы: в тесте Firestore не подключён), 07 меню-мастерская, 08 магазин.
        [UnityTest]
        public IEnumerator MenuScreens()
        {
            var data = PlayerData.Current;
            data.highestUnlocked = 412;
            data.playerName = English ? "Alia" : "Алия";
            data.avatar = "avatar_5";
            for (int i = 0; i < 411; i++)
                data.stars.Add(i % 7 == 0 ? 2 : 3);
            data.Save();
            SceneManager.LoadScene(SceneLoader.MenuScene);
            yield return null;
            yield return Until(() => (_router = FindRouter()) != null, 10f, "menu router");
            _camera = Camera.main;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = 1f;
                canvas.sortingOrder += 30000;
            }
            string[] names = English
                ? new[] { "Honey", "Alisher", "Marta", "Dilnoza", "Lucas", "Igor", "Aigerim", "Kenji", "Sabina", "Omar", "Elif", "Timur" }
                : new[] { "Honey", "Алишер", "Marta", "Dilnoza", "Lucas", "Игорь", "Aigerim", "Kenji", "Сабина", "Omar", "Elif", "Тимур" };
            string[] countries = { "RU", "UZ", "DE", "TJ", "BR", "RU", "KZ", "JP", "TJ", "EG", "TR", "KG" };
            var entries = new List<Leaderboard.Entry>();
            for (int i = 0; i < names.Length; i++)
                entries.Add(new Leaderboard.Entry { uid = "demo" + i, name = names[i], avatar = "avatar_" + (i % 12 + 1),
                    frame = "frame_avatar", country = countries[i], score = 3480 - i * 161, level = 1260 - i * 52 });
            // Нижняя панель в игре уходит в отступ под жестовой полоской; на слайде под ней волна с подписью,
            // поэтому панель оставляем над отступом.
            foreach (var nav in Object.FindObjectsByType<BottleSort.UI.BottomNav>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (_plain)
                    break;
                var navFlags = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(BottleSort.UI.BottomNav).GetField("sinkIntoInset", navFlags).SetValue(nav, 0f);
                typeof(BottleSort.UI.BottomNav).GetField("_lastInset", navFlags).SetValue(nav, -1f);
            }
            foreach (var size in Sizes)
            {
                UseSize(size);
                _router.Show(ScreenId.Menu);
                yield return Frames(2.5f);
                Shot(_plain ? "08" : "07");
                _router.Show(ScreenId.Rating);
                yield return Frames(0.8f);
                var rating = Object.FindAnyObjectByType<BottleSort.UI.RatingScreen>();
                var hidden = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(BottleSort.UI.RatingScreen).GetMethod("Show", hidden, null, new[] { typeof(List<Leaderboard.Entry>) }, null)
                    .Invoke(rating, new object[] { entries });
                ((Component)typeof(BottleSort.UI.RatingScreen).GetField("status", hidden).GetValue(rating)).gameObject.SetActive(false);
                typeof(BottleSort.UI.RatingScreen).GetMethod("RefreshMe", hidden).Invoke(rating, new object[] { 14 });
                yield return Frames(1.2f);
                Shot(_plain ? "07" : "06");
                _router.Show(ScreenId.Shop);
                yield return Frames(1.2f);
                Shot(_plain ? "09" : "08");
                if (!_plain)
                    continue;
                _router.Show(ScreenId.Menu);
                yield return Frames(0.6f);
                _router.ShowPopup(ScreenId.Settings);
                yield return Frames(1f);
                Shot("10");
                _router.ClosePopup(Object.FindAnyObjectByType<BottleSort.UI.SettingsPopup>());
                yield return Frames(0.5f);
            }
        }

        // 7. Меню-мастерская целиком: лампы, аквариум, струя из трубы. Низ меню поднят над волной с подписью.
        [UnityTest]
        public IEnumerator Menu()
        {
            SceneManager.LoadScene(SceneLoader.MenuScene);
            yield return null;
            yield return Until(() => (_router = FindRouter()) != null, 10f, "menu router");
            _camera = Camera.main;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = 1f;
                canvas.sortingOrder += 30000;
            }
            foreach (var size in Sizes)
            {
                UseSize(size);
                yield return Frames(2.5f);
                Shot("07");
            }
        }

        // 1. Обычный уровень в начале партии: бутылка льёт яркий цвет.
        IEnumerator PourSlide()
        {
            yield return OpenLevel(PourLevel, Theme.Navy);
            var solution = Solution(PourLevel);
            // Начало партии, пока бутылки ещё пёстрые. Яркий цвет из открытой бутылки льётся в пустую в нижнем ряду:
            // струя видна на всю высоту, а рука под целью не закрывает соседей.
            float lowerRow = Slot(0).yMax;
            int index = Pick(solution, 2, 10, (state, move) =>
                state[move.To].IsEmpty && state[move.From].HiddenCount == 0 && state.PourAmount(move) >= 2 &&
                Array.IndexOf(BrightColors, state[move.From].TopColor) >= 0 && Slot(move.To).yMin > lowerRow);
            if (index < 0)
                index = Pick(solution, 1, 14, (state, move) =>
                    state.PourAmount(move) >= 2 && Array.IndexOf(BrightColors, state[move.From].TopColor) >= 0);
            if (index < 0)
                index = Pick(solution, 1, 14, (state, move) => state.PourAmount(move) >= 2);
            Assert.GreaterOrEqual(index, 0, "no long pour on level " + PourLevel);
            yield return PlayTo(solution, index);
            yield return CapturePour(solution[index], "01", 0.45f);
        }

        // 2. Ткань: одна бутылка ещё накрыта, со второй ткань как раз слетает вверх.
        IEnumerator ClothSlide()
        {
            yield return OpenLevel(ClothLevel, Theme.Violet);
            var solution = Solution(ClothLevel);
            int index = Pick(solution, 1, 12, (state, move) =>
                state.PourAmount(move) >= 2 && Array.IndexOf(BrightColors, state[move.From].TopColor) >= 0 &&
                CoveredCount(state) >= 2);
            if (index < 0)
                index = Pick(solution, 0, 12, (state, move) => CoveredCount(state) >= 2);
            Assert.GreaterOrEqual(index, 0, "no move with both cloths on level " + ClothLevel);
            yield return PlayTo(solution, index);
            int lifted = -1;
            var state = _game.Session.State;
            for (int i = 0; i < state.BottleCount; i++)
                if (state[i].IsCovered && i != solution[index].From && i != solution[index].To)
                    lifted = i;
            yield return CapturePour(solution[index], "02", 0.5f, () =>
            {
                if (lifted >= 0)
                    View(lifted).PoseClothForPreview(1, 0.66f);
            }, lifted >= 0 ? ("cloth", Slot(lifted)) : default);
        }

        static int CoveredCount(LevelState state)
        {
            int count = 0;
            for (int i = 0; i < state.BottleCount; i++)
                if (state[i].IsCovered)
                    count++;
            return count;
        }

        // 4. Лёд и замок ещё на месте, рядом идёт налив.
        IEnumerator IceSlide()
        {
            yield return OpenLevel(IceLevel, Theme.Navy);
            var solution = Solution(IceLevel);
            int index = Pick(solution, 1, 10, (state, move) =>
                state.PourAmount(move) >= 1 && Array.IndexOf(BrightColors, state[move.From].TopColor) >= 0 &&
                Blocked(state) >= 2);
            if (index < 0)
                index = Pick(solution, 0, 10, (state, move) => Blocked(state) >= 1);
            Assert.GreaterOrEqual(index, 0, "ice and lock are gone too early on level " + IceLevel);
            yield return PlayTo(solution, index);
            yield return CapturePour(solution[index], "04", 0.5f);
        }

        static int Blocked(LevelState state)
        {
            int count = 0;
            for (int i = 0; i < state.BottleCount; i++)
                if (state[i].IsFrozen || state[i].IsLocked)
                    count++;
            return count;
        }

        // 2. Большая колба как запасник: в неё сливают разные цвета, в кадре — налив, после которого в ней 7–8 слоёв.
        IEnumerator FlaskSlide(string name)
        {
            yield return OpenLevel(FlaskLevel, Theme.Violet);
            var state = _game.Session.State;
            int flask = -1;
            for (int i = 0; i < state.BottleCount; i++)
                if (state.IsBigFlask(state[i]))
                    flask = i;
            Assert.GreaterOrEqual(flask, 0, "level " + FlaskLevel + " has no big flask");

            // Сразу сливаем в колбу верхние слои разных цветов: решение уровня залило бы её одним цветом.
            var legal = new List<Move>();
            while (true)
            {
                state = _game.Session.State;
                var store = BestPourInto(state, flask, legal);
                Assert.IsTrue(store.HasValue, "nothing to pour into the flask, it has " + state[flask].Count);
                int after = state[flask].Count + state.PourAmount(store.Value);
                if (after >= state[flask].Capacity - 1)
                {
                    yield return CapturePour(store.Value, name, 0.85f);
                    yield break;
                }
                yield return Play(store.Value);
            }
        }

        // 3. Спасение: зверёк с табличкой HELP! виден целиком, поэтому без струи — бутылка для фигурки уже выбрана и светится.
        IEnumerator RescueSlide(string name, int level)
        {
            yield return OpenLevel(level, Theme.Teal);
            var state = _game.Session.State;
            int figure = -1;
            for (int i = 0; i < state.BottleCount; i++)
                if (state[i].Recipe != null)
                    figure = i;
            Assert.GreaterOrEqual(figure, 0, "level " + level + " has no figure");
            var solution = Solution(level);
            int index = Pick(solution, 0, solution.Count, (s, move) =>
                move.To == figure && s[figure].Count >= 2 && s[figure].Count + s.PourAmount(move) < s[figure].Capacity);
            if (index < 0)
                index = solution.FindIndex(move => move.To == figure);
            yield return PlayTo(solution, index);
            yield return CapturePour(solution[index], name, 0.5f, null, ("figure", Slot(figure)));
        }

        // 4. Бутылки разных форм и скрытые слои. Бутылка выбрана и светится, шаблон дорисует стрелку к цели.
        IEnumerator ShapesSlide(string name, int level)
        {
            yield return OpenLevel(level, Theme.Rose);
            var solution = Solution(level);
            for (int i = 0; i < 2; i++)
                yield return Play(solution[i]);
            yield return Idle();
            Time.timeScale = 1f;
            var move = solution[2];
            Tap(move.From);
            yield return Frames(0.45f);
            Shot(name, ("source", Slot(move.From)), ("target", Slot(move.To)));
        }

        IEnumerator OpenGame()
        {
            SceneManager.LoadScene(SceneLoader.GameScene);
            yield return null;
            yield return Until(() => (_router = FindRouter()) != null, 10f, "router");
            _game = _router.Get<GameScreen>();
            yield return Until(() => _router.Current == _game && !_game.IsBusy, 20f, "first level");
            _camera = Camera.main;
            // Overlay-канвас камера не рисует. Ставим его на камеру и поверх всех спрайтов, как overlay в игре.
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 30000;
            if (!_plain)
                ClearHud();
        }

        // Шапка, подсказка и бустеры прозрачные (не выключены: на них идут корутины), поле растянуто на их место.
        void ClearHud()
        {
            var field = (RectTransform)_game.Field.transform;
            foreach (RectTransform sibling in field.parent)
            {
                if (sibling == field)
                    continue;
                var group = sibling.GetComponent<CanvasGroup>();
                if (group == null)
                    group = sibling.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
            }
            field.offsetMin = new Vector2(16f, 0f);
            field.offsetMax = new Vector2(-16f, 0f);
        }

        IEnumerator OpenLevel(int level, Theme theme)
        {
            Time.timeScale = 1f;
            PlayerData.Current.theme = theme.ToString().ToLowerInvariant();
            PlayerData.Current.highestUnlocked = Mathf.Max(PlayerData.Current.highestUnlocked, level);
            _router.PlayLevel(level);
            yield return null;
            yield return Until(() => _router.Current == _game && !_game.IsBusy && _game.Level == level, 30f, "level " + level);
            HideBanner();
            yield return Frames(1.2f);
            Time.timeScale = FastForward;
        }

        static void HideBanner()
        {
            var stub = GameObject.Find("Banner Stub");
            if (stub != null)
                stub.SetActive(false);
        }

        // Первый ход решения между from и to, который подходит для кадра. Проверяем на копии уровня, ничего не играя.
        int Pick(List<Move> solution, int from, int to, Func<LevelState, Move, bool> fits)
        {
            var state = _game.Session.State.Clone();
            for (int i = 0; i < Mathf.Min(to, solution.Count); i++)
            {
                if (i >= from && fits(state, solution[i]))
                    return i;
                state.Apply(solution[i]);
            }
            return -1;
        }

        IEnumerator PlayTo(List<Move> solution, int index)
        {
            for (int i = 0; i < index; i++)
                yield return Play(solution[i]);
        }

        static Move? BestPourInto(LevelState state, int flask, List<Move> legal)
        {
            state.GetLegalMoves(legal);
            Move? best = null;
            int bestScore = int.MinValue;
            foreach (var move in legal)
            {
                if (move.Kind != MoveKind.Pour || move.To != flask || move.From == flask)
                    continue;
                var source = state[move.From];
                if (source.IsCompleted(state.Unit))
                    continue;
                // Колба должна выйти радугой: по слою, и каждый раз новый цвет.
                int score = -state.PourAmount(move);
                for (int layer = 0; layer < state[flask].Count; layer++)
                    if (state[flask][layer] == source.TopColor)
                        score -= 20;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = move;
                }
            }
            return best;
        }

        IEnumerator Play(Move move)
        {
            yield return Idle();
            int made = _game.Session.MovesMade;
            Tap(move.From);
            Tap(move.To);
            Assert.AreEqual(made + 1, _game.Session.MovesMade, $"move {move} on level {_game.Level}");
        }

        // Налив в кадре: бутылка наклонена, струя идёт, в цели поднялась примерно share новых слоёв.
        IEnumerator CapturePour(Move move, string name, float share, Action beforeShot = null, params (string key, Rect rect)[] extra)
        {
            yield return Idle();
            Time.timeScale = 1f;
            int layers = _game.Session.State.PourAmount(move);
            var source = View(move.From);
            Tap(move.From);
            yield return Frames(0.3f);
            Tap(move.To);
            yield return Frames(PourAnimator.SecondsUntilLevelsMove + layers * BottleView.LayerStepSeconds * share);
            Time.timeScale = 0f;
            yield return null;
            beforeShot?.Invoke();
            var marks = new List<(string, Rect)>
            {
                ("source", Slot(move.From)),
                ("target", Slot(move.To)),
                ("body", BodyRect(source)),
                ("mouth", Point(source.MouthPosition)),
                ("surface", Point(View(move.To).SurfacePosition))
            };
            foreach (var mark in extra)
                if (mark.key != null)
                    marks.Add(mark);
            Shot(name, marks.ToArray());
            Time.timeScale = 1f;
            yield return Idle();
        }

        IEnumerator Idle()
        {
            yield return Until(() => !_game.IsAnimating, 15f, "pours");
        }

        void Tap(int index) => _game.Field.SlotAt(index).OnPointerDown(new PointerEventData(EventSystem.current));

        BottleView View(int index) => ((BottleViewAdapter)_game.Field.SlotAt(index).View).View;

        Rect Slot(int index)
        {
            var corners = new Vector3[4];
            _game.Field.SlotAt(index).Rect.GetWorldCorners(corners);
            return Pixels(corners[0], corners[2]);
        }

        // Видимое стекло наклонённой бутылки, без ореола выбора.
        Rect BodyRect(BottleView view)
        {
            Bounds? bounds = null;
            foreach (var renderer in view.Body.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer.name.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                if (bounds == null)
                    bounds = renderer.bounds;
                else
                {
                    var b = bounds.Value;
                    b.Encapsulate(renderer.bounds);
                    bounds = b;
                }
            }
            return bounds == null ? new Rect() : Pixels(bounds.Value.min, bounds.Value.max);
        }

        Rect Point(Vector3 world) => Pixels(world, world);

        // В пикселях кадра, отсчёт от левого верхнего угла.
        Rect Pixels(Vector3 worldMin, Vector3 worldMax)
        {
            var a = _camera.WorldToScreenPoint(worldMin);
            var b = _camera.WorldToScreenPoint(worldMax);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), _size.Height - Mathf.Max(a.y, b.y), Mathf.Max(a.x, b.x), _size.Height - Mathf.Min(a.y, b.y));
        }

        void UseSize(Size size)
        {
            _size = size;
            if (_target != null)
            {
                _camera.targetTexture = null;
                _target.Release();
            }
            _target = new RenderTexture(size.Width, size.Height, 24);
            _camera.targetTexture = _target;
            float bottom = size.Bottom / (float)size.Height;
            float top = size.Top / (float)size.Height;
            SafeAreaFitter.Simulated = new Rect(0f, Screen.height * bottom, Screen.width, Screen.height * (1f - top - bottom));
        }

        void Shot(string name, params (string key, Rect rect)[] marks)
        {
            HideBanner();
            // «Цвет собран» и прочие всплывашки закрыли бы поле.
            foreach (var toast in Object.FindObjectsByType<Toast>(FindObjectsSortMode.None))
                toast.HideNow();
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _target;
            var texture = new Texture2D(_size.Width, _size.Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, _size.Width, _size.Height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            string dir = Path.Combine(OutputDir, _size.Dir);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), texture.EncodeToPNG());
            Object.Destroy(texture);

            _slideMarks.Clear();
            foreach (var (key, rect) in marks)
                _slideMarks.Add(string.Format(CultureInfo.InvariantCulture, "\"{0}\": [{1:0}, {2:0}, {3:0}, {4:0}]",
                    key, rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            _marks.Add($"  \"{name}\": {{ {string.Join(", ", _slideMarks)} }}");
            Debug.Log($"[Store] {_size.Dir}/{name} level {(_game != null ? _game.Level : 0)}");
        }

        static IEnumerator Frames(float seconds)
        {
            int count = Mathf.CeilToInt(seconds * 60f);
            for (int i = 0; i < count; i++)
                yield return null;
        }

        static IEnumerator Until(Func<bool> condition, float seconds, string what)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail("Timed out waiting for " + what);
                yield return null;
            }
        }

        static List<Move> Solution(int level)
        {
            var task = LevelLoader.Get(level);
            Assert.IsTrue(task.IsCompleted, "level is loaded");
            return task.Result.Solution;
        }

        // Цвета тем лежат в закрытом массиве BackgroundView; на время съёмки подменяем их и потом возвращаем.
        void BrightenThemes()
        {
            var field = typeof(BackgroundView).GetField("Themes", BindingFlags.NonPublic | BindingFlags.Static);
            var type = typeof(BackgroundView).GetNestedType("ThemeColors", BindingFlags.NonPublic);
            _themes = (Array)field.GetValue(null);
            _originalThemes = new object[_themes.Length];
            for (int i = 0; i < _themes.Length; i++)
                _originalThemes[i] = _themes.GetValue(i);
            foreach (var (theme, center, middle, edge, halo, spark) in BrightThemes)
            {
                ColorUtility.TryParseHtmlString(spark, out var sparkGlow);
                sparkGlow.a = 0.85f;
                _themes.SetValue(Activator.CreateInstance(type, center, middle, edge, halo, sparkGlow), (int)theme);
            }
        }

        static ScreenRouter FindRouter()
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            return router != null && router.gameObject.scene == SceneManager.GetActiveScene() ? router : null;
        }
    }
}
