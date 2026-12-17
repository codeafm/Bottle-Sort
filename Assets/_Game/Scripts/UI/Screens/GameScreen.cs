using System.Collections.Generic;
using System.Threading.Tasks;
using BottleSort.Core;
using BottleSort.Gameplay;
using BottleSort.Services;
using UnityEngine;

namespace BottleSort.UI
{
    // Игровой экран. Ходы идут прямо в GameSession / TutorialGuide, ядро меняется сразу,
    // а картинка догоняет его через PourAnimator. Пока бутылка летит или в неё льют, её не трогаем;
    // остальные бутылки можно брать — правила это не ломает, потому что ход уже применён.
    public sealed partial class GameScreen : UiScreen
    {
        const float WinDelay = 0.8f;

        [SerializeField] GameHud hud;
        [SerializeField] BottleField field;
        [SerializeField] BoosterButton[] boosters;
        [SerializeField] TutorialDirector tutorial;
        [SerializeField] Toast toast;
        [SerializeField] FeatureCard featureCard;
        [SerializeField] GameSettingsMenu settingsMenu;

        int _level = 1;
        int _loadVersion;
        GeneratedLevel _generated;
        GameSession _session;
        TutorialGuide _guide;
        int _selected = -1;
        int _hintTarget = -1;
        bool _ready;
        bool _hintPending;
        bool _finished;
        bool _winScheduled;

        sealed class ActivePour
        {
            public Move Move;
            public MoveOutcome Outcome;
            public MoveChanges Changes;
            public BottleView Source;
            public BottleView Target;
        }

        // Что ход поменял у бутылок, кроме слоёв: события об этом уходят, когда налив закончился.
        sealed class MoveChanges
        {
            public readonly List<int> Unlocked = new List<int>();
            public readonly List<(int bottle, int layers)> Revealed = new List<(int bottle, int layers)>();
            public readonly List<int> Defused = new List<int>();
            public readonly List<int> Exploded = new List<int>();
            public readonly List<(int first, int second)> ChainsBroken = new List<(int first, int second)>();
        }

        PourAnimator _pour;
        readonly List<ActivePour> _active = new List<ActivePour>();
        // Сколько переливаний сейчас идёт с участием бутылки: в одну цель можно лить из нескольких подряд
        readonly Dictionary<int, int> _pouring = new Dictionary<int, int>();

        public override ScreenId Id => ScreenId.Game;
        public override Theme? BackdropTheme => LevelPlan.PlayerTheme ?? LevelPlan.ThemeOf(_level);
        public int Level => _level;
        public int Selected => _selected;
        public BottleField Field => field;

        // Шапка как у 24-го уровня из макета; само поле в редакторе рисует FieldPreview.
        public override void FillForEditor()
        {
            hud.SetLevel(24);
            hud.SetProgress(0, 6, false);
            hud.SetMoves(0, true);
            hud.SetStars(3);
        }
        public bool IsBusy => !_ready || _finished;
        public bool IsAnimating => _active.Count > 0;
        public GameSession Session => _session;

        void Awake()
        {
            hud.Home.onClick.AddListener(() => Router.Show(ScreenId.Menu));
            field.BottleTapped += OnBottleTapped;
            foreach (var button in boosters)
                button.Pressed += OnBooster;
            _pour = new GameObject("Pour Animator").AddComponent<PourAnimator>();
            _pour.StreamStarted += OnStreamStarted;
        }

        void OnDestroy()
        {
            if (_pour != null)
                Destroy(_pour.gameObject);
        }

        public void Prepare(int level)
        {
            _level = Mathf.Max(1, level);
        }

        protected override void OnOpen()
        {
            StartLevel(_level);
        }

        protected override void OnClose()
        {
            SkipPours();
            tutorial.Stop();
            toast.HideNow();
            if (featureCard != null)
                featureCard.HideNow();
        }

        public override bool OnBack()
        {
            if (settingsMenu != null && settingsMenu.IsOpen)
            {
                settingsMenu.SetOpen(false);
                return true;
            }
            Router.Show(ScreenId.Menu);
            return true;
        }

        public void SetInfo(string text) => hud.SetInfo(text);

