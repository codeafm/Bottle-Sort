// Мобильные SDK; в браузере вместо них Playgama Bridge.
#if !UNITY_WEBGL
using BottleSort.Services;
using Firebase;
using UnityEngine;

namespace BottleSort.Integrations
{
    // Рейтинг ходит в Firestore по REST, ключ и проект берём из того же конфига Firebase, что у аналитики.
    static class FirebaseLeaderboardKeys
    {
#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register()
        {
            FirebaseReady.Then((ok, problem) =>
            {
                if (!ok)
                {
                    Debug.LogWarning("[Leaderboard] Firebase is not available: " + problem);
                    return;
                }
                var options = FirebaseApp.DefaultInstance.Options;
                Leaderboard.Configure(options.ApiKey, options.ProjectId);
            });
        }
#endif
    }
}

#endif
