using UnityEngine;

namespace BottleSort.Gameplay
{
    // Вода при наклоне: поверхность остаётся горизонтальной в мире, а объём тот же, что в стоящей бутылке.
    // Всё в единицах макета (y вниз). Высота точки над дном — h(p) = dot(p - (50, liquidBottom), up),
    // где up — «вверх» мира в координатах бутылки. Вода там, где h < c; c ищем так, чтобы площадь совпала.
    public static class LiquidTilt
    {
        public static readonly Vector2 Upright = new Vector2(0f, -1f);

        public static bool CanTilt(BottleShapeArt shape) =>
            shape != null && shape.rowLeft != null && shape.rowLeft.Length > 1 && shape.rowRight != null && shape.rowRight.Length == shape.rowLeft.Length;

        public static float Area(BottleShapeArt shape, Vector2 up, float plane)
        {
            float area = 0f;
            float bottom = shape.liquidBottom;
            for (int i = 0; i < shape.rowLeft.Length; i++)
            {
                float left = shape.rowLeft[i], right = shape.rowRight[i];
                float width = right - left;
                if (width <= 0f)
                    continue;
                float rowHeight = (shape.rowsTop + i + 0.5f - bottom) * up.y;
                if (Mathf.Abs(up.x) < 1e-3f)
                {
                    // Стоит ровно: строка заполняется плавно, иначе уровень шёл бы ступеньками по единице
                    area += width * Mathf.Clamp01(plane - rowHeight + 0.5f * Mathf.Abs(up.y));
                    continue;
                }
                float edgeX = 50f + (plane - rowHeight) / up.x;
                area += up.x > 0f ? Mathf.Clamp(edgeX - left, 0f, width) : Mathf.Clamp(right - edgeX, 0f, width);
            }
            return area;
        }

        // Плоскость для воды, которая в стоящей бутылке поднималась бы на depth от дна
        public static float PlaneFor(BottleShapeArt shape, Vector2 up, float depth)
        {
            float target = Area(shape, Upright, depth);
            if (target <= 0f)
                return LowestHeight(shape, up) - 1f;

            float low = LowestHeight(shape, up) - 1f, high = HighestHeight(shape, up) + 1f;
            for (int i = 0; i < 22; i++)
            {
                float mid = (low + high) * 0.5f;
                if (Area(shape, up, mid) < target)
                    low = mid;
                else
                    high = mid;
            }
            return (low + high) * 0.5f;
        }

        // Высота над водой нижнего края горлышка со стороны наклона: меньше нуля — вода уже у края
        public static float MouthClearance(BottleShapeArt shape, Vector2 up, float depth)
        {
            float rowHeight = (shape.rowsTop + 0.5f - shape.liquidBottom) * up.y;
            float lip = Mathf.Min((shape.rowLeft[0] - 50f) * up.x, (shape.rowRight[0] - 50f) * up.x) + rowHeight;
            return lip - PlaneFor(shape, up, depth);
        }

        // Наклон в градусах (по модулю), при котором вода доходит до горлышка; tiltRight — горлышко уходит вправо
        public static float AngleToMouth(BottleShapeArt shape, float depth, bool tiltRight, float minDegrees, float maxDegrees)
        {
            if (!CanTilt(shape) || depth <= 0.01f)
                return maxDegrees;
            float low = minDegrees, high = maxDegrees;
            if (MouthClearance(shape, UpFor(low, tiltRight), depth) <= 0f)
                return low;
            if (MouthClearance(shape, UpFor(high, tiltRight), depth) > 0f)
                return high;
            for (int i = 0; i < 14; i++)
            {
                float mid = (low + high) * 0.5f;
                if (MouthClearance(shape, UpFor(mid, tiltRight), depth) > 0f)
                    low = mid;
                else
                    high = mid;
            }
            return high;
        }

        // «Вверх» мира внутри бутылки, повёрнутой на degrees; вправо — по часовой стрелке
        public static Vector2 UpFor(float degrees, bool tiltRight)
        {
            float a = degrees * Mathf.Deg2Rad * (tiltRight ? -1f : 1f);
            return new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
        }

        static float LowestHeight(BottleShapeArt shape, Vector2 up)
        {
            float min = float.MaxValue;
            for (int i = 0; i < shape.rowLeft.Length; i++)
            {
                float rowHeight = (shape.rowsTop + i + 0.5f - shape.liquidBottom) * up.y;
                min = Mathf.Min(min, rowHeight + Mathf.Min((shape.rowLeft[i] - 50f) * up.x, (shape.rowRight[i] - 50f) * up.x));
            }
            return min;
        }

        static float HighestHeight(BottleShapeArt shape, Vector2 up)
        {
            float max = float.MinValue;
            for (int i = 0; i < shape.rowLeft.Length; i++)
            {
                float rowHeight = (shape.rowsTop + i + 0.5f - shape.liquidBottom) * up.y;
                max = Mathf.Max(max, rowHeight + Mathf.Max((shape.rowLeft[i] - 50f) * up.x, (shape.rowRight[i] - 50f) * up.x));
            }
            return max;
        }
    }
}