        async void StartLevel(int level)
        {
            int version = ++_loadVersion;
            SkipPours();
            _ready = false;
            _finished = false;
            _winScheduled = false;
            _selected = -1;
            _hintTarget = -1;
            hud.SetLevel(level);
            hud.ShowInfo(false);
            hud.SetInfo(Loc.Get("hud_loading"), false);
            RefreshBoosters();

            GeneratedLevel generated;
            try
            {
                generated = await LevelLoader.Get(level);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                toast.ShowKey("toast_level_failed", 3f);
                return;
            }

            if (version != _loadVersion || !IsOpen)
                return;
            Begin(generated);
            LevelLoader.Preload(level + 1);
        }

        void Begin(GeneratedLevel generated)
        {
            _generated = generated;
            _session = generated.CreateSession();
            _guide = generated.IsTutorial ? HandmadeLevels.CreateGuide(generated, _session) : null;
            int number = generated.Spec.Number;
            RescueCat.CurrentHero = RescueCast.IsRescue(number) ? RescueCast.CharacterOf(number) : RescueCast.Mascot;
            // Ткань и ящик чередуются: на чётных уровнях та же ловушка — деревянный ящик.
            BottleSort.Gameplay.TrapArt.CrateMode = number % 2 == 0;
            // Лёд и каменное кольцо тоже чередуются: каждый третий уровень со льдом — камень.
            BottleSort.Gameplay.TrapArt.StoneMode = number % 3 == 0;
            field.Build(_session.State);
            tutorial.SetHandScale(field.Scale / 2.5f);
            _ready = true;

            hud.ShowInfo(generated.IsTutorial);
            hud.SetInfo(DefaultInfo(), false);
            RefreshHud(false);
            RefreshBoosters();
            if (_guide != null)
                tutorial.Begin(this, _level, _guide);
            else
                tutorial.Stop();
            OnAttemptStarted(newLevel: true);
            ShowFeatureCard(generated);
        }

        // Первая встреча с фишкой: карточка с правилом, бутылка с ней подсвечена, рука показывает на неё
        void ShowFeatureCard(GeneratedLevel generated)
        {
            if (featureCard == null || _guide != null)
                return;
            var data = PlayerData.Current;
            FeatureCard.MarkKnownFeatures(data);
            if (!FeatureCard.TryPickNew(generated, data, out string feature, out int bottle))
                return;
            data.seenFeatures.Add(feature);
            data.Save();

            var slot = field.SlotAt(bottle);
            if (slot != null)
            {
                slot.View.SetGlow(BottleGlow.Hint);
                tutorial.PointAt(slot.HandAnchor != null ? slot.HandAnchor : slot.Rect);
            }
            featureCard.Show(feature, () =>
            {
                tutorial.HidePointer();
                if (slot != null && _selected != bottle)
                    slot.View.SetGlow(BottleGlow.None);
            });
        }

        string DefaultInfo()
        {
            switch (LevelPlan.TypeOf(_level))
            {
                case LevelType.Special: return Loc.Get("info_special");
                case LevelType.BigFlask: return Loc.Format("info_flask", _session.State.Unit * 2);
                case LevelType.Rescue: return Loc.Get("info_rescue");
                case LevelType.Boss:
                case LevelType.ChapterBoss: return Loc.Get("info_boss");
            }
            foreach (var bottle in _session.State.Bottles)
                if (bottle.HiddenCount > 0)
                    return Loc.Get("info_hidden");
            return Loc.Get("info_normal");
        }

        void RefreshHud(bool animated = true)
        {
            var state = _session.State;
            hud.SetProgress(CollectedColors(state), state.CountColors(), animated);
            hud.SetMoves(_session.MovesMade, !_session.IsTutorial);
            hud.SetMovesLeft(_session.HasMoveLimit, _session.MoveLimit - _session.MovesMade);
            hud.SetStars(_session.Stars);
            // В браузере фоновых потоков нет: там подсказку ищем только по нажатию, иначе каждый ход подтормаживал бы.
            if (!Services.WebPlatform.IsWeb)
                PrepareHint();
        }

        // Подсказку считаем заранее, пока игрок думает: на сложных уровнях поиск хода идёт секунду-две,
        // и если начинать его по нажатию, кнопка кажется мёртвой.
        Task<Move?> _hintTask;
        string _hintKey;

