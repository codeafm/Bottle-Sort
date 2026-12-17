using System;
using System.Collections.Generic;
using BottleSort.Core;
using UnityEngine;

namespace BottleSort.UI
{
    // Раскладка бутылок рядами на стеклянных полках, как в Game.dc.html.
    // Всё считается в пикселях макета (ширина 390), потом доска целиком масштабируется под свободное место.
    public sealed class BottleField : MonoBehaviour
    {
        const float MaxScale = 3f;
        // Раньше 420 по макету, но на длинных экранах с 3 рядами бутылки выходили мелкими
        const float MaxAvailableHeight = 600f;
        const int MaxRows = 4;
        const float BottleSize = 70f;
        const float BottomReserve = 12f;
        const float Gap = 6f;
        const float RowPadding = 6f;
        const float TopPadding = 10f;
        const float ShelfHeight = 12f;
        const float ShelfOverlap = 6f;
        // Фигурка спасения в масштабе большой колбы: viewBox 200×240 при 1.12 px на единицу
        const float FigureWidth = 224f;
        const int BesideFigure = 8;

        [SerializeField] RectTransform board;
        [SerializeField] BottleSlot slotTemplate;
        [SerializeField] RectTransform shelfTemplate;
        // Любой компонент с IBottleView: сейчас заглушка, потом адаптер BottleView.
        [SerializeField] MonoBehaviour bottleTemplate;

        readonly List<BottleSlot> _slots = new List<BottleSlot>();
        readonly List<RectTransform> _shelves = new List<RectTransform>();
        readonly List<Vector3> _shelfPlan = new List<Vector3>();
        Vector2 _boardSize;

        public event Action<int> BottleTapped;
        public IReadOnlyList<BottleSlot> Slots => _slots;
        public float Scale => board.localScale.x;

        struct Placement
        {
            public float CenterX;
            public float Bottom;
            public float Width;
            public float Height;
        }

        public void Build(LevelState state) => Spawn(state, bottleTemplate, shelfTemplate, false);

        // Для FieldPreview: та же раскладка в редакторе, но с бутылками и полками на uGUI,
        // и всё созданное не сохраняется в сцену.
        public void BuildPreview(LevelState state, MonoBehaviour bottle, RectTransform shelf) => Spawn(state, bottle, shelf, true);

        public void ClearPreview() => Clear();

        public void Refit()
        {
            if (_boardSize != Vector2.zero)
                Fit();
        }

        // В особых уровнях форма у бутылок одна на весь уровень: смесь колб, кувшинов и банок на одном поле
        // выглядела разбросанной. Вместимость у форм одинаковая, так что это только картинка.
        public static string UniformShape { get; private set; }

        public static string DisplayShape(Bottle bottle) =>
            UniformShape != null && IsPoolShape(bottle) ? UniformShape : bottle.Shape;

        static bool IsPoolShape(Bottle bottle) =>
            bottle.Recipe == null && bottle.Shape != Bottle.DefaultShape && bottle.Shape != LevelGenerator.FlaskShape
            && bottle.Shape != LevelGenerator.HourglassShape;

        static string PickUniformShape(LevelState state)
        {
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < state.BottleCount; i++)
                if (IsPoolShape(state[i]))
                    counts[state[i].Shape] = counts.TryGetValue(state[i].Shape, out int n) ? n + 1 : 1;
            string best = null;
            foreach (var pair in counts)
                if (best == null || pair.Value > counts[best] || pair.Value == counts[best] && string.CompareOrdinal(pair.Key, best) < 0)
                    best = pair.Key;
            return best;
        }

