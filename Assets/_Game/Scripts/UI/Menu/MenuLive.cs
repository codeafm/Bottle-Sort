using System;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;

namespace BottleSort.UI
{
    // Живая мастерская на главной: картинка во весь экран, а поверх неё пузырьки в бутылках и пар над горлышками.
    // Налив (stream, fill) необязателен: без них картинка остаётся как нарисована. Точки — в пикселях картинки (y сверху).
    // Свой Canvas, чтобы движение не пересобирало кнопки меню.
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MenuLive : MonoBehaviour
    {
        [Serializable]
        public struct Bottle
        {
            // Жидкость: x слева, y верхней кромки, ширина, высота
            public Rect liquid;
            public float mouthY;
            // Пар окрашен в цвет жидкости
            public Color color;
        }

        const float PourSeconds = 9.5f;
        const float StreamStart = 0.4f;
        const float StreamStop = 7f;
        const float FadeFrom = 8.6f;

        [SerializeField] RectTransform art;
        [SerializeField] Vector2 artSize = new Vector2(1080f, 2335f);
        [SerializeField] Bottle[] bottles = Array.Empty<Bottle>();
        [SerializeField] Sprite bubbleSprite;
        [SerializeField] Sprite steamSprite;
        [SerializeField] Image stream;
        [SerializeField] Image fill;
        [SerializeField] Image surface;
        [SerializeField] Image[] ripples = Array.Empty<Image>();
        [SerializeField] Vector2 pourMouth = new Vector2(848f, 1108f);
        [SerializeField] Rect pourBottle = new Rect(803f, 1292f, 112f, 236f);
        [SerializeField] Color pourColor = new Color(0.99f, 0.25f, 0.76f);

        struct Mote
        {
            public RectTransform rect;
            public Image image;
            public int bottle;
            public Vector2 position;
            public float speed, sway, phase, age, life, size;
        }

        readonly Random _random = new Random(23);
        Mote[] _bubbles = Array.Empty<Mote>();
        Mote[] _steam = Array.Empty<Mote>();
        Vector2 _lastCanvasSize;
        UiScreen _screen;
        readonly Vector3[] _corners = new Vector3[4];

        float Unit => art != null && art.rect.height > 0f ? art.rect.height / artSize.y : 1f;

        // Пиксель картинки (y сверху) в позицию внутри art (центр в середине)
        Vector2 ToArt(Vector2 pixel) => new Vector2((pixel.x - artSize.x * 0.5f) * Unit, (artSize.y * 0.5f - pixel.y) * Unit);

        void OnEnable()
        {
            _lastCanvasSize = Vector2.zero;
            _screen = GetComponentInParent<UiScreen>(true);
        }

        void Start()
        {
            if (!Application.isPlaying)
                return;
            _bubbles = new Mote[bottles.Length * 4];
            for (int i = 0; i < _bubbles.Length; i++)
            {
                _bubbles[i] = NewMote("Bubble", bubbleSprite, i % bottles.Length);
                ResetBubble(ref _bubbles[i], true);
            }
            _steam = new Mote[bottles.Length * 4];
            for (int i = 0; i < _steam.Length; i++)
            {
                _steam[i] = NewMote("Steam", steamSprite, i % bottles.Length);
                ResetSteam(ref _steam[i], true);
            }
        }

        Mote NewMote(string name, Sprite sprite, int bottle)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(art, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return new Mote { rect = rect, image = image, bottle = bottle };
        }

        void LateUpdate()
        {
            Fit();
            if (!Application.isPlaying)
            {
                Pour(StreamStop - 0.5f);
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            for (int i = 0; i < _bubbles.Length; i++)
                MoveBubble(ref _bubbles[i], dt);
            for (int i = 0; i < _steam.Length; i++)
                MoveSteam(ref _steam[i], dt);
            Pour(Time.unscaledTime % PourSeconds);
        }

        // Растягиваемся на весь корневой Canvas, картинка накрывает экран, лишнее по краям обрезается
        void Fit()
        {
            var rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null || art == null)
                return;
            // Пока меню въезжает сбоку или растёт, мерить нельзя: картинка запомнит сдвиг и съедет на полэкрана.
            // До остановки она держит прошлый размер и едет вместе с меню.
            if (Application.isPlaying && _screen != null && !_screen.Settled)
                return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            if (root.rect.size == _lastCanvasSize && rect.rect.size != Vector2.zero)
                return;
            _lastCanvasSize = root.rect.size;
            root.GetWorldCorners(_corners);
            Vector2 min = parent.InverseTransformPoint(_corners[0]);
            Vector2 max = parent.InverseTransformPoint(_corners[2]);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = max - min;
            rect.anchoredPosition = (min + max) * 0.5f - parent.rect.center;
            float scale = Mathf.Max(rect.rect.width / artSize.x, rect.rect.height / artSize.y);
            art.anchorMin = art.anchorMax = art.pivot = new Vector2(0.5f, 0.5f);
            art.anchoredPosition = Vector2.zero;
            art.sizeDelta = artSize * scale;
        }

        float Next(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        // Пузырёк рождается у дна и поднимается до поверхности жидкости, по пути чуть виляет
        void ResetBubble(ref Mote mote, bool anywhere)
        {
            var liquid = bottles[mote.bottle].liquid;
            mote.position = new Vector2(Next(liquid.xMin + 18f, liquid.xMax - 18f),
                anywhere ? Next(liquid.yMin + 20f, liquid.yMax) : liquid.yMax - 6f);
            mote.speed = Next(45f, 85f);
            mote.sway = Next(2f, 5f);
            mote.phase = Next(0f, 6.28f);
            mote.size = Next(9f, 17f);
            mote.age = 0f;
        }

        void MoveBubble(ref Mote mote, float dt)
        {
            var liquid = bottles[mote.bottle].liquid;
            mote.age += dt;
            mote.position.y -= mote.speed * dt;
            float x = mote.position.x + Mathf.Sin(mote.age * 3f + mote.phase) * mote.sway;
            float toSurface = mote.position.y - liquid.yMin;
            if (toSurface < 4f)
            {
                ResetBubble(ref mote, false);
                return;
            }
            mote.rect.anchoredPosition = ToArt(new Vector2(x, mote.position.y));
            mote.rect.sizeDelta = Vector2.one * mote.size * Unit;
            mote.image.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Clamp01(toSurface / 30f) * Mathf.Clamp01(mote.age * 3f));
        }

        // Пар: редкие мягкие клубы над горлышком, растут и тают
        void ResetSteam(ref Mote mote, bool anywhere)
        {
            var bottle = bottles[mote.bottle];
            mote.position = new Vector2(bottle.liquid.center.x + Next(-8f, 8f), bottle.mouthY);
            mote.speed = Next(28f, 40f);
            mote.sway = Next(6f, 12f);
            mote.phase = Next(0f, 6.28f);
            mote.life = Next(2.8f, 4f);
            mote.age = anywhere ? Next(-mote.life, mote.life) : Next(-1.2f, 0f);
            mote.size = Next(45f, 70f);
        }

        void MoveSteam(ref Mote mote, float dt)
        {
            mote.age += dt;
            if (mote.age < 0f)
            {
                mote.image.color = Color.clear;
                return;
            }
            float k = mote.age / mote.life;
            if (k >= 1f)
            {
                ResetSteam(ref mote, false);
                return;
            }
            var bottle = bottles[mote.bottle];
            float x = bottle.liquid.center.x + Mathf.Sin(mote.age * 1.4f + mote.phase) * mote.sway * k;
            float y = bottle.mouthY - 10f - mote.speed * mote.age;
            mote.rect.anchoredPosition = ToArt(new Vector2(x, y));
            mote.rect.sizeDelta = Vector2.one * mote.size * Mathf.Lerp(0.45f, 1.5f, k) * Unit;
            float alpha = Mathf.Sin(k * Mathf.PI) * 0.3f;
            var tint = Color.Lerp(bottle.color, Color.white, 0.45f);
            mote.image.color = new Color(tint.r, tint.g, tint.b, alpha);
        }

        // Цикл налива: струя пошла, уровень растёт, струя кончилась, жидкость плавно растворяется, и снова
        void Pour(float t)
        {
            if (stream == null || fill == null)
                return;
            float level = Mathf.SmoothStep(0f, 0.86f, Mathf.InverseLerp(StreamStart + 0.25f, StreamStop, t));
            float fade = 1f - Mathf.InverseLerp(FadeFrom, PourSeconds, t);
            float surfaceY = pourBottle.yMax - pourBottle.height * level;

            fill.rectTransform.pivot = new Vector2(0.5f, 0f);
            fill.rectTransform.anchoredPosition = ToArt(new Vector2(pourBottle.center.x, pourBottle.yMax));
            fill.rectTransform.sizeDelta = new Vector2(pourBottle.width, Mathf.Max(0.01f, pourBottle.yMax - surfaceY)) * Unit;
            fill.color = new Color(pourColor.r, pourColor.g, pourColor.b, fade);

            if (surface != null)
            {
                float wobble = Mathf.Sin(Time.unscaledTime * 9f) * 1.5f;
                surface.rectTransform.anchoredPosition = ToArt(new Vector2(pourBottle.center.x, surfaceY + wobble));
                surface.rectTransform.sizeDelta = new Vector2(pourBottle.width, 16f) * Unit;
                var light = Color.Lerp(pourColor, Color.white, 0.35f);
                surface.color = new Color(light.r, light.g, light.b, level > 0.01f ? fade : 0f);
            }

            // Голова струи сначала падает от горлышка к поверхности, в конце хвост отрывается от горлышка
            float landing = surfaceY;
            float head = Mathf.Lerp(pourMouth.y, landing, Mathf.InverseLerp(StreamStart, StreamStart + 0.25f, t));
            float tail = Mathf.Lerp(pourMouth.y, landing, Mathf.InverseLerp(StreamStop, StreamStop + 0.25f, t));
            bool flowing = t > StreamStart && head - tail > 2f;
            stream.enabled = flowing;
            if (flowing)
            {
                var top = new Vector2(Mathf.Lerp(pourMouth.x, pourBottle.center.x, Mathf.InverseLerp(pourMouth.y, landing, tail)), tail);
                var bottom = new Vector2(pourBottle.center.x, head);
                var down = bottom - top;
                stream.rectTransform.pivot = new Vector2(0.5f, 1f);
                stream.rectTransform.anchoredPosition = ToArt(top);
                stream.rectTransform.sizeDelta = new Vector2(20f, down.magnitude) * Unit;
                stream.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(down.x, down.y) * Mathf.Rad2Deg);
                stream.color = pourColor;
            }

            bool splashing = flowing && t < StreamStop;
            for (int i = 0; i < ripples.Length; i++)
            {
                var ripple = ripples[i];
                if (ripple == null)
                    continue;
                float k = (Time.unscaledTime * 1.3f + i / (float)ripples.Length) % 1f;
                ripple.rectTransform.anchoredPosition = ToArt(new Vector2(pourBottle.center.x, surfaceY + 2f));
                ripple.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(20f, pourBottle.width * 0.9f, k), Mathf.Lerp(5f, 14f, k)) * Unit;
                ripple.color = new Color(1f, 1f, 1f, splashing && level > 0.02f ? (1f - k) * 0.6f : 0f);
            }
        }
    }
}