        void PrepareHint()
        {
            if (_session == null || _finished)
                return;
            var snapshot = _session.State.Clone();
            string key = LevelDatabase.EncodeBottles(snapshot);
            if (key == _hintKey && _hintTask != null)
                return;
            _hintKey = key;
#if UNITY_WEBGL && !UNITY_EDITOR
            _hintTask = Task.FromResult(Solver.Hint(snapshot, SolverOptions.Quick(20_000)));
#else
            _hintTask = Task.Run(() => Solver.Hint(snapshot, SolverOptions.Quick(60_000)));
#endif
        }

        // Фигурка засчитывает каждый налитый по рецепту цвет, а не «одноцветную бутылку»
        public static int CollectedColors(LevelState state)
        {
            int count = 0;
            foreach (var bottle in state.Bottles)
                count += bottle.Recipe != null ? bottle.Count / state.Unit : bottle.IsCompleted(state.Unit) ? 1 : 0;
            return count;
        }

        void RefreshBoosters()
        {
            var data = PlayerData.Current;
            bool tutorialLevel = HandmadeLevels.IsTutorial(_level);
            foreach (var button in boosters)
            {
                if (tutorialLevel)
                {
                    button.SetVisible(false);
                    continue;
                }
                if (!LevelPlan.BoosterUnlocked(button.Kind, _level))
                {
                    button.SetLocked(LevelPlan.BoosterUnlockLevel(button.Kind));
                    continue;
                }
                button.SetVisible(true);
                switch (button.Kind)
                {
                    case Booster.Undo: button.SetCount(data.undoCount); break;
                    case Booster.Hint: button.SetCount(data.hintCount); break;
                    case Booster.ExtraBottle: button.SetCount(data.extraBottleCount); break;
                    default: button.SetCount(-1); break;
                }
            }
        }

        void OnBottleTapped(int index)
        {
            if (IsBusy || !CanTouch(index) || (featureCard != null && featureCard.IsOpen))
                return;
            tutorial.OnTap();
            var state = _session.State;

            if (_selected < 0)
            {
                var selectError = state.CheckSelection(index);
                if (selectError != MoveError.None)
                {
                    RejectSelection(index, selectError);
                    return;
                }
                if (!tutorial.CanSelect(index))
                {
                    tutorial.OnIgnoredTap();
                    return;
                }
                Select(index);
                return;
            }

            if (index == _selected)
            {
                Deselect();
                UiFeedback.Play(UiSound.Deselect);
                Haptics.Rigid(0.5f);
                return;
            }

            var move = Move.Pour(_selected, index);
            var before = _session.State.Clone();
            MoveOutcome outcome;
            var error = _guide != null ? _guide.TryMove(move, out outcome) : _session.TryMove(move, out outcome);
            if (error == MoveError.NotRecommended)
            {
                tutorial.OnIgnoredTap();
                return;
            }
            if (error != MoveError.None)
            {
                field.SlotAt(index).Shake();
                GameEvents.RaiseInvalidMove(error);
                Deselect();
                if (_guide == null && (error == MoveError.TargetLocked || error == MoveError.TargetFrozen || error == MoveError.TargetCovered))
                    ShowBlockedToast(index, error);
                else if (_guide == null && error == MoveError.TargetRejectsColor && state[index].Recipe != null)
                    ShowFigureNeeds(state[index]);
                tutorial.OnMistake(error);
                return;
            }

            Deselect();
            AfterMove(move, outcome, CompareBottles(before));
        }

        // Летящую бутылку не трогаем. В ту, куда льётся струя, доливать можно сразу, а выбрать её — когда струя кончится.
        bool CanTouch(int index)
        {
            if (!_pouring.ContainsKey(index))
                return true;
            var view = WorldViewAt(index);
            if (view == null || _pour.IsMoving(view))
                return false;
            return _selected >= 0 || !_pour.IsReceiving(view);
        }

        void MarkPouring(int index, int delta)
        {
            _pouring.TryGetValue(index, out int count);
            count += delta;
            if (count > 0)
                _pouring[index] = count;
            else
                _pouring.Remove(index);
        }

