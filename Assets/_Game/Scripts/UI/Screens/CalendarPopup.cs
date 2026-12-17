using System;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // 7-дневный бонус: каждый день одна награда, 60…180 монет. Пропуск дня серию не сбрасывает.
    // Вкладка нижней навигации: открывается экраном, как магазин, а не окном поверх меню.
    public sealed class CalendarPopup : UiScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button dimmer;
        [SerializeField] Button claimButton;
        [SerializeField] LocalizedText claimLabel;
        [SerializeField] CanvasGroup claimGroup;
        // Вторая (синяя) кнопка и иконка видео для «×2 за рекламу или обычно».
        [SerializeField] AdChoiceButtons adChoice;
        // По одному на день, с первого по седьмой.
        [SerializeField] LocalizedText[] dayLabels;
        [SerializeField] TMP_Text[] amounts;
        [SerializeField] UiGradient[] tiles;
        [SerializeField] GameObject[] checks;
        [SerializeField] GameObject[] todayGlows;
        // Лента недели сворачивается в свиток, когда награда за сегодня забрана
        [SerializeField] WeeklyScroll scroll;

        bool _adOffer;
        int _today = -1;

        // Сегодняшняя карточка мягко «дышит», чтобы было видно, что её можно забрать.
        void Update()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                float scale = i == _today ? 1f + 0.035f * Mathf.Sin(Time.unscaledTime * 3.2f) : 1f;
                tiles[i].transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        public override ScreenId Id => ScreenId.Calendar;

        void Awake()
        {
            closeButton.onClick.AddListener(Close);
            dimmer.onClick.AddListener(Close);
            claimButton.onClick.AddListener(() =>
            {
                if (DailyRewards.CalendarClaimedToday(PlayerData.Current, DateTime.Now))
                {
                    if (scroll != null)
                        scroll.Collapse(true);
                }
                else if (_adOffer)
                    ClaimDoubleForAd();
                else
                    Claim(1);
            });
            if (adChoice == null)
                Debug.LogWarning("[CalendarPopup] No AdChoiceButtons in the card, the ad x2 offer is off");
        }

        protected override void OnOpen()
        {
            Refresh();
            if (scroll == null)
                return;
            if (DailyRewards.CalendarClaimedToday(PlayerData.Current, DateTime.Now))
                scroll.Collapse(false);
            else
                scroll.Expand(false);
        }

        public override void FillForEditor() => Refresh();

        // Бонус стоит в навигации справа от Главной, поэтому меню приезжает слева.
        void Close() => Router.Slide(ScreenId.Menu, -1);

        void Refresh()
        {
            var data = PlayerData.Current;
            var today = DateTime.Now;
            bool claimedToday = DailyRewards.CalendarClaimedToday(data, today);
            int next = DailyRewards.CalendarDay(data);
            // Сегодня забрали седьмой день — счётчик уже ушёл на первый, а на экране вся неделя собрана.
            int claimedUpTo = claimedToday && next == 1 ? EconomyRules.CalendarDays : next - 1;
            int todayDay = claimedToday ? claimedUpTo : next;

            _today = -1;
            for (int i = 0; i < amounts.Length; i++)
            {
                int day = i + 1;
                bool claimed = day <= claimedUpTo;
                bool isToday = day == todayDay;
                dayLabels[i].SetKey("calendar_day", day);
                amounts[i].text = Loc.Number(EconomyRules.CalendarCoins(day));
                checks[i].SetActive(claimed);
                todayGlows[i].SetActive(isToday && !claimed);
                if (isToday && !claimed)
                    _today = i;
                if (isToday && !claimed)
                    // Плитки — светлые карточки из набора, цвет только подкрашивает: сегодня золото, собрано — зелень.
                    tiles[i].SetColors(UiColors.Hex("#FFF3B0"), UiColors.Hex("#FFC64A"));
                else if (claimed)
                    tiles[i].SetColors(UiColors.Hex("#D8FFC4"), UiColors.Hex("#8FE07A"));
                else
                    tiles[i].SetColors(Color.white, UiColors.Hex("#E3ECFF"));
            }

            // Уже забрали: кнопка «Завтра ещё» просто сворачивает свиток
            claimButton.interactable = !claimedToday || scroll != null;
            claimGroup.alpha = claimedToday && scroll == null ? 0.55f : 1f;
            // Зелёная — «×2 за рекламу», под ней обычное «Забрать». Без второй кнопки — просто «Забрать».
            if (claimedToday || adChoice == null)
            {
                if (adChoice != null)
                    adChoice.ShowSingle();
                claimLabel.SetKey(claimedToday ? "calendar_tomorrow" : "gift_claim");
                _adOffer = false;
            }
            else
            {
                claimLabel.SetKey("reward_double_ad");
                adChoice.ShowPair("gift_claim", () => Claim(1));
                _adOffer = true;
            }
        }

        void ClaimDoubleForAd()
        {
            if (!AdLoadingHint.Check(claimButton))
                return;
            claimButton.interactable = false;
            RewardedAds.Show("Календарь ×2", watched =>
            {
                if (watched)
                    Claim(2);
                else
                    Refresh();
            });
        }

        void Claim(int multiplier)
        {
            if (!DailyRewards.TryClaimCalendar(PlayerData.Current, DateTime.Now, out _, multiplier))
                return;
            UiFeedback.Play(UiSound.Coin);
            Refresh();
            if (scroll != null)
                Tweens.Delay(this, "scroll", 0.7f, () => scroll.Collapse(true));
        }
    }
}
