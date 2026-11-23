using System;
using BottleSort.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.Services
{
    [Serializable]
    public sealed class PromoCatalog
    {
        public float artWidth = 358f, artHeight = 53f;
        public string shine = "";
        public PromoRect button = new PromoRect();
        public PromoEntry[] banners = new PromoEntry[0];
    }

    [Serializable]
    public sealed class PromoEntry
    {
        public string id = "", platform = "", url = "", title = "", image = "";
        public int order;
    }

    // Кнопка «Играть» в pt внутри картинки, от левого верхнего угла.
    [Serializable]
    public sealed class PromoRect { public float x, y, w, h; }

    // Наши другие игры в месте баннера, пока Yandex там ничего не показал (как в бою Last Tower).
    // Список и картинки — Resources/Promo/PromoBanners.json, только игры своей платформы.
    // Раз в 30 секунд следующая игра, по кнопке «Играть» пробегает блик, тап открывает страницу в магазине.
    public sealed class PromoBanner : MonoBehaviour
    {
        const string CatalogPath = "Promo/PromoBanners";
        const float Pt = 2.5f;
        const float SideMargin = 16f;
        const float RotateSeconds = 30f, CrossFadeSeconds = 0.5f, AppearSeconds = 0.25f;
        const float ShinePeriod = 3.4f, ShineSweep = 1.53f;

        static PromoBanner _instance;
        static int _nextStart;

        sealed class Promo
        {
            public string Url;
            public Texture2D Art;
        }

        Promo[] _promos = new Promo[0];
        int _index;
        bool _visible;
        float _rotateAt, _shineStart, _fadeTime = -1f;
        float _artWidth, _artHeight;
        CanvasGroup _group;
        RawImage _picture, _next;
        RectTransform _shine, _shineClip;

        public static void SetVisible(bool visible)
        {
            if (visible && _instance == null)
                _instance = Create();
            if (_instance != null)
                _instance.Show(visible);
        }

        static string Platform =>
            Application.platform == RuntimePlatform.IPhonePlayer ? "ios"
            : Application.platform == RuntimePlatform.Android ? "android"
#if UNITY_IOS
            : "ios";
#elif UNITY_ANDROID
            : "android";
#else
            : "";
#endif

        static PromoCatalog LoadCatalog()
        {
            var text = Resources.Load<TextAsset>(CatalogPath);
            PromoCatalog catalog = null;
            if (text != null)
            {
                try { catalog = JsonUtility.FromJson<PromoCatalog>(text.text); }
                catch (Exception error) { Debug.LogWarning($"[Promo] {CatalogPath}.json is broken: {error.Message}"); }
            }
            return catalog ?? new PromoCatalog();
        }

        static Texture2D Picture(string name, bool sharp)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            return Resources.Load<Texture2D>(name + (sharp ? "@3x" : "@2x"))
                ?? Resources.Load<Texture2D>(name + (sharp ? "@2x" : "@3x"));
        }

        static PromoBanner Create()
        {
            var root = new GameObject("Promo Banner", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4000;
            // Масштаб как у интерфейса игры: 390 pt макета = 975 единиц.
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(975f, 1732.5f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var promo = root.AddComponent<PromoBanner>();
            promo.Build();
            return promo;
        }

        void Build()
        {
            var catalog = LoadCatalog();
            _artWidth = catalog.artWidth;
            _artHeight = catalog.artHeight;

            var safe = NewRect("SafeArea", transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Stretch(safe);

            // Полоса внизу safe area там же, где встаёт баннер Yandex; картинка вписывается в неё без искажений.
            var slot = NewRect("Slot", safe);
            slot.anchorMin = new Vector2(0f, 0f);
            slot.anchorMax = new Vector2(1f, 0f);
            slot.pivot = new Vector2(0.5f, 0f);
            slot.offsetMin = new Vector2(SideMargin * Pt, 0f);
            slot.offsetMax = new Vector2(-SideMargin * Pt, _artHeight * Pt);
            _group = slot.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;

            var art = NewRect("Art", slot);
            Stretch(art);
            var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = _artWidth / _artHeight;

            _picture = NewImage("Picture", art);
            _picture.raycastTarget = true;
            _next = NewImage("NextPicture", art);
            _next.enabled = false;

            var button = art.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic = _picture;
            var colors = button.colors;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(OpenStore);

            // Блик ходит только внутри кнопки «Играть». Сверху и снизу маска чуть уже, чтобы не вылезать за скругления.
            var b = catalog.button;
            _shineClip = NewRect("ButtonLight", art);
            _shineClip.anchorMin = new Vector2(b.x / _artWidth, 1f - (b.y + b.h - 2f) / _artHeight);
            _shineClip.anchorMax = new Vector2((b.x + b.w) / _artWidth, 1f - (b.y + 2f) / _artHeight);
            _shineClip.offsetMin = _shineClip.offsetMax = Vector2.zero;
            _shineClip.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(6, 0);

            bool sharp = transform.GetComponent<Canvas>().scaleFactor * Pt > 2.25f;
            var shineImage = NewImage("Light", _shineClip);
            shineImage.texture = Picture(catalog.shine, sharp);
            shineImage.enabled = shineImage.texture != null;
            _shine = shineImage.rectTransform;
            _shine.anchorMin = new Vector2(0f, 0f);
            _shine.anchorMax = new Vector2(0f, 1f);
            _shine.pivot = new Vector2(0.5f, 0.5f);
            _shine.sizeDelta = new Vector2(24f * Pt, 6f * Pt);

            LoadPromos(catalog, sharp);
            slot.gameObject.SetActive(false);
        }

        void LoadPromos(PromoCatalog catalog, bool sharp)
        {
            var platform = Platform;
            var list = new System.Collections.Generic.List<(int order, Promo promo)>();
            foreach (var entry in catalog.banners ?? new PromoEntry[0])
            {
                if (entry == null || string.IsNullOrEmpty(platform) ||
                    !string.Equals(entry.platform, platform, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.IsNullOrEmpty(entry.url) || !entry.url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.LogWarning($"[Promo] {entry.id}: not a store link ({entry.url}), skipped");
                    continue;
                }
                var art = Picture(entry.image, sharp);
                if (art == null)
                {
                    Debug.LogWarning($"[Promo] {entry.id}: no picture {entry.image}, skipped");
                    continue;
                }
                list.Add((entry.order, new Promo { Url = entry.url, Art = art }));
            }
            list.Sort((a, b) => a.order.CompareTo(b.order));
            _promos = list.ConvertAll(item => item.promo).ToArray();
        }

        void Show(bool visible)
        {
            if (_promos.Length == 0)
                visible = false;
            if (visible == _visible)
                return;
            _visible = visible;
            var slot = _group.gameObject;
            if (!visible)
            {
                // Настоящая реклама пришла или экран без баннера — прячем сразу, без затухания.
                slot.SetActive(false);
                _group.alpha = 0f;
                return;
            }
            _index = _nextStart++ % _promos.Length;
            _picture.texture = _promos[_index].Art;
            _next.enabled = false;
            _fadeTime = -1f;
            float now = Time.unscaledTime;
            _rotateAt = now + RotateSeconds;
            _shineStart = now + AppearSeconds;
            _group.alpha = 0f;
            slot.SetActive(true);
        }

        void Update()
        {
            if (!_visible)
                return;
            float now = Time.unscaledTime;
            float delta = Time.unscaledDeltaTime;
            if (_group.alpha < 1f)
                _group.alpha = Mathf.Min(1f, _group.alpha + delta / AppearSeconds);

            if (_fadeTime < 0f && _promos.Length > 1 && now >= _rotateAt)
            {
                _index = (_index + 1) % _promos.Length;
                _next.texture = _promos[_index].Art;
                _next.color = new Color(1f, 1f, 1f, 0f);
                _next.enabled = true;
                _fadeTime = 0f;
            }
            if (_fadeTime >= 0f)
            {
                _fadeTime += delta;
                float t = Mathf.Clamp01(_fadeTime / CrossFadeSeconds);
                _next.color = new Color(1f, 1f, 1f, t);
                if (t >= 1f)
                {
                    _picture.texture = _next.texture;
                    _next.enabled = false;
                    _fadeTime = -1f;
                    _rotateAt = now + RotateSeconds;
                    _shineStart = now;
                }
            }
            UpdateShine(now);
        }

        void UpdateShine(float now)
        {
            float width = _shineClip.rect.width;
            float cycle = now - _shineStart;
            if (_fadeTime >= 0f || cycle < 0f || width <= 0f)
            {
                _shine.anchoredPosition = new Vector2(-_shine.sizeDelta.x, 0f);
                return;
            }
            float t = (cycle % ShinePeriod) / ShineSweep;
            if (t > 1f)
                t = 1f;
            float eased = t * t * (3f - 2f * t);
            float from = -_shine.sizeDelta.x;
            float to = width + _shine.sizeDelta.x;
            _shine.anchoredPosition = new Vector2(Mathf.Lerp(from, to, eased), 0f);
        }

        void OpenStore()
        {
            if (!_visible || _group.alpha < 0.5f || _promos.Length == 0)
                return;
            Debug.Log($"[Promo] Open {_promos[_index].Url}");
            Application.OpenURL(_promos[_index].Url);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        static RawImage NewImage(string name, Transform parent)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            Stretch(image.rectTransform);
            return image;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