        MoveChanges CompareBottles(LevelState before)
        {
            var state = _session.State;
            var changes = new MoveChanges();
            for (int i = 0; i < before.BottleCount; i++)
            {
                if (before[i].FrozenTurns != state[i].FrozenTurns)
                    GameEvents.RaiseIceChanged(i, state[i].FrozenTurns);
                if (before[i].IsLocked && !state[i].IsLocked)
                    changes.Unlocked.Add(i);
                if (before[i].HiddenCount > state[i].HiddenCount)
                    changes.Revealed.Add((i, before[i].HiddenCount - state[i].HiddenCount));
                if (state[i].Exploded && !before[i].Exploded)
                    changes.Exploded.Add(i);
                else if (before[i].Fuse > 0 && state[i].Fuse == 0)
                    changes.Defused.Add(i);
                else if (before[i].Fuse != state[i].Fuse)
                    GameEvents.RaiseBombTicked(i, state[i].Fuse);
                if (before.IsChained(i) && !state.IsChained(i))
                {
                    int partner = PartnerOf(state, i);
                    if (partner > i || partner < 0)
                        changes.ChainsBroken.Add((i, partner));
                }
            }
            return changes;
        }

        static int PartnerOf(LevelState state, int index)
        {
            for (int i = 0; i < state.BottleCount; i++)
                if (i != index && state[i].Chain == state[index].Chain)
                    return i;
            return -1;
        }

        void AfterMove(Move move, MoveOutcome outcome, MoveChanges changes)
        {
            hud.SetMoves(_session.MovesMade, !_session.IsTutorial);
            hud.SetMovesLeft(_session.HasMoveLimit, _session.MoveLimit - _session.MovesMade);
            hud.SetStars(_session.Stars);
            // Лёд тает с каждым ходом сразу, а замки и галочки — когда налив закончится.
            MeltIdleIce();
            tutorial.OnMove(move, outcome);

            if (_session.IsWon)
                _finished = true;
            else if (_session.IsBombExploded)
                OnBombExploded();
            else if (_session.IsOutOfMoves)
                OnOutOfMoves();
            else
                CheckNoMoves();

            if (!StartPour(move, outcome, changes))
            {
                GameEvents.RaisePourStarted(move, outcome);
                FinishMove(move, outcome, changes);
            }
        }

        bool StartPour(Move move, MoveOutcome outcome, MoveChanges changes)
        {
            var source = WorldViewAt(move.From);
            var target = WorldViewAt(move.To);
            if (move.Kind != MoveKind.Pour || source == null || target == null)
                return false;

            var pour = new ActivePour { Move = move, Outcome = outcome, Changes = changes, Source = source, Target = target };
            _active.Add(pour);
            MarkPouring(move.From, 1);
            MarkPouring(move.To, 1);
            var state = _session.State;
            _pour.Play(source, target, state[move.From], state[move.To], () => OnPourFinished(pour));
            return true;
        }

        void OnStreamStarted(BottleView source, BottleView target)
        {
            foreach (var pour in _active)
            {
                if (pour.Source != source || pour.Target != target)
                    continue;
                GameEvents.RaisePourStarted(pour.Move, pour.Outcome);
                return;
            }
        }

        void OnPourFinished(ActivePour pour)
        {
            _active.Remove(pour);
            MarkPouring(pour.Move.From, -1);
            MarkPouring(pour.Move.To, -1);
            GameEvents.RaisePourFinished(pour.Move, pour.Outcome);
            FinishMove(pour.Move, pour.Outcome, pour.Changes);
        }

