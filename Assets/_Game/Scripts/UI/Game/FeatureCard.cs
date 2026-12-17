using System;
using System.Collections.Generic;
using BottleSort.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Карточка «Новое!» при первой встрече с фишкой: название, правило одной фразой и «Понятно».
    // Пока она открыта, поле не нажимается; закрывается кнопкой или тапом мимо.
    public sealed class FeatureCard : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform panel;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text rule;
        [SerializeField] Button okButton;
        [SerializeField] Button backdrop;

        Action _closed;

        public bool IsOpen { get; private set; }

        void Awake()
        {
            okButton.onClick.AddListener(Close);
            backdrop.onClick.AddListener(Close);
            HideNow();
        }

        public void Show(string feature, Action closed)
        {
            _closed = closed;
            title.text = Loc.Get("feature_" + feature);
            rule.text = Loc.Get("feature_" + feature + "_rule");
            IsOpen = true;
            gameObject.SetActive(true);
            // В префабе группа сохранена неактивной — без этого «Понятно» видно, но нажатия не доходят.
            group.interactable = true;
            group.blocksRaycasts = true;
            group.alpha = 0f;
            Tweens.Fade(group, 1f, 0.2f);
            panel.localScale = Vector3.one * 0.9f;
            Tweens.Scale(panel, Vector3.one, 0.35f, Ease.OutBack);
            UiFeedback.Play(UiSound.Reward);
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            group.interactable = false;
            group.blocksRaycasts = false;
            Tweens.Fade(group, 0f, 0.18f);
            UiFeedback.Play(UiSound.Select);
            var closed = _closed;
            _closed = null;
            closed?.Invoke();
        }

        public void HideNow()
        {
            IsOpen = false;
            _closed = null;
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        // Фишки в том порядке, в каком про них рассказываем, если на уровне их несколько
        static readonly string[] Order =
        {
            LevelParams.Hidden, LevelParams.Ice, LevelParams.Lock, LevelParams.Tint, LevelParams.Cloth,
            LevelParams.ColoredLock, LevelParams.Pipette, LevelParams.Plaster, LevelParams.Cocoon, LevelParams.Hourglass, LevelParams.FiveLayers, LevelParams.MoveLimit,
            LevelParams.Stone, LevelParams.Chain, LevelParams.Bomb
        };

        // Карточки появились в 2.0.4. Кто уже прошёл уровень, где фишку вводят, про неё знает: такие сразу отмечаем.
        // Ткань новая для всех, про неё расскажем каждому.
        public static void MarkKnownFeatures(PlayerData data)
        {
            if (data.featureCardsVersion >= 1)
                return;
            data.featureCardsVersion = 1;
            foreach (var pair in LevelParams.IntroLevel)
                if (pair.Key != LevelParams.Cloth && pair.Value < LevelParams.HardBlockFrom && data.highestUnlocked > pair.Value && !data.seenFeatures.Contains(pair.Key))
                    data.seenFeatures.Add(pair.Key);
            data.Save();
        }

        // Первая ещё не показанная фишка уровня и бутылка, на которую показать рукой (-1 — фишка на весь уровень)
        public static bool TryPickNew(GeneratedLevel level, PlayerData data, out string feature, out int bottle)
        {
            var present = LevelAudit.FeaturesIn(level);
            foreach (string candidate in Order)
            {
                if (!present.Contains(candidate) || data.seenFeatures.Contains(candidate))
                    continue;
                feature = candidate;
                bottle = BottleWith(level.State, candidate);
                return true;
            }
            feature = null;
            bottle = -1;
            return false;
        }

        static int BottleWith(LevelState state, string feature)
        {
            for (int i = 0; i < state.BottleCount; i++)
            {
                var b = state[i];
                bool has = feature == LevelParams.Plaster ? b.IsPlaster
                    : feature == LevelParams.Cocoon ? b.IsCocoon
                    : feature == LevelParams.Hidden ? b.HiddenCount > 0
                    : feature == LevelParams.Ice ? b.FrozenTurns > 0
                    : feature == LevelParams.Lock ? b.IsLocked && b.LockColor == Palette.AnyColor
                    : feature == LevelParams.ColoredLock ? b.IsLocked && b.LockColor != Palette.AnyColor
                    : feature == LevelParams.Tint ? b.AcceptColor != Palette.AnyColor
                    : feature == LevelParams.Cloth ? b.ClothLeft > 0
                    : feature == LevelParams.Pipette ? b.PourLimit > 0
                    : feature == LevelParams.Stone ? b.Stones > 0
                    : feature == LevelParams.Chain ? b.Chain > 0 && !b.IsEmpty
                    : feature == LevelParams.Bomb ? b.Fuse > 0
                    : feature == LevelParams.Hourglass && b.FlipsLeft > 0;
                if (has)
                    return i;
            }
            return -1;
        }
    }
}
