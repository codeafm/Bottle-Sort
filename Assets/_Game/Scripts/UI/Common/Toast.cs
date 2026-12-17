using TMPro;
using UnityEngine;

namespace BottleSort.UI
{
    // Синяя плашка-уведомление: «Цвет собран», «Лёд растаял», «Не хватает монет».
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Toast : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] RectTransform body;

        CanvasGroup _group;
        Vector2 _restPosition;
        float _compactWidth;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _restPosition = body.anchoredPosition;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        // Плашка по ширине текста, по центру и поверх всех иконок экрана (в меню полоса на весь экран резала текст).
        public void MakeCompact(float maxWidth)
        {
            _compactWidth = maxWidth;
            if (!TryGetComponent(out Canvas canvas))
                canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 60;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Center;
        }

        void FitToText()
        {
            var parent = body.parent as RectTransform;
            if (parent == null)
                return;
            const float paddingX = 64f;
            const float paddingY = 34f;
            float width = Mathf.Min(_compactWidth, label.GetPreferredValues(label.text, _compactWidth - paddingX, 0f).x + paddingX);
            float height = label.GetPreferredValues(label.text, width - paddingX, 0f).y + paddingY;
            var size = body.sizeDelta;
            size.x = width - parent.rect.width * (body.anchorMax.x - body.anchorMin.x);
            size.y = height - parent.rect.height * (body.anchorMax.y - body.anchorMin.y);
            body.sizeDelta = size;
        }

        public void Show(string text, float seconds = 1.4f)
        {
            label.text = text;
            if (_compactWidth > 0f)
                FitToText();
            Tweens.Kill(this, "hide");
            body.anchoredPosition = _restPosition + new Vector2(0f, 20f);
            Tweens.Move(body, _restPosition, 0.25f);
            Tweens.Fade(_group, 1f, 0.25f);
            Tweens.Delay(this, "hide", seconds, () => Tweens.Fade(_group, 0f, 0.25f));
        }

        public void ShowKey(string key, float seconds = 1.4f) => Show(Loc.Get(key), seconds);

        public void HideNow()
        {
            Tweens.Kill(this);
            Tweens.Kill(_group);
            _group.alpha = 0f;
        }
    }
}
