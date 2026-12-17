using System;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Переключатель: дорожка с бегунком или квадратная кнопка (knob пустой) — включено зелёная, выключено серая.
    public sealed class ToggleSwitch : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] UiGradient track;
        [SerializeField] RectTransform knob;
        [SerializeField] float travel = 40f;
        [SerializeField] Color offTop = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] Color offBottom = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] Graphic icon;

        public bool Value { get; private set; }
        public event Action<bool> Changed;

        void Awake() => button.onClick.AddListener(() =>
        {
            SetValue(!Value, true);
            Changed?.Invoke(Value);
        });

        public void SetValue(bool value, bool animated)
        {
            Value = value;
            if (value)
                track.SetColors(UiColors.Hex("#9BFF4F"), UiColors.Hex("#17A523"));
            else
                track.SetColors(offTop, offBottom);
            if (icon != null)
                icon.color = new Color(1f, 1f, 1f, value ? 1f : 0.55f);
            if (knob == null)
            {
                // Квадратная кнопка в ответ на нажатие пружинит.
                if (animated)
                {
                    var target3 = button.transform;
                    target3.localScale = Vector3.one * 0.88f;
                    Tweens.Scale(target3, Vector3.one, 0.25f, Ease.OutBack);
                }
                return;
            }
            var target = new Vector2(value ? travel : -travel, 0f);
            if (animated)
                Tweens.Move(knob, target, 0.18f, Ease.OutBack);
            else
                knob.anchoredPosition = target;
        }
    }
}
