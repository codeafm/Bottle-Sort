using System.Collections.Generic;
using UnityEngine;

namespace BottleSort.UI
{
    // Флаги стран из одного атласа Resources/Flags/flags.png: ячейки 96×64 по 16 в ряд, порядок кодов — в flags.txt.
    // Спрайт режем при первом запросе и держим в кэше.
    public static class Flags
    {
        const int CellWidth = 96;
        const int CellHeight = 64;
        const int Columns = 16;

        static Texture2D _atlas;
        static Dictionary<string, int> _index;
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        public static Sprite For(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length != 2)
                return null;
            code = code.ToUpperInvariant();
            if (_sprites.TryGetValue(code, out var cached))
                return cached;
            if (!Load() || !_index.TryGetValue(code, out int cell))
                return null;
            int column = cell % Columns;
            int row = cell / Columns;
            // Импорт мог уменьшить атлас, поэтому размер ячейки считаем от настоящей ширины текстуры.
            float scale = _atlas.width / (float)(Columns * CellWidth);
            float width = CellWidth * scale;
            float height = CellHeight * scale;
            var rect = new Rect(column * width, _atlas.height - (row + 1) * height, width, height);
            var sprite = Sprite.Create(_atlas, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = "flag_" + code;
            _sprites[code] = sprite;
            return sprite;
        }

        static bool Load()
        {
            if (_index != null)
                return _atlas != null;
            _index = new Dictionary<string, int>();
            _atlas = Resources.Load<Texture2D>("Flags/flags");
            var codes = Resources.Load<TextAsset>("Flags/flags");
            if (_atlas == null || codes == null)
                return false;
            var list = codes.text.Split(' ');
            for (int i = 0; i < list.Length; i++)
                if (list[i].Length == 2)
                    _index[list[i]] = i;
            return true;
        }
    }
}
