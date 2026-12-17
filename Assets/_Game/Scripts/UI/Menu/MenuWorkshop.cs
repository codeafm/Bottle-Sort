using System;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;

namespace BottleSort.UI
{
    // Меню-мастерская: картинка во весь экран, вылезая за safe area, и поверх неё то, что шевелится:
    // струя из крана, круги, пена и капли в колбе, пузырьки в аквариуме, мерцание ламп, звёзды, пылинки.
    // Координаты всех точек — в пикселях картинки (941×1672, y сверху), раскладка пересчитывается под экран.
    // Свой Canvas, чтобы движение не пересобирало кнопки меню.
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MenuWorkshop : MonoBehaviour
    {
        public static readonly Vector2 ArtSize = new Vector2(941f, 1672f);

        [Serializable]
        public struct Pin
        {
            public RectTransform target;
            public Vector2 center;
            public Vector2 size;
        }

        [Serializable]
        public struct Lamp
        {
            public Image glow;
            public float alpha;
            public float flicker;
            public float speed;
        }

        [SerializeField] RectTransform art;
        [SerializeField] Pin[] pins = Array.Empty<Pin>();
        [SerializeField] Lamp[] lamps = Array.Empty<Lamp>();
        [SerializeField] Image[] stars = Array.Empty<Image>();
        [SerializeField] Image[] ripples = Array.Empty<Image>();
        [SerializeField] Image[] drops = Array.Empty<Image>();
        [SerializeField] Image foam;
        [SerializeField] Image bubble;
        [SerializeField] Image dust;
        [SerializeField] Rect tank = new Rect(300f, 560f, 340f, 270f);
        [SerializeField] Rect dustArea = new Rect(20f, 120f, 900f, 1100f);
        // Падающая звезда видна только в окне: контейнер с RectMask2D, прибитый к стеклу картинки.
        [SerializeField] RectTransform windowSky;
        [SerializeField] Image meteorTail;
        [SerializeField] Image meteorHead;
        [SerializeField] Image meteorFlash;
        [SerializeField] Image windowGlow;
        [SerializeField] int bubbleCount = 11;
        [SerializeField] int dustCount = 12;

        struct Mote
        {
            public Image image;
            public Vector2 position;
            public float speed, sway, phase, age, life, size, alpha;
        }

        readonly Random _random = new Random(17);
        Mote[] _bubbles = Array.Empty<Mote>();
        Mote[] _dust = Array.Empty<Mote>();
        Vector2 _lastCanvasSize;
        Vector2 _lastArtSize;
        Vector3[] _corners = new Vector3[4];

        // Сколько единиц Canvas в одном пикселе картинки
        float Unit => art != null && art.rect.height > 0f ? art.rect.height / ArtSize.y : 1f;

        static Vector2 Anchor(Vector2 pixel) => new Vector2(pixel.x / ArtSize.x, 1f - pixel.y / ArtSize.y);

        void OnEnable()
        {
            _lastCanvasSize = _lastArtSize = Vector2.zero;
            FitToCanvas();
        }

        void Start()
        {
            if (!Application.isPlaying)
                return;
            _bubbles = Spawn(bubble, bubbleCount);
            _dust = Spawn(dust, dustCount);
            for (int i = 0; i < _bubbles.Length; i++)
                ResetBubble(ref _bubbles[i], true);
            for (int i = 0; i < _dust.Length; i++)
                ResetDust(ref _dust[i], true);
        }

        void LateUpdate()
        {
            FitToCanvas();
            if (!Application.isPlaying)
                return;
            float t = Time.unscaledTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            AnimateLamps(t);
            AnimateStars(t);
            AnimateMeteor(t);
            AnimateSplash(t);
            for (int i = 0; i < _bubbles.Length; i++)
                MoveBubble(ref _bubbles[i], dt);
            for (int i = 0; i < _dust.Length; i++)
                MoveDust(ref _dust[i], dt);
        }

        // Растягиваемся на весь корневой Canvas, а не только на safe area родителя: фон должен уходить под вырез.
        void FitToCanvas()
        {
            var rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null)
                return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            if (root.rect.size != _lastCanvasSize || rect.rect.size == Vector2.zero)
            {
                _lastCanvasSize = root.rect.size;
                root.GetWorldCorners(_corners);
                Vector2 min = parent.InverseTransformPoint(_corners[0]);
                Vector2 max = parent.InverseTransformPoint(_corners[2]);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = max - min;
                rect.anchoredPosition = (min + max) * 0.5f - parent.rect.center;
            }

            if (art == null)
                return;
            // Картинка накрывает экран целиком, лишнее по краям обрезается
            var size = rect.rect.size;
            float scale = Mathf.Max(size.x / ArtSize.x, size.y / ArtSize.y);
            var artSize = ArtSize * scale;
            if (artSize == _lastArtSize)
                return;
            _lastArtSize = artSize;
            art.anchorMin = art.anchorMax = art.pivot = new Vector2(0.5f, 0.5f);
            art.anchoredPosition = Vector2.zero;
            art.sizeDelta = artSize;
            foreach (var pin in pins)
                Place(pin.target, pin.center, pin.size);
        }