        void FinishMove(Move move, MoveOutcome outcome, MoveChanges changes)
        {
            var state = _session.State;
            for (int i = 0; i < field.Slots.Count && i < state.BottleCount; i++)
                if (!_pouring.ContainsKey(i))
                    SyncSlot(i, true);
            RefreshHud();

            // В фигурку цвета идут по рецепту, и «собрана» она только целиком — тогда котик выпрыгивает
            var target = move.Kind == MoveKind.Pour ? state[move.To] : null;
            if (target != null && target.Recipe != null)
            {
                if (target.IsFull)
                {
                    GameEvents.RaiseBottleCompleted(move.To, outcome.Color);
                    if (_guide == null)
                        toast.ShowKey("toast_rescued", 1.6f);
                }
            }
            else if (outcome.CompletedBottle)
            {
                int completed = state[move.To].IsCompleted(state.Unit) ? move.To : move.From;
                GameEvents.RaiseBottleCompleted(completed, outcome.Color);
                if (_guide == null)
                    toast.Show(Loc.Format("toast_color_done", Loc.Get("color_" + outcome.Color)));
            }
            foreach (int bottle in changes.Unlocked)
                GameEvents.RaiseBottleUnlocked(bottle);
            // Ткань сдёргивают со свистом, а не со щелчком замка
            if (outcome.UncoveredAny)
            {
                UiFeedback.Play(UiSound.Whoosh, 0.8f);
                Haptics.Impact(HapticStrength.Medium);
            }
            foreach (var (bottle, layers) in changes.Revealed)
                GameEvents.RaiseHiddenRevealed(bottle, layers);
            foreach (int bottle in changes.Defused)
            {
                WorldViewAt(bottle)?.PlayBombDefused();
                GameEvents.RaiseBombDefused(bottle);
            }
            foreach (var (first, second) in changes.ChainsBroken)
            {
                WorldViewAt(first)?.PlayChainBroken();
                WorldViewAt(second)?.PlayChainBroken();
                GameEvents.RaiseChainBroken(first, second);
            }
            foreach (int bottle in changes.Exploded)
            {
                WorldViewAt(bottle)?.PlayBombExploded();
                GameEvents.RaiseBombExploded(bottle);
            }

            if (_guide == null)
            {
                if (outcome.DefusedAny)
                    toast.ShowKey("toast_defused", 1.5f);
                else if (changes.ChainsBroken.Count > 0)
                    toast.ShowKey("toast_chain_broken", 1.5f);
                else if (outcome.UncoveredAny)
                    toast.ShowKey("toast_uncovered", 1.5f);
                else if (outcome.UnlockedAny)
                    toast.ShowKey("toast_unlocked", 1.5f);
                else if (outcome.ThawedAny && !outcome.CompletedBottle)
                    toast.ShowKey("toast_thawed", 1.3f);
            }

            TryScheduleWin();
        }

        // Победа — только когда долита последняя бутылка и котик успел выпрыгнуть из фигурки.
        void TryScheduleWin()
        {
            if (!_finished || _winScheduled || _active.Count > 0 || !_session.IsWon)
                return;
            _winScheduled = true;
            float rescue = 0f;
            for (int i = 0; i < field.Slots.Count; i++)
            {
                var view = WorldViewAt(i);
                if (view != null)
                    rescue = Mathf.Max(rescue, view.RescueTimeLeft + 0.3f);
            }
            Tweens.Delay(this, "win", Mathf.Max(WinDelay, rescue), ShowWin);
        }

        void SyncSlot(int index, bool animated)
        {
            var slot = field.SlotAt(index);
            var bottle = _session.State[index];
            bool completed = BottleField.LooksCompleted(bottle, _session.State.Unit);
            slot.View.Show(bottle, _session.State.Unit);
            WorldViewAt(index)?.SetChained(_session.State.IsChained(index), _session.State[index].Chain);
            slot.View.SetCompleted(completed, animated);
            slot.SetDone(completed, animated);
        }

        void MeltIdleIce()
        {
            var state = _session.State;
            for (int i = 0; i < field.Slots.Count && i < state.BottleCount; i++)
                if (!_pouring.ContainsKey(i))
                    WorldViewAt(i)?.SetFrozen(state[i].FrozenTurns);
        }

        BottleView WorldViewAt(int index) => (field.SlotAt(index)?.View as BottleViewAdapter)?.View;

        // Отмена, «Заново», подсказка и +бутылка не ждут анимацию: доигрываем её мгновенно и рисуем поле по ядру.
        void SkipPours()
        {
            if (_active.Count == 0)
                return;
            _pour.SkipAll();
            _active.Clear();
            _pouring.Clear();
            if (_session != null)
                field.Refresh(_session.State, false);
        }

        void RejectSelection(int index, MoveError error)
        {
            // Из фигурки не выливают: трясём её и говорим, что делать.
            if (error == MoveError.SourceNoPourOut)
            {
                field.SlotAt(index).Shake();
                GameEvents.RaiseInvalidMove(error);
                if (_guide == null)
                    toast.ShowKey("toast_figure_no_pour", 1.8f);
                return;
            }
            if (error == MoveError.SourceChained)
            {
                field.SlotAt(index).Shake();
                GameEvents.RaiseInvalidMove(error);
                if (_guide == null)
                    toast.ShowKey("toast_chained", 1.8f);
                return;
            }
            // Пустая или уже собранная бутылка без выбора — просто ничего не происходит.
            if (error != MoveError.SourceLocked && error != MoveError.SourceFrozen && error != MoveError.SourceCovered)
                return;
            field.SlotAt(index).Shake();
            GameEvents.RaiseInvalidMove(error);
            if (_guide == null)
                ShowBlockedToast(index, error);
            else
                _guide.ReportMistake(error);
        }

