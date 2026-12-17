using UnityEngine;

namespace BottleSort.Gameplay
{
    // Золотая пробка собранной бутылки: шляпка на горлышке и короткая ножка внутрь.
    // Картинка рисуется в коде один раз, ширина спрайта — одна мировая единица, точка опоры — низ шляпки.
    public static class BottleCork
    {
        const int Width = 64;
        const int Height = 52;
        const float FlangeBottom = 0.42f;

        // Над стаканом, чайником и широкой банкой пробка выглядит странно
        public static bool Fits(BottleShapeArt shape) =>
            shape != null && !shape.isFigure && shape.rowLeft != null && shape.rowLeft.Length > 0
            && NeckWidth(shape) <= 44f && shape.id != BottleShapeIds.Glass && shape.id != BottleShapeIds.Teapot;

        // Ширина шляпки в единицах макета: внутреннее горло плюс край, который лежит на стекле
        public static float WidthFor(BottleShapeArt shape) => Mathf.Clamp(NeckWidth(shape) + 12f, 22f, 52f);

        static float NeckWidth(BottleShapeArt shape) => shape.rowRight[0] - shape.rowLeft[0];

        static Sprite sprite;

        public static Sprite Sprite
        {
            get
            {
                if (sprite == null)
                    sprite = Draw();
                return sprite;
            }
        }

        static Sprite Draw()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Cork",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var top = new Color(1f, 0.9f, 0.5f);
            var middle = new Color(0.96f, 0.73f, 0.2f);
            var bottom = new Color(0.78f, 0.5f, 0.09f);
            var plug = new Color(0.66f, 0.42f, 0.12f);
            var outline = new Color(0.42f, 0.25f, 0.04f);

            var pixels = new Color[Width * Height];
            float flangeY = FlangeBottom * Height;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float flange = RoundBox(p - new Vector2(Width * 0.5f, (flangeY + Height - 2f) * 0.5f),
                    new Vector2(Width * 0.5f - 1.5f, (Height - 2f - flangeY) * 0.5f), 7f);
                float stem = RoundBox(p - new Vector2(Width * 0.5f, flangeY * 0.5f + 1f), new Vector2(Width * 0.33f, flangeY * 0.5f + 2f), 3f);
                float d = Mathf.Min(flange, stem);
                float a = Mathf.Clamp01(0.5f - d);
                if (a <= 0f)
                    continue;

                float across = Mathf.Abs(p.x / Width * 2f - 1f);
                Color c;
                if (flange <= stem)
                {
                    float v = Mathf.InverseLerp(flangeY, Height, p.y);
                    c = v > 0.55f ? Color.Lerp(middle, top, (v - 0.55f) / 0.45f) : Color.Lerp(bottom, middle, v / 0.55f);
                    // Блик поперёк шляпки сверху
                    float shine = Mathf.Clamp01(1f - Mathf.Abs(v - 0.74f) / 0.1f) * Mathf.Clamp01(1f - Mathf.Abs(p.x / Width - 0.38f) / 0.3f);
                    c = Color.Lerp(c, Color.white, 0.55f * shine);
                }
                else
                    c = Color.Lerp(plug, bottom, Mathf.InverseLerp(0f, flangeY, p.y) * 0.6f);
                c *= 1f - 0.28f * across * across;
                c = Color.Lerp(c, outline, Mathf.Clamp01(d + 2.2f));
                c.a = 1f;
                pixels[y * Width + x] = new Color(c.r * a, c.g * a, c.b * a, a);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var result = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(0.5f, FlangeBottom), Width, 0, SpriteMeshType.FullRect);
            result.name = "Cork";
            result.hideFlags = HideFlags.DontSave;
            return result;
        }

        static float RoundBox(Vector2 p, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x) - half.x + radius, Mathf.Abs(p.y) - half.y + radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }
    }
}
