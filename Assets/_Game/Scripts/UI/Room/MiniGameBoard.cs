using System;
using System.Collections;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;

namespace BottleSort.UI
{
    [Serializable]
    public sealed class RoomArt
    {
        public Sprite cup, drop, chest, chestOpen, cardBack, cardFront, peg, board;
        public Sprite undo, hint, bottle, spin;
        public Sprite glow, rays, star, shadow;
        public TMP_FontAsset font;
    }

    // Поле одной мини-игры. Фишки создаются кодом при первом открытии, в префабе только пустая область.
    public abstract class MiniGameBoard : MonoBehaviour
    {
        protected RoomArt Art;
        protected Random Dice;
        bool _built;

        // Игра кончилась: что выиграно и повезло ли (для текста «Выигрыш!» или «Утешительный приз»)
        public event Action<RewardBundle, bool> Finished;

        public abstract MiniGame Game { get; }
        protected RectTransform Area => (RectTransform)transform;

        public void Setup(RoomArt art, Random dice)
        {
            Art = art;
            Dice = dice;
            if (_built)
                return;
            _built = true;
            Build();
        }

        protected abstract void Build();

        // До оплаты: фишки стоят как на столе, нажать на них нельзя
        public abstract void ShowIdle();

        public abstract void Play();

        protected void Finish(RewardBundle prize, bool lucky) => Finished?.Invoke(prize, lucky);

        protected Image Piece(string name, Sprite sprite, Vector2 position, float height, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent != null ? parent : transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 1f;
            rect.sizeDelta = new Vector2(height * aspect, height);
            rect.anchoredPosition = position;
            return image;
        }

        protected Button Tappable(Image image, Action onTap)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onTap());
            return button;
        }

        // Награда рядом иконок: у каждого бустера своя, при нескольких штуках снизу «×2»
        protected RectTransform PrizeRow(Transform parent, RewardBundle prize, float size) =>
            BuildPrizeRow(parent, prize, size, Art);

        public static RectTransform BuildPrizeRow(Transform parent, RewardBundle prize, float size, RoomArt art)
        {
            var row = new GameObject("Prize", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            var parts = new[] { (art.undo, prize.Undo), (art.hint, prize.Hints), (art.bottle, prize.Bottles), (art.spin, prize.Spins) };
            int kinds = 0;
            foreach (var part in parts)
                if (part.Item2 > 0)
                    kinds++;
            float step = size * 0.95f;
            float x = -(kinds - 1) * step * 0.5f;
            foreach (var (sprite, count) in parts)
            {
                if (count <= 0)
                    continue;
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.rectTransform.SetParent(row, false);
                icon.rectTransform.sizeDelta = new Vector2(size, size);
                icon.rectTransform.anchoredPosition = new Vector2(x, 0f);
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                if (count > 1)
                {
                    var label = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                    label.rectTransform.SetParent(icon.transform, false);
                    label.rectTransform.sizeDelta = new Vector2(size, size * 0.45f);
                    label.rectTransform.anchoredPosition = new Vector2(size * 0.18f, -size * 0.36f);
                    label.font = art.font;
                    label.fontSize = size * 0.42f;
                    label.alignment = TextAlignmentOptions.Right;
                    label.text = "×" + count;
                    label.outlineWidth = 0.32f;
                    label.outlineColor = new Color32(40, 16, 90, 255);
                    label.raycastTarget = false;
                }
                x += step;
            }
            row.sizeDelta = new Vector2(Mathf.Max(1, kinds) * step, size);
            return row;
        }

        // Мягкая тень под предметом, чтобы он стоял на поле, а не висел
        protected Image ShadowUnder(Vector2 position, float width)
        {
            var shadow = Piece("Shadow", Art.shadow, position, width * 0.3f);
            shadow.preserveAspect = false;
            shadow.rectTransform.sizeDelta = new Vector2(width, width * 0.26f);
            shadow.color = new Color(0.08f, 0.02f, 0.2f, 0.55f);
            return shadow;
        }

        protected Image GlowBehind(RectTransform target, float size, Color color)
        {
            var glow = Piece("Glow", Art.glow, target.anchoredPosition, size, target.parent);
            glow.color = color;
            glow.transform.SetSiblingIndex(target.GetSiblingIndex());
            return glow;
        }

        protected void Burst(Vector2 at, int count, Color tint) => StartCoroutine(BurstRoutine(Area, at, count, tint, Art));

        // Искры разлетаются из точки и гаснут
        public static IEnumerator BurstRoutine(RectTransform parent, Vector2 at, int count, Color tint, RoomArt art)
        {
            var stars = new RectTransform[count];
            var velocity = new Vector2[count];
            var spin = new float[count];
            for (int i = 0; i < count; i++)
            {
                var star = new GameObject("Spark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                star.rectTransform.SetParent(parent, false);
                star.sprite = art.star;
                star.raycastTarget = false;
                star.color = Color.Lerp(tint, Color.white, UnityEngine.Random.value * 0.5f);
                float size = UnityEngine.Random.Range(26f, 54f);
                star.rectTransform.sizeDelta = new Vector2(size, size);
                star.rectTransform.anchoredPosition = at;
                stars[i] = star.rectTransform;
                float angle = (i + UnityEngine.Random.value * 0.6f) / count * Mathf.PI * 2f;
                velocity[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(380f, 720f);
                spin[i] = UnityEngine.Random.Range(-360f, 360f);
            }
            for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < count; i++)
                {
                    velocity[i] = velocity[i] * (1f - 2.6f * dt) + new Vector2(0f, -520f) * dt;
                    stars[i].anchoredPosition += velocity[i] * dt;
                    stars[i].localRotation = Quaternion.Euler(0f, 0f, spin[i] * t);
                    stars[i].localScale = Vector3.one * (1f - t / 0.9f);
                }
                yield return null;
            }
            foreach (var star in stars)
                Destroy(star.gameObject);
        }

        protected static IEnumerator Animate(float seconds, Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                step(t / seconds);
                yield return null;
            }
            step(1f);
        }

        protected static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
                yield return null;
        }

        protected static float SmoothStep(float t) => t * t * (3f - 2f * t);
    }
}
