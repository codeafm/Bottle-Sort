#if UNITY_WEBGL
using System;
using Playgama;
using Playgama.Modules.Advertisement;
using UnityEngine;

namespace BottleSort.Services
{
    // Реклама Playgama Bridge. Ролики площадка грузит и дозирует сама, поэтому Load* пустые,
    // а «готово» значит лишь, что формат вообще есть на этой площадке.
    public sealed class PlaygamaAdsService : IAdsService
    {
        Action _interstitialDone;
        Action<bool> _rewardedDone;
        bool _rewardEarned;
        bool _bannerWanted;

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() => Ads.DeviceServiceFactory = (thread, config) => new PlaygamaAdsService();
#endif

        public bool IsRewardedReady => Bridge.advertisement.isRewardedSupported;
        public bool IsInterstitialReady => Bridge.advertisement.isInterstitialSupported;

        public void Initialize()
        {
            Bridge.advertisement.interstitialStateChanged += OnInterstitialState;
            Bridge.advertisement.rewardedStateChanged += OnRewardedState;
        }

        public void LoadInterstitial()
        {
        }

        public void LoadRewarded(bool playerWaiting)
        {
        }

        public void ShowInterstitial(Action done)
        {
            _interstitialDone = done;
            Bridge.advertisement.ShowInterstitial();
        }

        public void ShowRewarded(Action<bool> done)
        {
            _rewardedDone = done;
            _rewardEarned = false;
            Bridge.advertisement.ShowRewarded();
        }

        void OnInterstitialState(InterstitialState state)
        {
            if (state != InterstitialState.Closed && state != InterstitialState.Failed)
                return;
            var done = _interstitialDone;
            _interstitialDone = null;
            done?.Invoke();
        }

        void OnRewardedState(RewardedState state)
        {
            if (state == RewardedState.Rewarded)
                _rewardEarned = true;
            if (state != RewardedState.Closed && state != RewardedState.Failed)
                return;
            var done = _rewardedDone;
            _rewardedDone = null;
            done?.Invoke(_rewardEarned && state == RewardedState.Closed);
        }

        // Баннер один, внизу страницы, ровно в месте, которое игра держит под баннер.
        // Обновляет его площадка, повторная загрузка с нашей стороны не нужна.
        public void ShowBanner(BannerPlacement placement)
        {
            if (_bannerWanted || !Bridge.advertisement.isBannerSupported)
                return;
            _bannerWanted = true;
            Bridge.advertisement.ShowBanner(BannerPosition.Bottom);
        }

        public void HideBanner()
        {
            if (!_bannerWanted)
                return;
            _bannerWanted = false;
            Bridge.advertisement.HideBanner();
        }

        public void LoadBanner(BannerPlacement placement, Action<bool> done) =>
            done?.Invoke(Bridge.advertisement.isBannerSupported);
    }
}
#endif