        void Spawn(LevelState state, MonoBehaviour bottlePrefab, RectTransform shelfPrefab, bool preview)
        {
            UniformShape = PickUniformShape(state);
            Clear();
            _shelfPlan.Clear();
            var placements = new Placement[state.BottleCount];
            int center = FindCenterpiece(state);
            bool figure = center >= 0 && state[center].Recipe != null;
            // Сетка с колбой посередине — как уровень 45 в макете; когда бутылок больше, колба просто стоит в ряду (L1500).
            // Фигурка спасения всегда посередине, лишние бутылки встают рядом ниже.
            if (figure || (center >= 0 && state.BottleCount <= 9))
                LayoutGrid(state, center, figure, placements);
            else
                LayoutRowsBest(state, placements);
            foreach (var shelf in _shelfPlan)
                AddShelf(shelfPrefab, shelf.x, shelf.y, shelf.z);

            for (int i = 0; i < placements.Length; i++)
            {
                var place = placements[i];
                var slot = Instantiate(slotTemplate, board);
                slot.gameObject.SetActive(true);
                slot.name = "Bottle " + (i + 1);
                var rect = slot.Rect;
                rect.sizeDelta = new Vector2(place.Width, place.Height);
                rect.anchoredPosition = ToBoard(place.CenterX, place.Bottom);

                var viewObject = Instantiate(bottlePrefab);
                viewObject.gameObject.SetActive(true);
                var view = (IBottleView)viewObject;
                view.Root.sizeDelta = new Vector2(place.Width - 2f, place.Height - 4f);
                slot.Init(i, view);
                if (!preview)
                    slot.Tapped += OnSlotTapped;
                _slots.Add(slot);
            }

            Refresh(state, false);
            Fit();
            if (!preview)
                return;
            foreach (var slot in _slots)
                DontSave(slot.transform);
            foreach (var shelf in _shelves)
                DontSave(shelf);
        }

        static void DontSave(Transform root)
        {
            root.gameObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            foreach (Transform child in root)
                DontSave(child);
        }

        public void Refresh(LevelState state, bool animated = true)
        {
            for (int i = 0; i < _slots.Count && i < state.BottleCount; i++)
            {
                var bottle = state[i];
                bool completed = LooksCompleted(bottle, state.Unit);
                _slots[i].View.Show(bottle, state.Unit);
                (_slots[i].View as BottleViewAdapter)?.View.SetChained(state.IsChained(i), bottle.Chain);
                _slots[i].View.SetCompleted(completed, animated);
                _slots[i].SetDone(completed, animated);
            }
        }

        public BottleSlot SlotAt(int index) => index >= 0 && index < _slots.Count ? _slots[index] : null;

        // Фигурка «собрана», когда рецепт налит до верха; одноцветная половина двухцветного рецепта — ещё нет.
        public static bool LooksCompleted(Bottle bottle, int unit) =>
            bottle.Recipe != null ? bottle.IsFull : bottle.IsCompleted(unit);

        void OnSlotTapped(BottleSlot slot) => BottleTapped?.Invoke(slot.Index);

        void OnRectTransformDimensionsChange()
        {
            if (_boardSize != Vector2.zero)
                Fit();
        }

        void Fit()
        {
            var area = ((RectTransform)transform).rect;
            if (area.width <= 0f || area.height <= 0f)
                return;
            float scale = ScaleFor(_boardSize, area);
            float reserve = BottomReserve * MaxScale;
            board.sizeDelta = _boardSize;
            board.localScale = new Vector3(scale, scale, 1f);

            // Доска по центру поля, но если снизу остаётся меньше запаса — поднимаем её.
            float bottomGap = (area.height - _boardSize.y * scale) / 2f;
            board.anchoredPosition = new Vector2(0f, Mathf.Max(0f, reserve - bottomGap));
        }

        // Как zoom в Game.dc.html: высота ограничена, поэтому на длинных экранах бутылки не раздуваются.
        // Снизу держим запас: мировая полка спускается ниже своей ячейки, а над бустерами торчат бейджи.
        static float ScaleFor(Vector2 boardSize, Rect area)
        {
            float height = Mathf.Min(area.height - BottomReserve * MaxScale, MaxAvailableHeight * MaxScale);
            return Mathf.Min(MaxScale, area.width / boardSize.x, height / boardSize.y);
        }

        // Пробуем от одного до четырёх рядов и берём раскладку, где бутылки крупнее
        void LayoutRowsBest(LevelState state, Placement[] result)
        {
            var area = ((RectTransform)transform).rect;
            if (area.width <= 0f || area.height <= 0f)
            {
                LayoutRows(state, result, state.BottleCount <= 5 ? 1 : state.BottleCount <= 10 ? 2 : 3);
                return;
            }
            int bestRows = 1;
            float bestScale = -1f;
            int maxRows = Mathf.Min(MaxRows, state.BottleCount);
            for (int rows = 1; rows <= maxRows; rows++)
            {
                _shelfPlan.Clear();
                LayoutRows(state, result, rows);
                float scale = ScaleFor(_boardSize, area);
                // Лишний ряд только если он заметно увеличивает бутылки
                if (scale > bestScale * 1.04f)
                {
                    bestScale = scale;
                    bestRows = rows;
                }
            }
            _shelfPlan.Clear();
            LayoutRows(state, result, bestRows);
        }

