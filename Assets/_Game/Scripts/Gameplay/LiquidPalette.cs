using BottleSort.Core;
using UnityEngine;

namespace BottleSort.Gameplay
{
    // Чистые насыщенные цвета, как на видео заказчика (декабрь 2026), в порядке Palette.Letters (RBYGPCOKLNWD).
    // В тёмном стекле бледные и приглушённые цвета терялись.
    public static class LiquidPalette
    {
        static readonly Color32[] Colors =
        {
            new Color32(0xE0, 0x12, 0x16, 0xFF),
            new Color32(0x24, 0x3C, 0xE0, 0xFF),
            new Color32(0xFF, 0xB8, 0x00, 0xFF),
            new Color32(0x6C, 0xC0, 0x16, 0xFF),
            new Color32(0x7E, 0x24, 0xCC, 0xFF),
            new Color32(0x00, 0xB4, 0xE8, 0xFF),
            new Color32(0xFF, 0x6A, 0x00, 0xFF),
            new Color32(0xF0, 0x26, 0x8C, 0xFF),
            new Color32(0x0E, 0x8C, 0x3A, 0xFF),
            new Color32(0x8A, 0x46, 0x1A, 0xFF),
            new Color32(0xF2, 0xF2, 0xF6, 0xFF),
            new Color32(0x5A, 0x62, 0x78, 0xFF),
        };

        public static Color Get(int color)
        {
            if (color < 0 || color >= Colors.Length)
                return Color.white;
            return Colors[color];
        }

        public static Color Highlight(int color) => Color.Lerp(Get(color), Color.white, 0.28f);

        public static Color Edge(int color)
        {
            var c = Get(color);
            return new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.62f, 1f);
        }

        public static int Count => Palette.MaxColors;
    }
}
