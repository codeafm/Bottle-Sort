using System.Collections.Generic;
using BottleSort.Core;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Карта «Путешествие»: стеклянная трубка снизу вверх наливается по мере прохождения,
    // каждые 5 уровней награда (выдаётся сама при входе на карту), у начала главы — её карточка, выше облака.
    // Строк сотни, поэтому на экране живут только видимые, остальные берутся из пула при прокрутке.
    public sealed class LevelMapScreen : UiScreen
    {
        const float BottomPadding = 120f;
        const float CardHeight = 620f;
        const float RowStep = 210f;
        const float CloudsHeight = 560f;
        const float VisibleMargin = 500f;
        // Текущий уровень при открытии стоит на этой доле высоты видимой части снизу
        const float CurrentAt = 0.35f;

        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text totalStars;
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform content;
        [SerializeField] RectTransform tube;
        [SerializeField] RectTransform tubeFill;
        [SerializeField] RectTransform rowsLayer;
        [SerializeField] RectTransform cardsLayer;
        [SerializeField] RectTransform clouds;
        [SerializeField] JourneyRow rowTemplate;
        [SerializeField] JourneyChapter cardTemplate;
        [SerializeField] Toast toast;

        struct Item
        {
            public bool IsCard;
            public int Chapter;
            public int Level;
            public float Y;
        }

        readonly List<Item> _items = new List<Item>();
        // Уровень и высота: по ним считается, докуда налита трубка
        readonly List<Vector2> _anchors = new List<Vector2>();
        readonly Dictionary<int, Component> _shown = new Dictionary<int, Component>();
        readonly Stack<JourneyRow> _freeRows = new Stack<JourneyRow>();
        readonly Stack<JourneyChapter> _freeCards = new Stack<JourneyChapter>();
        float _height;

        public override ScreenId Id => ScreenId.Levels;
        public override Theme? BackdropTheme => LevelPlan.ThemeOf(PlayerData.Current.highestUnlocked);

        void Awake()
        {
            closeButton.onClick.AddListener(() => Router.Show(ScreenId.Menu));
            scroll.onValueChanged.AddListener(_ => RefreshVisible());
            rowTemplate.gameObject.SetActive(false);
            cardTemplate.gameObject.SetActive(false);
        }

        public override void FillForEditor() => Build();

        public override bool OnBack()
        {
            Router.Show(ScreenId.Menu);
            return true;
        }

        protected override void OnOpen()
        {
            // Награды за пройденные уровни выдаём при входе на карту одним окном, отдельных кнопок нет
            var reward = Journey.CollectAll(PlayerData.Current);
            Build();
            if (reward.IsEmpty)
                return;
            Haptics.Success();
            var popup = Router.Get<RewardPopup>();
            popup.Setup("journey_reward_title", "journey_reward_text", reward, "chest_ok", null);
            Router.ShowPopup(ScreenId.Reward);
            UiFeedback.Play(UiSound.Reward);
        }

        void Build()
        {
            var data = PlayerData.Current;
            totalStars.text = Loc.Number(data.TotalStars);
            ReleaseAll();
            Layout(LevelPlan.ChapterOf(data.highestUnlocked) + 1);

            content.sizeDelta = new Vector2(content.sizeDelta.x, _height);
            float bottom = _anchors[0].y;
            float top = _items[_items.Count - 1].Y + RowStep * 0.6f;
            PlaceFromBottom(tube, bottom);
            tube.sizeDelta = new Vector2(tube.sizeDelta.x, top - bottom);
            float progress = HeightAt(data.highestUnlocked - 1);
            tubeFill.sizeDelta = new Vector2(tubeFill.sizeDelta.x, Mathf.Max(0f, progress - bottom));
            PlaceFromBottom(clouds, top);

            Canvas.ForceUpdateCanvases();
            float viewport = scroll.viewport.rect.height;
            float offset = _height - progress - viewport * (1f - CurrentAt);
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offset / Mathf.Max(1f, _height - viewport));
            RefreshVisible();
        }

        void Layout(int lastChapter)
        {
            _items.Clear();
            _anchors.Clear();
            float y = BottomPadding + CardHeight * 0.5f;
            for (int chapter = 1; chapter <= lastChapter; chapter++)
            {
                int first = LevelSchedule.ChapterStart(chapter);
                int last = LevelPlan.ChapterEnd(chapter);
                _items.Add(new Item { IsCard = true, Chapter = chapter, Level = first, Y = y });
                _anchors.Add(new Vector2(first - 1, y));
                y += CardHeight * 0.5f + RowStep * 0.7f;
                for (int level = first; level <= last; level++)
                {
                    if (!Journey.IsMilestone(level))
                        continue;
                    _items.Add(new Item { Chapter = chapter, Level = level, Y = y });
                    _anchors.Add(new Vector2(level, y));
                    y += RowStep;
                }
                y += CardHeight * 0.5f - RowStep * 0.3f;
            }
            _height = _items[_items.Count - 1].Y + RowStep * 0.6f + CloudsHeight;
        }

        float HeightAt(int doneLevels)
        {
            if (doneLevels <= _anchors[0].x)
                return _anchors[0].y;
            for (int i = 1; i < _anchors.Count; i++)
            {
                if (doneLevels > _anchors[i].x)
                    continue;
                var from = _anchors[i - 1];
                var to = _anchors[i];
                return Mathf.Lerp(from.y, to.y, (doneLevels - from.x) / Mathf.Max(1f, to.x - from.x));
            }
            return _anchors[_anchors.Count - 1].y;
        }

        void PlaceFromBottom(RectTransform rect, float y) =>
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y - _height);

        void RefreshVisible()
        {
            if (_items.Count == 0)
                return;
            float viewport = scroll.viewport.rect.height;
            // content прибит к верху и растёт вниз; переводим видимое окно в высоту от низа
            float top = _height - content.anchoredPosition.y + VisibleMargin;
            float bottom = top - viewport - VisibleMargin * 2f;
            var data = PlayerData.Current;
            int current = LevelPlan.ChapterOf(data.highestUnlocked);

            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                bool visible = item.Y > bottom - CardHeight && item.Y < top + CardHeight;
                bool shown = _shown.TryGetValue(i, out var view);
                if (visible == shown)
                    continue;
                if (!visible)
                {
                    Release(view);
                    _shown.Remove(i);
                    continue;
                }

                if (item.IsCard)
                {
                    var card = _freeCards.Count > 0 ? _freeCards.Pop() : Instantiate(cardTemplate, cardsLayer);
                    var state = item.Chapter < current ? JourneyChapter.State.Done
                        : item.Chapter == current ? JourneyChapter.State.Current : JourneyChapter.State.Locked;
                    card.Bind(item.Chapter, item.Level, LevelPlan.ChapterEnd(item.Chapter), state);
                    view = card;
                }
                else
                {
                    var row = _freeRows.Count > 0 ? _freeRows.Pop() : NewRow();
                    BindRow(row, item.Level);
                    view = row;
                }
                view.gameObject.SetActive(true);
                PlaceFromBottom((RectTransform)view.transform, item.Y);
                _shown[i] = view;
            }
        }

        JourneyRow NewRow()
        {
            var row = Instantiate(rowTemplate, rowsLayer);
            row.Pressed += OnRowPressed;
            return row;
        }

        static void BindRow(JourneyRow row, int level)
        {
            var data = PlayerData.Current;
            row.Bind(level, Journey.StateOf(data, level), Journey.RewardOf(level), Journey.IsChapterEnd(level));
        }

        void Release(Component view)
        {
            view.gameObject.SetActive(false);
            if (view is JourneyRow row)
                _freeRows.Push(row);
            else
                _freeCards.Push((JourneyChapter)view);
        }

        void ReleaseAll()
        {
            foreach (var view in _shown.Values)
                Release(view);
            _shown.Clear();
        }

        void OnRowPressed(JourneyRow row)
        {
            if (Journey.StateOf(PlayerData.Current, row.Level) == Journey.State.Ahead)
                toast.Show(Loc.Format("toast_journey_ahead", row.Level));
        }
    }
}