        void Clear()
        {
            foreach (var slot in _slots)
                if (slot != null)
                    Discard(slot.gameObject);
            foreach (var shelf in _shelves)
                if (shelf != null)
                    Discard(shelf.gameObject);
            _slots.Clear();
            _shelves.Clear();
        }

        static void Discard(GameObject target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }

        // Что ставить посередине на два ряда: фигурку спасения, иначе большую колбу.
        static int FindCenterpiece(LevelState state)
        {
            for (int i = 0; i < state.BottleCount; i++)
                if (state[i].Recipe != null)
                    return i;
            for (int i = 0; i < state.BottleCount; i++)
                if (state[i].Capacity > state.Unit)
                    return i;
            return -1;
        }

        void LayoutRows(LevelState state, Placement[] result, int rows)
        {
            int count = state.BottleCount;
            rows = Mathf.Clamp(rows, 1, count);
            float baseSize = BottleSize;
            // Промежутки поменьше: всё, что не бутылка, уменьшает сами бутылки.
            float rowGap = rows >= 3 ? 16f : 26f;

            // Ряды ровные: разница не больше одной бутылки, лишние уходят в верхние ряды (13 → 5 + 4 + 4, а не 5 + 5 + 3).
            var rowStarts = new List<int>();
            int baseCount = count / rows;
            int extra = count % rows;
            for (int r = 0, at = 0; r < rows; r++)
            {
                rowStarts.Add(at);
                at += baseCount + (r < extra ? 1 : 0);
            }
            rowStarts.Add(count);

            var rowWidths = new List<float>();
            var rowHeights = new List<float>();
            for (int r = 0; r < rows; r++)
            {
                int start = rowStarts[r];
                int end = rowStarts[r + 1];
                float width = RowPadding * 2f + Gap * (end - start - 1);
                float height = 0f;
                for (int i = start; i < end; i++)
                {
                    float size = SizeOf(state[i], state.Unit, baseSize);
                    result[i].Width = size + 2f;
                    result[i].Height = Mathf.Round(size * 2.4f) + 4f;
                    width += result[i].Width;
                    height = Mathf.Max(height, result[i].Height);
                }
                rowWidths.Add(width);
                rowHeights.Add(height);
            }

            float boardWidth = 0f;
            float boardHeight = TopPadding;
            for (int r = 0; r < rowWidths.Count; r++)
            {
                boardWidth = Mathf.Max(boardWidth, rowWidths[r] + 16f);
                boardHeight += rowHeights[r] + ShelfHeight - ShelfOverlap + (r > 0 ? rowGap : 0f);
            }
            _boardSize = new Vector2(boardWidth, boardHeight);

            float y = TopPadding;
            for (int r = 0; r < rowWidths.Count; r++)
            {
                float bottom = y + rowHeights[r];
                float x = (boardWidth - rowWidths[r]) / 2f + RowPadding;
                for (int i = rowStarts[r]; i < rowStarts[r + 1]; i++)
                {
                    result[i].CenterX = x + result[i].Width / 2f;
                    result[i].Bottom = bottom;
                    x += result[i].Width + Gap;
                }
                _shelfPlan.Add(new Vector3(boardWidth / 2f, bottom - ShelfOverlap, rowWidths[r] + 16f));
                y = bottom + ShelfHeight - ShelfOverlap + rowGap;
            }
        }

