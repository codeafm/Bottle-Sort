using System;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace BottleSort.UI
{
    // Открытие сундука поверх победы. Сундук падает сверху тёмным, трясётся и разгорается, игрок тапает —
    // вспышка, лучи, искры, награды по одной вылетают из сундука в ряд, потом кнопка «Забрать».
    // Награда начислена ещё до показа (Economy.CollectChests), здесь только праздник.
    public sealed class ChestOpening : MonoBehaviour
    {
        [Serializable]
        public sealed class Slot
        {
            public RectTransform root;
            public TMP_Text count;
        }

        [SerializeField] CanvasGroup group;
        [SerializeField] Button tapArea;
        [SerializeField] RectTransform chest;
        [SerializeField] Image chestImage;
        [SerializeField] Image glow;
        [SerializeField] RectTransform rays;
        [SerializeField] Image flash;
        [SerializeField] LocalizedText title;
        [SerializeField] LocalizedText hint;
        [SerializeField] Slot coins;
        [SerializeField] Slot undo;
        [SerializeField] Slot hints;
        [SerializeField] Slot bottles;
        [SerializeField] RectTransform slotsRow;
        [SerializeField] float slotSpacing = 220f;
        [SerializeField] Button claimButton;
        [SerializeField] RectTransform sparkLayer;
        [SerializeField] Sprite sparkSprite;

        static readonly Color Dark = new Color(0.3f, 0.32f, 0.45f, 1f);

        Action _done;
        bool _opened;
        bool _closing;
        float _time;

        public bool IsShowing => gameObject.activeSelf;

        void Awake()
        {
            tapArea.onClick.AddListener(Open);
            claimButton.onClick.AddListener(Close);
        }

        public void Play(RewardBundle reward, int chapter, Action done)
        {
            _done = done;
            _opened = false;
            _closing = false;
            _time = 0f;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (chapter > 0)
                title.SetKey("chest_chapter_title", chapter);
            else
                title.SetKey("chest_stars_title");
            hint.SetKey("chest_tap_to_open");
            hint.gameObject.SetActive(true);

            int shown = 0;
            shown += Prepare(coins, reward.Coins);
            shown += Prepare(undo, reward.Undo);
            shown += Prepare(hints, reward.Hints);
            shown += Prepare(bottles, reward.Bottles);
            // Ряд наград по центру, сколько бы их ни было.
            float x = -(shown - 1) * slotSpacing / 2f;
            foreach (var slot in new[] { coins, undo, hints, bottles })
            {
                if (!slot.root.gameObject.activeSelf)
                    continue;
                slot.root.anchoredPosition = new Vector2(x, 0f);
                x += slotSpacing;
            }

            claimButton.gameObject.SetActive(false);
            rays.gameObject.SetActive(false);
            flash.color = new Color(1f, 1f, 1f, 0f);
            chestImage.color = Dark;
            glow.color = new Color(1f, 0.8f, 0.35f, 0.15f);
            group.alpha = 0f;
            group.interactable = true;
            group.blocksRaycasts = true;
            Tweens.Fade(group, 1f, 0.25f);

            // Сундук падает сверху и подпрыгивает.
            chest.localScale = Vector3.one;
            chest.anchoredPosition = new Vector2(0f, 900f);
            Tweens.Run(chest, "drop", 0.55f, t => chest.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(900f, 0f, t)),
                Ease.OutBack, () => UiFeedback.Play(UiSound.Whoosh));
        }

        static int Prepare(Slot slot, int amount)
        {
            bool visible = amount > 0;
            slot.root.gameObject.SetActive(visible);
            slot.root.localScale = Vector3.zero;
            slot.count.text = "+" + Loc.Number(amount);
            return visible ? 1 : 0;
        }

        void Update()
        {
            if (!gameObject.activeSelf || _closing)
                return;
            _time += Time.unscaledDeltaTime;
            if (_opened)
            {
                rays.Rotate(0f, 0f, -18f * Time.unscaledDeltaTime);
                glow.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(_time * 2.4f));
                return;
            }
            // До открытия сундук подрагивает всё чаще, а свечение под ним дышит — тянет нажать.
            float wobble = Mathf.Sin(_time * 22f) * Mathf.Max(0f, Mathf.Sin(_time * 2.2f)) * 5f;
            chest.localRotation = Quaternion.Euler(0f, 0f, wobble);
            float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 3f);
            glow.color = new Color(1f, 0.8f, 0.35f, 0.2f + 0.2f * pulse);
            hint.transform.localScale = Vector3.one * (1f + 0.04f * pulse);
        }

        void Open()
        {
            if (_opened || _closing || Tweens.IsRunning(chest, "drop") || Tweens.IsRunning(chest, "shake"))
                return;
            hint.gameObject.SetActive(false);
            Haptics.Light();
            // Короткая сильная тряска и нарастающий свет, потом вспышка.
            Tweens.Run(chest, "shake", 0.55f, t =>
            {
                chest.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 60f) * 12f * (0.4f + t));
                chest.localScale = Vector3.one * (1f + 0.08f * t);
                chestImage.color = Color.Lerp(Dark, Color.white, t * 0.6f);
                glow.color = new Color(1f, 0.8f, 0.35f, Mathf.Lerp(0.3f, 0.9f, t));
            }, Ease.InCubic, Burst);
        }

        void Burst()
        {
            _opened = true;
            chest.localRotation = Quaternion.identity;
            chestImage.color = Color.white;
            UiFeedback.Play(UiSound.Unlock);
            UiFeedback.Play(UiSound.Reward);
            Haptics.Light();

            flash.color = Color.white;
            Tweens.Run(flash, "flash", 0.45f, t => flash.color = new Color(1f, 1f, 1f, 1f - t), Ease.OutCubic);
            Tweens.Run(chest, "punch", 0.4f, t => chest.localScale = Vector3.one * Mathf.LerpUnclamped(1.3f, 1f, t), Ease.OutBack);

            rays.gameObject.SetActive(true);
            rays.localScale = Vector3.zero;
            Tweens.Run(rays, "in", 0.5f, t => rays.localScale = Vector3.one * t, Ease.OutBack);
            SprayFrom(chest.anchoredPosition + new Vector2(0f, 60f), 22);

            int index = 0;
            foreach (var slot in new[] { coins, undo, hints, bottles })
            {
                if (!slot.root.gameObject.activeSelf)
                    continue;
                FlyOut(slot, index++);
            }
            Tweens.Delay(this, "claim", 0.35f + index * 0.18f + 0.3f, () =>
            {
                claimButton.gameObject.SetActive(true);
                var button = (RectTransform)claimButton.transform;
                button.localScale = Vector3.zero;
                Tweens.Run(button, "in", 0.35f, t => button.localScale = Vector3.one * t, Ease.OutBack);
            });
        }

        // Награда вылетает из сундука дугой и встаёт в ряд, на месте вспыхивают искры.
        void FlyOut(Slot slot, int index)
        {
            var item = slot.root;
            var target = item.anchoredPosition;
            Vector2 from = (Vector2)slotsRow.InverseTransformPoint(chest.position);
            float delay = 0.3f + index * 0.18f;
            Tweens.Run(item, "fly", 0.5f, t =>
            {
                var mid = (from + target) / 2f + new Vector2(0f, 260f);
                item.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, t), Vector2.Lerp(mid, target, t), t);
                item.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, t);
            }, Ease.OutCubic, () =>
            {
                item.anchoredPosition = target;
                UiFeedback.Play(UiSound.Reveal);
                Tweens.Run(item, "pop", 0.25f, t => item.localScale = Vector3.one * Mathf.LerpUnclamped(1.25f, 1f, t), Ease.OutBack);
                var at = (Vector2)sparkLayer.InverseTransformPoint(item.position);
                SprayFrom(at, 8);
            }, delay);
        }

        void SprayFrom(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var spark = new GameObject("Spark", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                spark.SetParent(sparkLayer, false);
                var image = spark.GetComponent<Image>();
                image.sprite = sparkSprite;
                image.raycastTarget = false;
                float size = Random.Range(30f, 70f);
                spark.sizeDelta = new Vector2(size, size);
                spark.anchoredPosition = at;
                float angle = Random.Range(0f, Mathf.PI * 2f);
                var end = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(160f, 420f);
                var tint = Color.Lerp(new Color(1f, 0.85f, 0.4f), Color.white, Random.value);
                float spin = Random.Range(-240f, 240f);
                Tweens.Run(spark, "spray", Random.Range(0.5f, 0.85f), t =>
                {
                    spark.anchoredPosition = Vector2.Lerp(at, end, t) + new Vector2(0f, -120f * t * t);
                    spark.localRotation = Quaternion.Euler(0f, 0f, spin * t);
                    image.color = new Color(tint.r, tint.g, tint.b, 1f - t * t);
                }, Ease.OutCubic, () => Destroy(spark.gameObject));
            }
        }

        void Close()
        {
            if (_closing)
                return;
            _closing = true;
            group.interactable = false;
            group.blocksRaycasts = false;
            Tweens.Fade(group, 0f, 0.25f, Ease.OutCubic, () =>
            {
                gameObject.SetActive(false);
                var done = _done;
                _done = null;
                done?.Invoke();
            });
        }
    }
}