        void ShowFigureNeeds(Bottle figure)
        {
            if (figure.Count < figure.Recipe.Length)
                toast.Show(Loc.Format("toast_figure_needs", Loc.Get("color_" + figure.Recipe[figure.Count])), 1.6f);
        }

        void ShowBlockedToast(int index, MoveError error)
        {
            var bottle = _session.State[index];
            if (error == MoveError.SourceLocked || error == MoveError.TargetLocked)
                toast.ShowKey("toast_locked");
            else if (error == MoveError.SourceCovered || error == MoveError.TargetCovered)
                toast.Show(Loc.Format("toast_covered", bottle.ClothLeft));
            else
                toast.Show(Loc.Format("toast_frozen", bottle.FrozenTurns));
        }

        void Select(int index)
        {
            _selected = index;
            var slot = field.SlotAt(index);
            slot.SetLifted(true);
            slot.View.SetGlow(BottleGlow.Selected);
            UiFeedback.Play(UiSound.Select);
            Haptics.Rigid(0.75f);
            tutorial.OnSelectionChanged();
        }

        void Deselect()
        {
            if (_selected >= 0)
            {
                var slot = field.SlotAt(_selected);
                slot.SetLifted(false);
                slot.View.SetGlow(BottleGlow.None);
            }
            if (_hintTarget >= 0)
                field.SlotAt(_hintTarget)?.View.SetGlow(BottleGlow.None);
            _selected = -1;
            _hintTarget = -1;
            tutorial.OnSelectionChanged();
        }

        void OnBooster(Booster booster)
        {
            if (IsBusy || _hintPending)
                return;
            switch (booster)
            {
                case Booster.Undo: Undo(); break;
                case Booster.Restart: Restart(); break;
                case Booster.Hint: Hint(); break;
                case Booster.ExtraBottle: AddBottle(); break;
            }
        }

        void Undo()
        {
            if (!_session.CanUndo)
            {
                toast.ShowKey("toast_nothing_to_undo", 1.2f);
                return;
            }
            var data = PlayerData.Current;
            if (data.undoCount <= 0)
            {
                OfferForAd(Booster.Undo);
                return;
            }

            SkipPours();
            Deselect();
            if (_guide != null) _guide.Undo(); else _session.Undo();
            data.undoCount--;
            data.Save();
            GameEvents.RaiseUndoUsed();
            // Бутылка от бустера переживает отмену, так что число бутылок не меняется.
            field.Refresh(_session.State, false);
            RefreshHud();
            RefreshBoosters();
            tutorial.OnUndoOrRestart();
        }

        void Restart()
        {
            SkipPours();
            Deselect();
            if (_guide != null) _guide.Restart(); else _session.Restart();
            OnAttemptStarted(newLevel: false);
            GameEvents.RaiseRestartUsed();
            field.Build(_session.State);
            hud.SetInfo(DefaultInfo());
            RefreshHud();
            tutorial.OnUndoOrRestart();
        }

        async void Hint()
        {
            var data = PlayerData.Current;
            if (data.hintCount <= 0)
            {
                OfferForAd(Booster.Hint);
                return;
            }

            // Подсказка уже на поле — повторное нажатие не тратит новую, а просто напоминает, куда лить.
            if (_hintTarget >= 0 && _selected >= 0)
            {
                field.SlotAt(_hintTarget)?.View.SetGlow(BottleGlow.Hint);
                field.SlotAt(_selected)?.View.Shake();
                return;
            }

            PrepareHint();
            var task = _hintTask;
            var session = _session;
            if (!task.IsCompleted)
            {
                _hintPending = true;
                toast.ShowKey("toast_hint_thinking", 1f);
            }
            Move? hint = null;
            try
            {
                hint = await task;
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("[Hint] " + error.Message);
            }
            _hintPending = false;
            if (session != _session || IsBusy)
                return;
            // Солвер не нашёл решения (позиция уже не решается или не хватило бюджета) — покажем хотя бы разумный ход.
            hint = hint ?? FallbackHint(_session.State);
            if (!hint.HasValue)
            {
                CheckNoMoves();
                return;
            }

            data.hintCount--;
            data.Save();
            RefreshBoosters();
            SkipPours();
            Deselect();
            Select(hint.Value.From);
            GameEvents.RaiseHintShown(hint.Value);
            _hintTarget = hint.Value.To;
            field.SlotAt(_hintTarget).View.SetGlow(BottleGlow.Hint);
        }

