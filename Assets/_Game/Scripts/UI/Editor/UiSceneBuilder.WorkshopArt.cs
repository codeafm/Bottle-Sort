using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BottleSort.UI.Editor
{
    // Мелкие текстуры для меню-мастерской рисуем формулой: пузырь со светлым ободком и бликом,
    // четырёхлучевая искра, мягкий круг на воде, пена, полоса блика для кнопки.
    public static partial class UiSceneBuilder
    {
        const string WorkshopArtDir = "Assets/_Game/Art/Menu";

        static Sprite WorkshopSprite(string name)
        {
            switch (name)
            {
                case "bubble": return Painted(name, 64, 64, Bubble);
                case "sparkle": return Painted(name, 64, 64, Sparkle);
                case "water_ring": return Painted(name, 128, 128, WaterRing);
                case "foam": return Painted(name, 64, 64, Foam);
                case "gloss_band": return Painted(name, 64, 128, GlossBand);
                default: throw new ArgumentException(name);
            }
        }

        // u, v от -1 до 1, y вверх
        static Sprite Painted(string name, int width, int height, Func<float, float, float> alphaAt)
        {
            string path = $"{WorkshopArtDir}/{name}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width * 2f - 1f;
                float v = (y + 0.5f) / height * 2f - 1f;
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alphaAt(u, v)) * 255f);
                pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static float Gauss(float x, float width) => Mathf.Exp(-(x * x) / (width * width));

        // Прозрачный пузырь: почти пустой внутри, светлый тонкий ободок, яркий блик сверху слева и слабый снизу справа
        static float Bubble(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r > 1f)
                return 0f;
            float rim = Gauss(r - 0.86f, 0.09f) * 0.85f;
            float inside = 0.06f + 0.12f * r * r;
            float spot = Gauss(Mathf.Sqrt((u + 0.36f) * (u + 0.36f) + (v - 0.38f) * (v - 0.38f)), 0.16f);
            float back = Gauss(Mathf.Sqrt((u - 0.42f) * (u - 0.42f) + (v + 0.45f) * (v + 0.45f)), 0.14f) * 0.35f;
            float edge = Mathf.Clamp01((1f - r) / 0.04f);
            return Mathf.Max(Mathf.Max(rim, inside), Mathf.Max(spot, back)) * edge;
        }

        // Тонкие лучи крестом и мягкое ядро
        static float Sparkle(float u, float v)
        {
            float cross = Gauss(u, 0.07f) * Gauss(v, 0.75f) + Gauss(v, 0.07f) * Gauss(u, 0.75f);
            float core = Gauss(Mathf.Sqrt(u * u + v * v), 0.22f);
            return Mathf.Clamp01(cross * 0.9f + core);
        }

        // Круг на воде: светлая кромка с мягким хвостом внутрь
        static float WaterRing(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float crest = Gauss(r - 0.82f, 0.07f);
            float trail = Gauss(r - 0.7f, 0.16f) * 0.3f;
            return Mathf.Max(crest, trail) * Mathf.Clamp01((1f - r) / 0.05f);
        }

        // Пена там, где струя входит в воду: мягкое пятно с комками
        static float Foam(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float lumps = 0.85f + 0.15f * Mathf.Sin(Mathf.Atan2(v, u) * 7f) * Mathf.Sin(r * 9f);
            return Gauss(r, 0.62f) * lumps * Mathf.Clamp01((1f - r) / 0.1f);
        }

        // Вертикальная полоса света, яркая в середине и гаснущая к краям и концам
        static float GlossBand(float u, float v)
        {
            return Gauss(u, 0.32f) * 0.75f + Gauss(u, 0.1f) * 0.25f;
        }
    }
}