        void Place(RectTransform target, Vector2 center, Vector2 size)
        {
            if (target == null)
                return;
            target.anchorMin = target.anchorMax = Anchor(center);
            target.anchoredPosition = Vector2.zero;
            target.sizeDelta = size * Unit;
        }

        // Лампы дышат неровно, как живой огонёк, а не синусом
        void AnimateLamps(float t)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                var lamp = lamps[i];
                if (lamp.glow == null)
                    continue;
                float noise = Mathf.PerlinNoise(t * lamp.speed, i * 7.31f) * 2f - 1f;
                var color = lamp.glow.color;
                color.a = Mathf.Clamp01(lamp.alpha + noise * lamp.flicker);
                lamp.glow.color = color;
                lamp.glow.rectTransform.localScale = Vector3.one * (1f + noise * 0.04f);
            }
        }

        void AnimateStars(float t)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null)
                    continue;
                float wave = 0.5f + 0.5f * Mathf.Sin(t * (1.1f + 0.23f * i) + i * 2.1f);
                float shine = wave * wave * wave;
                var color = stars[i].color;
                color.a = 0.15f + 0.85f * shine;
                stars[i].color = color;
                stars[i].rectTransform.localScale = Vector3.one * (0.6f + 0.5f * shine);
            }
        }

        const float MeteorFlight = 0.8f;
        const float MeteorFlare = 0.75f;
        float _nextMeteor = 2.5f;
        float _meteorStart = -1f;
        Vector2 _meteorFrom, _meteorTo;

        // Раз в несколько секунд звезда чиркает по небу за окном, в конце вспыхивает, и окно на миг светлеет.
        void AnimateMeteor(float t)
        {
            if (windowSky == null || meteorHead == null || meteorTail == null || meteorFlash == null)
                return;
            if (_meteorStart < 0f)
            {
                if (t < _nextMeteor)
                {
                    SetMeteorAlpha(0f, 0f, 0f);
                    return;
                }
                _meteorStart = t;
                var sky = windowSky.rect.size;
                // Начало в верхней части окна, полёт вниз-влево или вниз-вправо — по очереди случайно.
                float side = _random.NextDouble() < 0.65 ? 1f : -1f;
                _meteorFrom = new Vector2(side * Range(0.05f, 0.35f) * sky.x, Range(0.18f, 0.36f) * sky.y);
                var direction = new Vector2(-side, -Range(0.45f, 0.75f)).normalized;
                _meteorTo = _meteorFrom + direction * sky.x * Range(0.55f, 0.75f);
            }

            float age = t - _meteorStart;
            if (age > MeteorFlight + MeteorFlare)
            {
                _meteorStart = -1f;
                _nextMeteor = t + Range(4.5f, 8.5f);
                SetMeteorAlpha(0f, 0f, 0f);
                return;
            }

            float unit = Unit;
            var path = _meteorTo - _meteorFrom;
            float angle = Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg;
            if (age <= MeteorFlight)
            {
                float k = age / MeteorFlight;
                float eased = 1f - (1f - k) * (1f - k) * (1f - k);
                var head = Vector2.Lerp(_meteorFrom, _meteorTo, eased);
                // Хвост вытягивается на разгоне и подбирается к концу, чтобы вспышка была точкой
                float tail = (k < 0.6f ? k / 0.6f : (1f - k) / 0.4f) * 300f * unit;
                meteorTail.rectTransform.anchoredPosition = head;
                meteorTail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                meteorTail.rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, tail), 22f * unit);
                meteorHead.rectTransform.anchoredPosition = head;
                meteorHead.rectTransform.sizeDelta = Vector2.one * (40f + 10f * Mathf.Sin(age * 40f)) * unit;
                meteorHead.rectTransform.localRotation = Quaternion.Euler(0f, 0f, age * 360f);
                SetMeteorAlpha(Mathf.Clamp01(k * 6f), Mathf.Clamp01(k * 5f), 0f);
                return;
            }

            float q = (age - MeteorFlight) / MeteorFlare;
            meteorFlash.rectTransform.anchoredPosition = _meteorTo;
            meteorFlash.rectTransform.sizeDelta = Vector2.one * (50f + 190f * Mathf.Sqrt(q)) * unit;
            meteorFlash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f * q);
            meteorHead.rectTransform.anchoredPosition = _meteorTo;
            meteorHead.rectTransform.sizeDelta = Vector2.one * 44f * (1f - q * 0.7f) * unit;
            SetMeteorAlpha(0f, 1f - q, Mathf.Pow(1f - q, 1.4f));
            if (windowGlow != null)
            {
                var color = windowGlow.color;
                color.a = Mathf.Clamp01(color.a + 0.3f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, q * 1.5f)));
                windowGlow.color = color;
            }
        }

        void SetMeteorAlpha(float tail, float head, float flash)
        {
            Fade(meteorTail, tail);
            Fade(meteorHead, head);
            Fade(meteorFlash, flash);
        }

        static void Fade(Image image, float alpha)
        {
            image.enabled = alpha > 0.001f;
            var color = image.color;
            color.a = alpha;
            image.color = color;
        }

        // Круги расходятся по воде в колбе, капли подпрыгивают там, где в неё входит струя
        void AnimateSplash(float t)
        {
            const float ripplePeriod = 1.5f;
            for (int i = 0; i < ripples.Length; i++)
            {
                if (ripples[i] == null)
                    continue;
                float k = Mathf.Repeat(t / ripplePeriod + (float)i / ripples.Length, 1f);
                float grow = 1f - (1f - k) * (1f - k);
                ripples[i].rectTransform.localScale = new Vector3(0.25f + 0.85f * grow, 0.25f + 0.85f * grow, 1f);
                var color = ripples[i].color;
                color.a = 0.5f * Mathf.Clamp01(k / 0.15f) * (1f - k) * (1f - k);
                ripples[i].color = color;
            }

            // Пена у входа струи бурлит: неровно дышит размером и яркостью
            if (foam != null)
            {
                float churn = Mathf.PerlinNoise(t * 3.1f, 0.5f);
                foam.rectTransform.localScale = new Vector3(0.85f + 0.3f * churn, 0.9f + 0.2f * Mathf.PerlinNoise(t * 4.3f, 2.1f), 1f);
                var color = foam.color;
                color.a = 0.4f + 0.3f * churn;
                foam.color = color;
            }

            float unit = Unit;
            for (int i = 0; i < drops.Length; i++)
            {
                if (drops[i] == null)
                    continue;
                // У каждой капли свой период, чтобы брызги не прыгали хором
                float period = 0.46f + 0.13f * i;
                float k = Mathf.Repeat(t / period + i * 0.37f, 1f);
                float side = i % 2 == 0 ? -1f : 1f;
                float reach = 8f + 6f * ((i * 7) % 3);
                var hop = new Vector2(side * reach * k, (13f + 5f * ((i * 5) % 3)) * 4f * k * (1f - k));
                drops[i].rectTransform.anchoredPosition = hop * unit;
                var color = drops[i].color;
                color.a = 0.9f * (1f - k * k);
                drops[i].color = color;
            }
        }

        Mote[] Spawn(Image template, int count)
        {
            if (template == null || count <= 0)
                return Array.Empty<Mote>();
            template.gameObject.SetActive(false);
            var motes = new Mote[count];
            for (int i = 0; i < count; i++)
            {
                var image = Instantiate(template, template.transform.parent);
                image.name = template.name + " " + (i + 1);
                image.gameObject.SetActive(true);
                motes[i].image = image;
                motes[i].alpha = template.color.a;
            }
            return motes;
        }

        float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        void ResetBubble(ref Mote mote, bool anywhere)
        {
            mote.position = new Vector2(Range(tank.xMin + 12f, tank.xMax - 12f),
                anywhere ? Range(tank.yMin, tank.yMax) : tank.yMax - Range(0f, 10f));
            // Мелких пузырьков больше, крупные всплывают быстрее
            mote.size = Mathf.Lerp(5f, 14f, (float)(_random.NextDouble() * _random.NextDouble()));
            mote.speed = 18f + mote.size * Range(2.6f, 3.6f);
            mote.sway = Range(1f, 3f);
            mote.phase = Range(0f, 6.28f);
            mote.age = 0f;
        }

        // Пузырёк разгоняется снизу, покачивается и у поверхности лопается: на миг раздувается и тает
        void MoveBubble(ref Mote mote, float dt)
        {
            mote.age += dt;
            float speed = mote.speed * Mathf.Clamp01(0.35f + mote.age * 0.9f);
            mote.position.y -= speed * dt;
            if (mote.position.y < tank.yMin - 6f)
                ResetBubble(ref mote, false);
            float x = mote.position.x + Mathf.Sin(mote.age * 2.3f + mote.phase) * mote.sway;
            float fadeIn = Mathf.Clamp01(mote.age / 0.5f);
            float pop = Mathf.Clamp01((tank.yMin + 6f - mote.position.y) / 12f);
            Show(ref mote, new Vector2(x, mote.position.y), mote.alpha * fadeIn * (1f - pop), 1f + 0.6f * pop);
        }

        void ResetDust(ref Mote mote, bool anywhere)
        {
            mote.position = new Vector2(Range(dustArea.xMin, dustArea.xMax), Range(dustArea.yMin, dustArea.yMax));
            mote.speed = Range(4f, 10f);
            mote.sway = Range(6f, 14f);
            mote.phase = Range(0f, 6.28f);
            mote.size = Range(3f, 8f);
            mote.life = Range(6f, 11f);
            mote.age = anywhere ? Range(0f, mote.life) : 0f;
        }

        void MoveDust(ref Mote mote, float dt)
        {
            mote.age += dt;
            if (mote.age >= mote.life)
                ResetDust(ref mote, false);
            mote.position.y -= mote.speed * dt;
            float x = mote.position.x + Mathf.Sin(mote.age * 0.7f + mote.phase) * mote.sway;
            float alpha = Mathf.Sin(Mathf.PI * mote.age / mote.life);
            Show(ref mote, new Vector2(x, mote.position.y), mote.alpha * alpha);
        }

        void Show(ref Mote mote, Vector2 pixel, float alpha, float grow = 1f)
        {
            var rect = mote.image.rectTransform;
            rect.anchorMin = rect.anchorMax = Anchor(pixel);
            rect.sizeDelta = Vector2.one * (mote.size * grow * Unit);
            var color = mote.image.color;
            color.a = alpha;
            mote.image.color = color;
        }
    }
}
