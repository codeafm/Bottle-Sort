using System;
using BottleSort.UI;
using UnityEngine;

namespace BottleSort.Services
{
    public enum CloudAccount
    {
        None,
        GameCenter,
        Google,
    }

    // Вход и сохранение прогресса в облаке. Два вида аккаунта:
    // Game Center (только iPhone, прогресс в iCloud игрока) и Google (iPhone и Android, прогресс в Firestore —
    // с ним прогресс переходит и между iPhone и Android). После входа облачная копия сливается с местной
    // (ProgressMerge), и дальше изменения уходят в облако не чаще раза в 20 секунд и при сворачивании.
    // Имя объекта важно: нативная часть шлёт ответы UnitySendMessage("CloudSave", ...).
    public sealed class CloudSave : MonoBehaviour
    {
        const string AccountKey = "cloud_account";
        const string Separator = "\n<<<save>>>\n";
        const float PushInterval = 20f;

        public static CloudSave Instance { get; private set; }
        public static CloudAccount Account { get; private set; }
        public static bool SignedIn => Account != CloudAccount.None && _ready;
        public static string PlayerName { get; private set; } = "";
        // Последний итог: "" — всё хорошо, "settings" — Game Center входит только через Настройки iPhone, иначе ошибка.
        public static string Problem { get; private set; } = "";
        public static bool Synced { get; private set; }
        public static event Action StateChanged;

        public static bool GameCenterSupported =>
#if UNITY_IOS && !UNITY_EDITOR
            true;
#else
            false;
#endif

        public static bool GoogleSupported =>
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            true;
#else
            false;
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BSGCAuthenticate(bool interactive);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BSGCLoad();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BSGCSave(string json);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BSGoogleSignIn(string clientId, string scheme);
#else
        static void BSGCAuthenticate(bool interactive) { }
        static void BSGCLoad() { }
        static void BSGCSave(string json) { }
#endif

        static bool _ready;
        CloudAccount _pending;
        bool _loaded;
        bool _dirty;
        bool _interactive;
        float _nextPush;

        public static void Create(Transform parent)
        {
            if (Instance != null)
                return;
            var go = new GameObject("CloudSave");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<CloudSave>();
        }

        public static void SignIn(CloudAccount account)
        {
            Problem = "";
            if (Instance == null || account == CloudAccount.None
                || (account == CloudAccount.GameCenter && !GameCenterSupported)
                || (account == CloudAccount.Google && !GoogleSupported))
            {
                Problem = "unsupported";
                StateChanged?.Invoke();
                return;
            }
            if (SignedIn && Account != account)
                SignOut();
            Instance._interactive = true;
            Instance._pending = account;
            if (account == CloudAccount.GameCenter)
                BSGCAuthenticate(true);
            else
                Instance.OpenGoogle();
        }

        // Выход: облако перестаёт обновляться, местный прогресс остаётся на телефоне.
        public static void SignOut()
        {
            if (Account == CloudAccount.Google)
                GoogleAccount.SignOut();
            Account = CloudAccount.None;
            _ready = false;
            PlayerName = "";
            Synced = false;
            Problem = "";
            if (Instance != null)
                Instance._loaded = false;
            PlayerPrefs.DeleteKey(AccountKey);
            PlayerPrefs.Save();
            StateChanged?.Invoke();
        }

        void Start()
        {
            PlayerData.Changed += MarkDirty;
            // Кто уже входил, того впускаем молча при каждом запуске.
            var saved = (CloudAccount)PlayerPrefs.GetInt(AccountKey, 0);
            _pending = saved;
            if (saved == CloudAccount.GameCenter && GameCenterSupported)
                BSGCAuthenticate(false);
            else if (saved == CloudAccount.Google && GoogleSupported && GoogleAccount.HasStoredLogin)
                StartCoroutine(GoogleAccount.Resume(ok =>
                {
                    if (ok)
                        OnAuthenticated(GoogleAccount.Name);
                    else
                        OnAuthFailed("silent");
                }));
        }

        void OnDestroy()
        {
            PlayerData.Changed -= MarkDirty;
            if (Instance == this)
                Instance = null;
        }

        void MarkDirty() => _dirty = true;

        void Update()
        {
            if (SignedIn && _loaded && _dirty && Time.unscaledTime >= _nextPush)
                Push();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && SignedIn && _loaded && _dirty)
                Push();
        }

