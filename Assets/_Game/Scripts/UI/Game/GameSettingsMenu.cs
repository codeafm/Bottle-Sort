using System;
using BottleSort.Services;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Шестерёнка в шапке игры: по тапу экран темнеет, шестерёнка поворачивается, из-под неё столбиком
    // выезжают звук, музыка, вибрация и выход в меню. Тап мимо — всё уезжает обратно.
    public sealed class GameSettingsMenu : MonoBehaviour
    {
        const float OpenTime = 0.32f;
        const float Step = 0.045f;

        [Serializable]
        public sealed class Toggle
        {
            public Button button;
            public Image face;
            public Image icon;
        }

        [SerializeField] Button gear;
        [SerializeField] RectTransform gearIcon;
        [SerializeField] Button dimmer;
        [SerializeField] CanvasGroup dimmerGroup;
        [SerializeField] RectTransform[] items;
        [SerializeField] float spacing = 150f;
        [SerializeField] Toggle sound;
        [SerializeField] Toggle music;
        [SerializeField] Toggle vibration;
        [SerializeField] Button home;

        bool _open;
        float _progress;

        public event Action HomePressed;
        public bool IsOpen => _open;

        void Awake()
        {
            gear.onClick.AddListener(() => SetOpen(!_open));
            dimmer.onClick.AddListener(() => SetOpen(false));
            sound.button.onClick.AddListener(() => Change(d => d.soundsOn = !d.soundsOn));
            music.button.onClick.AddListener(() => Change(d => d.musicOn = !d.musicOn));
            vibration.button.onClick.AddListener(() =>
            {
                Change(d => d.vibrationOn = !d.vibrationOn);
                if (PlayerData.Current.vibrationOn)
                    Haptics.Light();
            });
            home.onClick.AddListener(() =>
            {
                SetOpen(false, false);
                HomePressed?.Invoke();
            });
            Apply(0f);
        }

        void OnDisable() => SetOpen(false, false);

        public void SetOpen(bool open, bool animated = true)
        {
            if (open == _open && animated)
                return;
            _open = open;
            if (open)
                RefreshToggles();
            dimmer.gameObject.SetActive(true);
            dimmerGroup.blocksRaycasts = open;
            float from = _progress;
            float to = open ? 1f : 0f;
            if (!animated || !Application.isPlaying)
            {
                Apply(to);
                return;
            }
            Tweens.Run(this, "open", OpenTime, t => Apply(Mathf.LerpUnclamped(from, to, t)),
                open ? Ease.OutBack : Ease.OutCubic);
        }

        // progress 0 — всё спрятано под шестерёнкой, 1 — столбик раскрыт. Кнопки идут лесенкой с запаздыванием.
        void Apply(float progress)
        {
            _progress = progress;
            dimmerGroup.alpha = Mathf.Clamp01(progress);
            if (progress <= 0.001f)
                dimmer.gameObject.SetActive(false);
            gearIcon.localRotation = Quaternion.Euler(0f, 0f, -90f * progress);
            for (int i = 0; i < items.Length; i++)
            {
                float local = Mathf.Clamp01((progress - i * Step) / (1f - i * Step));
                if (progress > 1f)
                    local = progress;
                items[i].anchoredPosition = new Vector2(0f, -spacing * (i + 1) * local);
                items[i].localScale = Vector3.one * Mathf.Clamp(local, 0f, 1.2f);
                items[i].gameObject.SetActive(progress > 0.001f);
            }
        }

        void Change(Action<PlayerData> apply)
        {
            apply(PlayerData.Current);
            PlayerData.Current.Save();
            RefreshToggles();
        }

        void RefreshToggles()
        {
            var data = PlayerData.Current;
            Show(sound, data.soundsOn);
            Show(music, data.musicOn);
            Show(vibration, data.vibrationOn);
        }

        // Выключенное — серое и полупрозрачное, как погасшая лампочка.
        static void Show(Toggle toggle, bool on)
        {
            toggle.face.color = on ? Color.white : new Color(0.55f, 0.58f, 0.68f, 1f);
            var color = toggle.icon.color;
            color.a = on ? 1f : 0.45f;
            toggle.icon.color = color;
        }
    }
}
