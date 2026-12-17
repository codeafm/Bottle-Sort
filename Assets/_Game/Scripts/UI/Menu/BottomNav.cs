using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Нижняя навигация меню: Магазин · Удача · Главная · Бонус · Рейтинг. Каждая вкладка — экран, они листаются лентой.
    // Активная вкладка шире остальных, подложка под ней поднимается над панелью, иконка растёт, появляется подпись.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BottomNav : MonoBehaviour
    {
        const float SwitchTime = 0.28f;

        [Serializable]
        public sealed class Tab
        {
            public Button button;
            public RectTransform icon;
            public TMP_Text label;
            public ScreenId target;
        }

        [SerializeField] ScreenRouter router;
        [SerializeField] RectTransform tabsRoot;
        [SerializeField] Tab[] tabs = Array.Empty<Tab>();
        [SerializeField] RectTransform highlight;
        [SerializeField] GameObject luckBadge;
        [SerializeField] TMP_Text luckCount;
        [SerializeField] float activeWidth = 1.4f;
        [SerializeField] float iconLift = 38f;
        [SerializeField] float activeIconScale = 1.22f;
        [SerializeField] float inactiveIconTint = 0.85f;

        float[] _weights = Array.Empty<float>();
        int _active = -1;
        CanvasGroup _group;

        static BottomNav _instance;

        // Экран, который ненадолго встал поверх панели (выигрыш колеса), возвращает её наверх.
        public static void BringToFront()
        {
            if (_instance != null && _instance._group.alpha > 0f)
                _instance.transform.SetAsLastSibling();
        }

        void Awake()
        {
            _instance = this;
            _group = GetComponent<CanvasGroup>();
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].button.onClick.AddListener(() => OnTap(index));
            }
        }

        // Сколько отступа под жестовую полоску панель забирает себе: иконки ближе к краю, пустой полосы под ними нет.
        [SerializeField, Range(0f, 1f)] float sinkIntoInset = 0.7f;

        readonly Vector3[] _corners = new Vector3[4];
        float _lastInset = -1f;

        void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null)
                return;
            ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(_corners);
            float screenBottom = parent.InverseTransformPoint(_corners[0]).y;
            float inset = Mathf.Max(0f, parent.rect.yMin - screenBottom);
            if (Mathf.Approximately(inset, _lastInset))
                return;
            _lastInset = inset;
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -inset * sinkIntoInset);
        }

        void OnEnable()
        {
            ScreenRouter.ScreenShown += OnScreenShown;
            PlayerData.Changed += RefreshBadges;
            RefreshBadges();
        }

        void OnDisable()
        {
            ScreenRouter.ScreenShown -= OnScreenShown;
            PlayerData.Changed -= RefreshBadges;
        }

        // Для редактора: так панель видна в сцене без Play, Главная выбрана.
        public void FillForEditor()
        {
            int home = IndexOf(ScreenId.Menu);
            Select(home < 0 ? 0 : home, false);
        }

        int IndexOf(ScreenId id)
        {
            for (int i = 0; i < tabs.Length; i++)
                if (tabs[i].target == id)
                    return i;
            return -1;
        }

        void OnTap(int index)
        {
            // Новую вкладку раздувает сам выбор, подпрыгивает только уже открытая.
            if (index == _active)
            {
                Bounce(index);
                return;
            }
            router.Slide(tabs[index].target, index > _active ? 1 : -1);
        }

        void OnScreenShown(UiScreen screen, bool animated)
        {
            int index = IndexOf(screen.Id);
            bool visible = index >= 0;
            _group.alpha = visible ? 1f : 0f;
            _group.blocksRaycasts = visible;
            if (!visible)
                return;
            // Экран при открытии встаёт последним в SafeArea, панель должна остаться поверх него.
            transform.SetAsLastSibling();
            Select(index, animated);
        }

        void Select(int index, bool animated)
        {
            if (_weights.Length != tabs.Length)
            {
                _weights = new float[tabs.Length];
                for (int i = 0; i < _weights.Length; i++)
                    _weights[i] = i == index ? 1f : 0f;
                _active = index;
                Apply(_weights);
                return;
            }

            _active = index;
            foreach (var tab in tabs)
                Tweens.Kill(tab.icon, "bounce");
            var from = (float[])_weights.Clone();
            var to = new float[tabs.Length];
            to[index] = 1f;
            if (!animated || !Application.isPlaying)
            {
                _weights = to;
                Apply(to);
                return;
            }
            Tweens.Run(this, "select", SwitchTime, t =>
            {
                for (int i = 0; i < _weights.Length; i++)
                    _weights[i] = Mathf.LerpUnclamped(from[i], to[i], t);
                Apply(_weights);
            }, Ease.OutBack);
        }

        // weight 0 — обычная вкладка, 1 — активная. Ширины считаем в долях, чтобы панель тянулась под любой экран.
        void Apply(float[] weights)
        {
            float total = 0f;
            for (int i = 0; i < tabs.Length; i++)
                total += 1f + (activeWidth - 1f) * Mathf.Clamp01(weights[i]);

            float left = 0f;
            float highlightLeft = 0f, highlightRight = 0f, highlightWeight = 0f;
            for (int i = 0; i < tabs.Length; i++)
            {
                float w = weights[i];
                float width = (1f + (activeWidth - 1f) * Mathf.Clamp01(w)) / total;
                var rect = (RectTransform)tabs[i].button.transform;
                rect.anchorMin = new Vector2(left, 0f);
                rect.anchorMax = new Vector2(left + width, 1f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;

                var icon = tabs[i].icon;
                icon.anchoredPosition = new Vector2(0f, iconLift * w);
                icon.localScale = Vector3.one * Mathf.LerpUnclamped(1f, activeIconScale, w);
                var image = icon.GetComponent<Image>();
                if (image != null)
                {
                    float tint = Mathf.Lerp(inactiveIconTint, 1f, Mathf.Clamp01(w));
                    image.color = new Color(tint, tint, tint, 1f);
                }
                if (tabs[i].label != null)
                    tabs[i].label.alpha = Mathf.Clamp01(w * 1.6f - 0.6f);

                highlightLeft += left * w;
                highlightRight += (left + width) * w;
                highlightWeight += w;
                left += width;
            }

            if (highlight != null && highlightWeight > 0.001f)
            {
                highlight.anchorMin = new Vector2(highlightLeft / highlightWeight, highlight.anchorMin.y);
                highlight.anchorMax = new Vector2(highlightRight / highlightWeight, highlight.anchorMax.y);
                highlight.offsetMin = new Vector2(0f, highlight.offsetMin.y);
                highlight.offsetMax = new Vector2(0f, highlight.offsetMax.y);
            }
        }

        // Размер считаем от состояния вкладки, а не от текущего: иначе частые нажатия копят растяжение.
        void Bounce(int index)
        {
            if (!Application.isPlaying)
                return;
            var icon = tabs[index].icon;
            float weight = index < _weights.Length ? Mathf.Clamp01(_weights[index]) : 0f;
            var scale = Vector3.one * Mathf.LerpUnclamped(1f, activeIconScale, weight);
            Tweens.Kill(icon, "bounce");
            Tweens.Run(icon, "bounce", 0.32f, t =>
            {
                float squash = Mathf.Sin(t * Mathf.PI) * 0.14f;
                icon.localScale = new Vector3(scale.x * (1f + squash), scale.y * (1f - squash * 0.6f), 1f);
            }, Ease.Linear, () => icon.localScale = scale);
        }

        void RefreshBadges()
        {
            var data = PlayerData.Current;
            if (luckBadge != null)
                luckBadge.SetActive(data.wheelSpins > 0);
            if (luckCount != null)
                luckCount.text = data.wheelSpins.ToString();
        }
    }
}
