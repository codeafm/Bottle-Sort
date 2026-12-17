using System;
using BottleSort.Core;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    public sealed class MainMenuScreen : UiScreen
    {
        public const int TotalLevels = LevelParams.LastPrebuiltLevel;

        const float IntroShortSpeed = 1.8f;

        static readonly string[] HeroLayouts = { "CCB", "KPPK", "YORR", "GLG", "BBCB" };

        [SerializeField] Button settingsButton;
        [SerializeField] Button profileButton;
        [SerializeField] Button levelsButton;
        // Сундук за звёзды: сколько из 30 уже набрано до следующего.
        [SerializeField] Button chestButton;
        [SerializeField] RectTransform chestFill;
        [SerializeField] TMP_Text chestProgress;
        [SerializeField] Button coinsButton;
        [SerializeField] TMP_Text coins;
        [SerializeField] Button giftButton;
        [SerializeField] GameObject giftBadge;
        [SerializeField] Button playButton;
        [SerializeField] LocalizedText playLevel;
        [SerializeField] BottleStubView[] heroBottles;
        [SerializeField] Toast toast;
        // Появление элементов меню после заставки и после игры; при переходах внутри сцены не играет.
        [SerializeField] ScreenMotion intro;

        bool _introPlayed;

        public override ScreenId Id => ScreenId.Menu;
        // Куда летят монеты из наград (колесо, подарок дня).
        public RectTransform CoinsTarget => (RectTransform)coinsButton.transform;
        public override Theme? BackdropTheme => LevelPlan.PlayerTheme ?? Theme.Navy;

        void Awake()
        {
            toast.MakeCompact(820f);
            settingsButton.onClick.AddListener(() => Router.ShowPopup(ScreenId.Settings));
            profileButton.onClick.AddListener(() => Router.Show(ScreenId.Profile));
            levelsButton.onClick.AddListener(() => Router.Show(ScreenId.Levels));
            chestButton.onClick.AddListener(() =>
            {
                int left = EconomyRules.StarsPerChest - PlayerData.Current.TotalStars % EconomyRules.StarsPerChest;
                toast.Show(Loc.Format("toast_chest_left", left));
            });
            // Как во Flutter: тап по монетам или зелёному «+» — монеты за рекламу. Магазин — во вкладке снизу.
            coinsButton.onClick.AddListener(OfferCoinsForAd);
            playButton.onClick.AddListener(() => Router.PlayLevel(PlayerData.Current.highestUnlocked));
            giftButton.onClick.AddListener(OpenDailyGift);
        }

        void OnEnable() => PlayerData.Changed += Refresh;
        void OnDisable() => PlayerData.Changed -= Refresh;

        protected override void OnOpen()
        {
            Refresh();
            ShowHeroBottles();
            if (_introPlayed || intro == null)
                return;
            _introPlayed = true;
            // После заставки — полное появление, после игры — короткое. Начинаем, когда кадр прошлой сцены почти растворился.
            float speed = SceneLoader.PreviousScene == SceneLoader.GameScene ? IntroShortSpeed : 1f;
            intro.Play(speed, null, SceneLoader.IsBusy ? SceneLoader.RevealDelay : 0f);
        }

        public override void FillForEditor()
        {
            Refresh();
            ShowHeroBottles();
        }

        void ShowHeroBottles()
        {
            for (int i = 0; i < heroBottles.Length && i < HeroLayouts.Length; i++)
            {
                var bottle = new Bottle(4);
                foreach (char letter in HeroLayouts[i])
                    bottle.Push(Palette.FromLetter(letter));
                heroBottles[i].Show(bottle, 4);
            }
        }

        void Refresh()
        {
            var data = PlayerData.Current;
            coins.text = Loc.Number(data.coins);
            playLevel.SetKey("menu_play_level", data.highestUnlocked);
            int collected = data.TotalStars % EconomyRules.StarsPerChest;
            chestProgress.text = $"{collected}/{EconomyRules.StarsPerChest}";
            chestFill.anchorMax = new Vector2(collected / (float)EconomyRules.StarsPerChest, 1f);
            // Красная «1» — подарок дня ещё не забран. Вращения колеса показывает нижняя навигация.
            giftBadge.SetActive(DailyRewards.GiftAvailable(data, DateTime.Now));
        }

        const int FlyingCoins = 8;

        void OfferCoinsForAd()
        {
            // Ролик ещё не пришёл (или после прошлого показа грузится следующий) — говорим об этом сразу.
            if (!AdLoadingHint.Check(toast))
                return;

            var popup = Router.Get<RewardPopup>();
            popup.Setup("coins_ad_title", "coins_ad_text", new RewardBundle(CoinAdOffer.Coins), "coins_ad_watch",
                () => WatchAdForCoins(popup));
            // Сколько монет игрок уже получил из игры и за рекламу — видно на его скриншоте.
            var data = PlayerData.Current;
            popup.SetSubtitleArgs(Loc.Number(data.coinsFromGame), Loc.Number(data.coinsFromAds));
            popup.AllowDismiss();
            Router.ShowPopup(ScreenId.Reward);
        }

        void WatchAdForCoins(RewardPopup popup)
        {
            var from = popup.CoinIcon.position;
            var icon = popup.CoinIcon.Find("Icon");
            if (!AdLoadingHint.Check(toast))
                return;
            RewardedAds.Show("Монеты за рекламу", watched =>
            {
                var data = PlayerData.Current;
                if (!watched)
                {
                    toast.ShowKey("toast_coins_ad_failed", 2.2f);
                    return;
                }
                int before = data.coins;
                CoinAdOffer.Grant(data, DateTime.Now);
                FlyCoinsIn(from, icon != null ? icon.GetComponent<Image>() : null, before, data.coins);
            });
        }

        // Монеты уже начислены и сохранены, счётчик догоняет их, пока они летят.
        void FlyCoinsIn(Vector3 from, Image template, int before, int after)
        {
            coins.text = Loc.Number(before);
            if (template == null)
            {
                coins.text = Loc.Number(after);
                UiFeedback.Play(UiSound.Coin);
                return;
            }
            CoinFlight.Fly((RectTransform)transform, template, from, CoinsTarget.position, CoinsTarget, FlyingCoins, index =>
            {
                // В звуке уже звенит горсть монет, поэтому он один на всю стаю.
                if (index == 0)
                    UiFeedback.Play(UiSound.Coin);
                int shown = before + (after - before) * (index + 1) / FlyingCoins;
                coins.text = Loc.Number(shown);
                if (index == FlyingCoins - 1)
                    Haptics.Light();
            });
        }

        void OpenDailyGift()
        {
            var data = PlayerData.Current;
            if (!DailyRewards.GiftAvailable(data, DateTime.Now))
            {
                toast.ShowKey("toast_gift_taken", 1.8f);
                return;
            }

            var popup = Router.Get<RewardPopup>();
            popup.SetupChoice("daily_gift_title", "daily_gift_text", EconomyRules.DailyGift,
                "reward_double_ad", WatchAdForDoubleGift,
                "gift_claim", () => ClaimGift(1));
            popup.AllowDismiss();
            Router.ShowPopup(ScreenId.Reward);
        }

        // Ролик не загружен или не досмотрен — подарок не пропадает, его можно открыть ещё раз.
        void WatchAdForDoubleGift()
        {
            if (!AdLoadingHint.Check(toast))
                return;
            RewardedAds.Show("Подарок ×2", watched =>
            {
                if (watched)
                    ClaimGift(2);
                else
                    toast.ShowKey("toast_coins_ad_failed", 2.2f);
            });
        }

        void ClaimGift(int multiplier)
        {
            if (DailyRewards.TryClaimGift(PlayerData.Current, DateTime.Now, out _, multiplier))
                UiFeedback.Play(UiSound.Reward);
        }
    }
}
