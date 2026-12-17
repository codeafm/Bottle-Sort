using BottleSort.UI;
using UnityEngine;
#if UNITY_WEBGL
using Playgama;
using Playgama.Modules.Platform;
#endif

namespace BottleSort.Services
{
    // Веб-версия для Playgama: язык, звук и пауза приходят от площадки через Bridge,
    // вход в аккаунты, уведомления и внешние ссылки там не нужны.
    public static class WebPlatform
    {
        public const bool IsWeb =
#if UNITY_WEBGL
            true;
#else
            false;
#endif

        static bool _gameReadySent;
        static bool _platformPaused;
        static bool _platformMuted;
        static bool _adPlaying;

        public static void Initialize()
        {
#if UNITY_WEBGL
            _platformMuted = !Bridge.platform.isAudioEnabled;
            Bridge.platform.audioStateChanged += enabled =>
            {
                _platformMuted = !enabled;
                ApplyPause();
            };
            Bridge.platform.pauseStateChanged += paused =>
            {
                _platformPaused = paused;
                ApplyPause();
                if (!paused)
                    return;
                PlayerData.Current.Save();
                SaveService.FlushWeb();
            };
            ApplyPause();
            ScreenRouter.ScreenShown += (screen, animated) => UpdateGameplay(screen.Router);
            ScreenRouter.PopupsChanged += UpdateGameplay;
#endif
        }

        static bool _inLevel;

        // Яндекс требует GameplayAPI: start, пока игрок решает уровень, stop в меню, на победе и под попапами.
        // Bridge переводит сюда события уровня и на других площадках.
        static void UpdateGameplay(ScreenRouter router)
        {
            bool inLevel = router != null && router.Current != null && router.Current.Id == ScreenId.Game && !router.HasPopup;
            if (inLevel == _inLevel)
                return;
            _inLevel = inLevel;
#if UNITY_WEBGL
            Bridge.platform.SendMessage(inLevel ? PlatformMessage.LevelStarted : PlatformMessage.LevelPaused);
#endif
        }

        // Площадка сама решает язык игрока; всё, кроме русского, — английский.
        public static bool TryGetLanguage(out Language language)
        {
#if UNITY_WEBGL
            string code = Bridge.platform.language ?? "";
            language = code.StartsWith("ru") || code.StartsWith("uk") || code.StartsWith("be") ? Language.Ru : Language.En;
            return true;
#else
            language = Language.En;
            return false;
#endif
        }

        // Первый кадр, где можно играть, — главное меню после заставки.
        public static void SendGameReady()
        {
            if (_gameReadySent)
                return;
            _gameReadySent = true;
#if UNITY_WEBGL
            Bridge.platform.SendMessage(PlatformMessage.GameReady);
#endif
        }

        public static void SetAdPlaying(bool playing)
        {
            _adPlaying = playing;
            ApplyPause();
        }

        static void ApplyPause()
        {
            AudioListener.pause = _adPlaying || _platformPaused;
            AudioListener.volume = _platformMuted ? 0f : 1f;
            Time.timeScale = _adPlaying || _platformPaused ? 0f : 1f;
        }
    }
}
