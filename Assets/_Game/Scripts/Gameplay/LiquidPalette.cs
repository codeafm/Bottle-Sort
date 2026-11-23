using BottleSort.Core;
using UnityEngine;

namespace BottleSort.Gameplay
{
    // Цвета жидкостей, сочные как на референсе заказчика, в порядке Palette.Letters (RBYGPCOKLNWD)
    public static class LiquidPalette
    {
        static readonly Color32[] Colors =
        {
            new Color32(0xE5, 0x26, 0x30, 0xFF),
            new Color32(0x2E, 0x7B, 0xEA, 0xFF),
            new Color32(0xF7, 0xC5, 0x1C, 0xFF),
            new Color32(0x2D, 0xBA, 0x55, 0xFF),
            new Color32(0x8A, 0x45, 0xD6, 0xFF),
            new Color32(0x1A, 0xC2, 0xCF, 0xFF),
            new Color32(0xF5, 0x8A, 0x23, 0xFF),
            new Color32(0xE8, 0x41, 0x8F, 0xFF),
            new Color32(0x9A, 0xCD, 0x2A, 0xFF),
            new Color32(0x9C, 0x62, 0x36, 0xFF),
            new Color32(0xE8, 0xEC, 0xF4, 0xFF),
            new Color32(0x34, 0x38, 0x72, 0xFF),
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