        static Move? FallbackHint(LevelState state)
        {
            var moves = new List<Move>();
            state.GetLegalMoves(moves);
            moves.RemoveAll(move => move.Kind != MoveKind.Pour);
            foreach (var move in moves)
                if (DifficultyAnalyzer.IsGoodMove(state, move))
                    return move;
            return moves.Count > 0 ? moves[0] : (Move?)null;
        }

        void AddBottle()
        {
            if (_generated.Spec.BigFlask)
            {
                toast.ShowKey("toast_flask_helps", 1.3f);
                return;
            }
            if (_session.ExtraBottleUsed)
            {
                toast.ShowKey("toast_bottle_already", 1.2f);
                return;
            }
            var data = PlayerData.Current;
            if (data.extraBottleCount <= 0)
            {
                OfferForAd(Booster.ExtraBottle);
                return;
            }
            if (!_session.AddBottle())
                return;
            data.extraBottleCount--;
            data.Save();
            GameEvents.RaiseExtraBottleAdded();
            SkipPours();
            Deselect();
            field.Build(_session.State);
            RefreshHud();
            RefreshBoosters();
        }

        // Как в макете: когда бустеры кончились, бейдж «AD» — смотришь рекламу и получаешь один.
        void OfferForAd(Booster booster)
        {
            if (!AdLoadingHint.Check(toast))
                return;
            string placement = booster == Booster.Undo ? "Отмена хода за рекламу"
                : booster == Booster.Hint ? "Подсказка за рекламу"
                : "+Бутылка за рекламу";
            RewardedAds.Show(placement, watched =>
            {
                if (!watched)
                    return;
                var data = PlayerData.Current;
                switch (booster)
                {
                    case Booster.Undo: data.undoCount++; toast.ShowKey("toast_ad_undo", 1.5f); break;
                    case Booster.Hint: data.hintCount++; toast.ShowKey("toast_ad_hint", 1.5f); break;
                    default: data.extraBottleCount++; toast.ShowKey("toast_ad_bottle", 1.5f); break;
                }
                data.Save();
                RefreshBoosters();
                // За подсказку смотрели рекламу — сразу её и показываем, второй раз нажимать не нужно.
                if (booster == Booster.Hint)
                    Hint();
            });
        }

        void ShowWin()
        {
            var data = PlayerData.Current;
            int stars = _session.Stars;
            int previousStars = data.StarsOf(_level);
            int reward = LevelPlan.Reward(_level, stars);
            // Переигровка доплачивает только разницу за новые звёзды.
            if (previousStars > 0)
                reward = stars > previousStars ? reward - LevelPlan.Reward(_level, previousStars) : 0;

            data.RecordWin(_level, stars);
            data.AddCoins(reward);
            GameEvents.RaiseLevelWon(_level, stars);
            Analytics.LevelWon(_level, stars, _session.MovesMade, reward, _session.IsTutorial);

            var result = new WinResult
            {
                Level = _level,
                Stars = stars,
                Moves = _session.MovesMade,
                Reward = reward,
                IsTutorial = _session.IsTutorial,
                IsBest = stars > previousStars && previousStars > 0
            };
            Router.Get<WinScreen>().Setup(result);
            Router.Show(ScreenId.Win);
        }

        public static string ErrorKey(MoveError error)
        {
            switch (error)
            {
                case MoveError.TargetFull: return "err_full";
                case MoveError.ColorMismatch: return "err_color";
                case MoveError.TargetRejectsColor: return "err_tint";
                case MoveError.TargetLocked:
                case MoveError.SourceLocked: return "err_locked";
                case MoveError.TargetFrozen:
                case MoveError.SourceFrozen: return "err_frozen";
                case MoveError.TargetCovered:
                case MoveError.SourceCovered: return "err_covered";
                case MoveError.SourceChained: return "err_chained";
                default: return null;
            }
        }
    }
}