        void OpenGoogle()
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                BSGoogleSignIn(GoogleAccount.IosClientId, GoogleAccount.IosScheme);
#elif UNITY_ANDROID && !UNITY_EDITOR
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var signIn = new AndroidJavaClass("com.codeafm.bottlesort.BSGoogleSignIn"))
                    signIn.CallStatic("signIn", activity, GoogleAccount.WebClientId);
#endif
            }
            catch (Exception error)
            {
                OnAuthFailed(error.Message);
            }
        }

        void Load()
        {
            if (Account == CloudAccount.GameCenter)
            {
                BSGCLoad();
                return;
            }
            StartCoroutine(GoogleAccount.Load((ok, json) =>
            {
                if (ok)
                    OnLoaded(json);
                else
                    OnLoadFailed(json);
            }));
        }

        void Push()
        {
            _dirty = false;
            _nextPush = Time.unscaledTime + PushInterval;
            string json = JsonUtility.ToJson(PlayerData.Current);
            if (Account == CloudAccount.GameCenter)
            {
                BSGCSave(json);
                return;
            }
            StartCoroutine(GoogleAccount.Save(json, (ok, error) =>
            {
                if (ok)
                    OnSaved("");
                else
                    OnSaveFailed(error);
            }));
        }

        // Ответы нативной части
        void OnAuthenticated(string name)
        {
            Account = _pending == CloudAccount.None ? CloudAccount.GameCenter : _pending;
            _ready = true;
            PlayerName = name ?? "";
            Problem = "";
            _interactive = false;
            PlayerPrefs.SetInt(AccountKey, (int)Account);
            PlayerPrefs.Save();
            StateChanged?.Invoke();
            if (!_loaded)
                Load();
        }

        // Android: Google отдал ID-токен, меняем его на вход в Firebase.
        void OnGoogleToken(string googleIdToken)
        {
            StartCoroutine(GoogleAccount.SignInWithGoogle(googleIdToken, (ok, nameOrError) =>
            {
                if (ok)
                    OnAuthenticated(nameOrError);
                else
                    OnAuthFailed(nameOrError);
            }));
        }

        // iPhone: из окна Google пришли «код\nverifier\nredirect».
        void OnGoogleCode(string message)
        {
            var parts = message.Split('\n');
            if (parts.Length < 3)
            {
                OnAuthFailed("google: bad answer");
                return;
            }
            StartCoroutine(GoogleAccount.ExchangeCode(parts[0], parts[1], parts[2], (ok, nameOrError) =>
            {
                if (ok)
                    OnAuthenticated(nameOrError);
                else
                    OnAuthFailed(nameOrError);
            }));
        }

        void OnAuthFailed(string reason)
        {
            // Тихая проверка и закрытое игроком окно — не ошибка, ничего не показываем.
            bool quiet = reason == "silent" || reason == "cancel";
            if (!quiet)
                Debug.LogWarning("[CloudSave] sign-in failed: " + reason);
            Problem = _interactive && !quiet ? reason ?? "" : "";
            _interactive = false;
            if (!SignedIn)
                _ready = false;
            StateChanged?.Invoke();
        }

        void OnLoaded(string joined)
        {
            var data = PlayerData.Current;
            bool changed = false;
            if (!string.IsNullOrEmpty(joined))
                foreach (var part in joined.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries))
                {
                    try
                    {
                        changed |= ProgressMerge.Into(data, JsonUtility.FromJson<PlayerData>(part));
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning("[CloudSave] bad cloud copy: " + error.Message);
                    }
                }
            _loaded = true;
            Synced = true;
            if (changed)
                data.Save();
            // Облако получает слитую версию сразу: так закрываются и конфликты между устройствами.
            Push();
            StateChanged?.Invoke();
        }

        void OnLoadFailed(string error)
        {
            Debug.LogWarning("[CloudSave] load failed: " + error);
            Problem = error ?? "";
            StateChanged?.Invoke();
        }

        void OnSaved(string _)
        {
            Synced = true;
            StateChanged?.Invoke();
        }

        void OnSaveFailed(string error)
        {
            Debug.LogWarning("[CloudSave] save failed: " + error);
            _dirty = true;
        }
    }
}