        // Большая колба или фигурка в центре на два ряда, остальные бутылки слева и справа, как раскладка grid в макете.
        // Фигурка вдвое шире колбы, поэтому рядом с ней по две бутылки с каждой стороны, а лишние — рядом ниже.
        void LayoutGrid(LevelState state, int center, bool figure, Placement[] result)
        {
            const float column = 52f;
            const float cellHeight = 150f;
            const float cellGap = 6f;
            const float gridTop = 20f;
            const float rowGap = 30f;
            float centerColumn = figure ? FigureWidth + 4f : 116f;

            var others = new List<int>();
            for (int i = 0; i < state.BottleCount; i++)
                if (i != center)
                    others.Add(i);
            int besideCount = figure ? Mathf.Min(others.Count, BesideFigure) : others.Count;
            // Одна бутылка в нижнем ряду смотрится случайной: тогда рядом с фигуркой по одной с каждой стороны, внизу пять
            if (figure && others.Count == BesideFigure + 1)
                besideCount = BesideFigure / 2;
            // Фигурка стоит ровно посередине, только если по бокам поровну: при 5–7 бутылках остаток уходит вниз
            if (figure && besideCount % 4 != 0)
                besideCount = besideCount / 4 * 4;

            int perRow = Mathf.CeilToInt(besideCount / 2f);
            int left = Mathf.CeilToInt(perRow / 2f);
            int columns = perRow + 1;
            float gridWidth = perRow * column + centerColumn + (columns - 1) * cellGap;
            float shelfWidth = gridWidth + 8f;
            float gridBottom = gridTop + cellHeight * 2f + cellGap;

            int below = others.Count - besideCount;
            float bottleHeight = Mathf.Round(50f * 2.4f) + 4f;
            float belowWidth = below > 0 ? RowPadding * 2f + below * column + (below - 1) * Gap : 0f;
            float boardWidth = Mathf.Max(shelfWidth, belowWidth + 16f);
            float boardHeight = gridBottom + ShelfHeight - ShelfOverlap;
            float belowBottom = boardHeight + rowGap + bottleHeight;
            if (below > 0)
                boardHeight = belowBottom + ShelfHeight - ShelfOverlap;
            _boardSize = new Vector2(boardWidth, boardHeight);
            float x0 = (boardWidth - gridWidth) / 2f;

            float ColumnCenter(int c)
            {
                float x = x0;
                for (int k = 0; k < c; k++)
                    x += (k == left ? centerColumn : column) + cellGap;
                return x + (c == left ? centerColumn : column) / 2f;
            }

            for (int n = 0; n < besideCount; n++)
            {
                int row = n / perRow;
                int position = n % perRow;
                int col = position < left ? position : position + 1;
                int index = others[n];
                result[index].Width = column;
                result[index].Height = bottleHeight;
                result[index].CenterX = ColumnCenter(col);
                result[index].Bottom = gridTop + cellHeight * (row + 1) + cellGap * row;
            }

            result[center].Width = figure ? FigureWidth + 2f : 114f;
            result[center].Height = figure ? Mathf.Round(FigureWidth * 1.2f) + 4f : Mathf.Round(112f * 2.4f) + 4f;
            result[center].CenterX = ColumnCenter(left);
            result[center].Bottom = gridBottom;
            _shelfPlan.Add(new Vector3(boardWidth / 2f, gridBottom - ShelfOverlap, shelfWidth));

            if (below == 0)
                return;
            float x = (boardWidth - belowWidth) / 2f + RowPadding;
            for (int n = besideCount; n < others.Count; n++)
            {
                int index = others[n];
                result[index].Width = column;
                result[index].Height = bottleHeight;
                result[index].CenterX = x + column / 2f;
                result[index].Bottom = belowBottom;
                x += column + Gap;
            }
            _shelfPlan.Add(new Vector3(boardWidth / 2f, belowBottom - ShelfOverlap, belowWidth + 16f));
        }

        static float SizeOf(Bottle bottle, int unit, float baseSize) =>
            bottle.Capacity > unit ? Mathf.Round(baseSize * 1.35f) : baseSize;

        void AddShelf(RectTransform template, float centerX, float top, float width)
        {
            var shelf = Instantiate(template, board);
            shelf.name = "Shelf " + (_shelves.Count + 1);
            shelf.gameObject.SetActive(true);
            shelf.SetAsFirstSibling();
            shelf.sizeDelta = new Vector2(width, ShelfHeight);
            shelf.anchoredPosition = ToBoard(centerX, top + ShelfHeight);
            _shelves.Add(shelf);
        }

        // Макет считает y сверху вниз от левого верхнего угла, доска — от центра вверх.
        Vector2 ToBoard(float x, float bottomY) =>
            new Vector2(x - _boardSize.x / 2f, _boardSize.y / 2f - bottomY);
    }
}
