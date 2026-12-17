using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BottleSort.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace BottleSort.Services
{
    // Таблица лидеров в Firestore через REST: анонимный вход Firebase Auth, документ leaderboard/{uid}
    // с именем, аватаром, рамкой, страной и звёздами. Ключ и проект подставляет Integrations из настроек Firebase,
    // без них (редактор, нет сети) таблица просто пустая и экран показывает только самого игрока.
    // В консоли Firebase нужно включить Authentication → Anonymous и Firestore с правилами из Docs/LEADERBOARD.md.
    public static class Leaderboard
    {
        public const int TopSize = 100;
        const string Collection = "leaderboard";
        const string RefreshKey = "lb_refresh";
        const string UidKey = "lb_uid";

        [Serializable]
        public sealed class Entry
        {
            public string uid;
            public string name;
            public string avatar;
            public string frame;
            public string country;
            public int score;
            public int level;
        }

        static string _apiKey;
        static string _project;
        static string _idToken;
        static float _tokenUntil;
        static Runner _runner;
        static bool _submitQueued;

        public static bool Available => !string.IsNullOrEmpty(_apiKey) && !string.IsNullOrEmpty(_project);
        internal static string ApiKey => _apiKey;
        internal static string ProjectId => _project;

        // Сервер ответил, но отказал (вход или база не включены в консоли Firebase) — дело не в интернете игрока.
        public static bool ServerRefused { get; private set; }
        public static string MyUid => PlayerPrefs.GetString(UidKey, "");
        public static event Action Configured;

        public static void Configure(string apiKey, string projectId)
        {
            _apiKey = apiKey;
            _project = projectId;
            PlayerData.Changed -= QueueSubmit;
            PlayerData.Changed += QueueSubmit;
            Configured?.Invoke();
            QueueSubmit();
        }

        // Звёзды — очки рейтинга: их нельзя «накрутить» деньгами и они растут вместе с прохождением.
        public static int ScoreOf(PlayerData data) => data.TotalStars;

        static string _myCountry;

        // Страна игрока: на Android — по сети оператора, затем по часовому поясу (телефон ставит его сам по месту),
        // затем SIM и регион в настройках, в крайнем случае по языку.
        public static string MyCountry => _myCountry ??= CountryOfDevice();

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern string BSRegionCode();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern string BSTimeZoneName();
#endif

        static string TimeZoneName()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return BSTimeZoneName();
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var zones = new AndroidJavaClass("java.util.TimeZone"))
                using (var zone = zones.CallStatic<AndroidJavaObject>("getDefault"))
                    return zone.Call<string>("getID");
            }
            catch (Exception)
            {
                return null;
            }
#else
            try
            {
                return TimeZoneInfo.Local.Id;
            }
            catch (Exception)
            {
                return null;
            }
#endif
        }

        static string CountryOfTimeZone()
        {
            string zone = TimeZoneName();
            var table = Resources.Load<TextAsset>("Flags/zones");
            if (string.IsNullOrEmpty(zone) || table == null)
                return null;
            foreach (var line in table.text.Split('\n'))
                if (line.Length > zone.Length + 2 && line.StartsWith(zone + " ", StringComparison.Ordinal))
                    return line.Substring(zone.Length + 1, 2);
            return null;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static string NetworkCountry()
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var phone = activity.Call<AndroidJavaObject>("getSystemService", "phone"))
                    return phone?.Call<string>("getNetworkCountryIso");
            }
            catch (Exception)
            {
                return null;
            }
        }
#endif

        static string NativeCountry()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return BSRegionCode();
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var phone = activity.Call<AndroidJavaObject>("getSystemService", "phone"))
                {
                    if (phone != null)
                        foreach (var method in new[] { "getNetworkCountryIso", "getSimCountryIso" })
                        {
                            string iso = phone.Call<string>(method);
                            if (!string.IsNullOrEmpty(iso) && iso.Length == 2)
                                return iso;
                        }
                }
                using (var locale = new AndroidJavaClass("java.util.Locale"))
                using (var current = locale.CallStatic<AndroidJavaObject>("getDefault"))
                    return current.Call<string>("getCountry");
            }
            catch (Exception)
            {
                return null;
            }
#else
            return null;
#endif
        }

        public static string CountryOfDevice()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string network = NetworkCountry();
            if (!string.IsNullOrEmpty(network) && network.Length == 2)
                return network.ToUpperInvariant();
#endif
            string byZone = CountryOfTimeZone();
            if (!string.IsNullOrEmpty(byZone))
                return byZone;
            string native = NativeCountry();
            if (!string.IsNullOrEmpty(native) && native.Length == 2)
                return native.ToUpperInvariant();
            try
            {
                string region = RegionInfo.CurrentRegion.TwoLetterISORegionName;
                if (!string.IsNullOrEmpty(region) && region.Length == 2 && region != "IV")
                    return region.ToUpperInvariant();
            }
            catch (Exception)
            {
                // На части Android-сборок культура инвариантная, тогда берём страну по языку.
            }
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Russian: return "RU";
                case SystemLanguage.Ukrainian: return "UA";
                case SystemLanguage.Belarusian: return "BY";
                case SystemLanguage.German: return "DE";
                case SystemLanguage.French: return "FR";
                case SystemLanguage.Spanish: return "ES";
                case SystemLanguage.Italian: return "IT";
                case SystemLanguage.Portuguese: return "BR";
                case SystemLanguage.Turkish: return "TR";
                case SystemLanguage.Japanese: return "JP";
                case SystemLanguage.Korean: return "KR";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified: return "CN";
                default: return "US";
            }
        }

        // Данные игрока меняются часто (монеты, звёзды), отправляем не чаще раза в несколько секунд.
        static void QueueSubmit()
        {
            if (!Available || _submitQueued)
                return;
            _submitQueued = true;
            Run(SubmitLater());
        }

        static IEnumerator SubmitLater()
        {
            yield return new WaitForSecondsRealtime(4f);
            _submitQueued = false;
            yield return EnsureToken();
            if (_idToken == null)
                yield break;
            var data = PlayerData.Current;
            string body = "{\"fields\":{" +
                          Str("name", Avatars.NameOf(data)) + "," +
                          Str("avatar", data.avatar ?? "") + "," +
                          Str("frame", data.avatarFrame ?? "") + "," +
                          Str("country", MyCountry) + "," +
                          Int("score", ScoreOf(data)) + "," +
                          Int("level", data.highestUnlocked) + "}}";
            using (var request = Request("PATCH", $"{Documents}/{Collection}/{MyUid}", body))
                yield return request.SendWebRequest();
        }

        // country = null — весь мир, иначе только игроки этой страны (нужен составной индекс country + score в Firestore).
        public static void LoadTop(string country, Action<List<Entry>, int> done)
        {
            if (!Available)
            {
                done(new List<Entry>(), 0);
                return;
            }
            Run(LoadTopRoutine(country, done));
        }

        static IEnumerator LoadTopRoutine(string country, Action<List<Entry>, int> done)
        {
            yield return EnsureToken();
            var list = new List<Entry>();
            if (_idToken == null)
            {
                done(list, 0);
                yield break;
            }

            string sameCountry = string.IsNullOrEmpty(country) ? null :
                "{\"fieldFilter\":{\"field\":{\"fieldPath\":\"country\"},\"op\":\"EQUAL\",\"value\":{\"stringValue\":\"" + Escape(country) + "\"}}}";
            string query = "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"" + Collection + "\"}]," +
                           (sameCountry != null ? "\"where\":" + sameCountry + "," : "") +
                           "\"orderBy\":[{\"field\":{\"fieldPath\":\"score\"},\"direction\":\"DESCENDING\"}]," +
                           "\"limit\":" + TopSize + "}}";
            using (var request = Request("POST", Documents + ":runQuery", query))
            {
                yield return request.SendWebRequest();
                ServerRefused = request.result == UnityWebRequest.Result.ProtocolError;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    var rows = JsonUtility.FromJson<QueryRows>("{\"items\":" + request.downloadHandler.text + "}");
                    foreach (var row in rows.items)
                        if (row.document != null && row.document.fields != null)
                            list.Add(row.document.ToEntry());
                }
            }

            // Место игрока: сколько у кого звёзд больше, плюс один.
            int rank = 0;
            int myScore = ScoreOf(PlayerData.Current);
            string above = "{\"fieldFilter\":{\"field\":{\"fieldPath\":\"score\"},\"op\":\"GREATER_THAN\"," +
                           "\"value\":{\"integerValue\":\"" + myScore + "\"}}}";
            string where = sameCountry == null ? above
                : "{\"compositeFilter\":{\"op\":\"AND\",\"filters\":[" + sameCountry + "," + above + "]}}";
            string count = "{\"structuredAggregationQuery\":{\"structuredQuery\":{\"from\":[{\"collectionId\":\"" + Collection +
                           "\"}],\"where\":" + where + "},\"aggregations\":[{\"alias\":\"above\",\"count\":{}}]}}";
            using (var request = Request("POST", Documents + ":runAggregationQuery", count))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    var rows = JsonUtility.FromJson<CountRows>("{\"items\":" + request.downloadHandler.text + "}");
                    if (rows.items.Length > 0 && rows.items[0].result != null)
                        rank = ParseInt(rows.items[0].result.aggregateFields.above.integerValue) + 1;
                }
            }
            done(list, rank);
        }

        static IEnumerator EnsureToken()
        {
            if (_idToken != null && Time.realtimeSinceStartup < _tokenUntil)
                yield break;
            string refresh = PlayerPrefs.GetString(RefreshKey, "");
            if (refresh.Length > 0)
            {
                var form = Encoding.UTF8.GetBytes("grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(refresh));
                using (var request = new UnityWebRequest("https://securetoken.googleapis.com/v1/token?key=" + _apiKey, "POST"))
                {
                    request.uploadHandler = new UploadHandlerRaw(form);
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        var token = JsonUtility.FromJson<RefreshResponse>(request.downloadHandler.text);
                        Remember(token.id_token, token.refresh_token, token.user_id, token.expires_in);
                        yield break;
                    }
                }
            }

            using (var request = new UnityWebRequest("https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + _apiKey, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"returnSecureToken\":true}"));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    ServerRefused = request.result == UnityWebRequest.Result.ProtocolError;
                    Debug.LogWarning("[Leaderboard] sign-in failed: " + request.error + " " + request.downloadHandler.text);
                    yield break;
                }
                var token = JsonUtility.FromJson<SignUpResponse>(request.downloadHandler.text);
                Remember(token.idToken, token.refreshToken, token.localId, token.expiresIn);
            }
        }

        static void Remember(string idToken, string refreshToken, string uid, string expiresIn)
        {
            _idToken = idToken;
            // Токен живёт час, обновляем чуть раньше.
            _tokenUntil = Time.realtimeSinceStartup + Mathf.Max(60f, ParseInt(expiresIn) - 120f);
            PlayerPrefs.SetString(RefreshKey, refreshToken);
            PlayerPrefs.SetString(UidKey, uid);
            PlayerPrefs.Save();
        }

        static string Documents => $"https://firestore.googleapis.com/v1/projects/{_project}/databases/(default)/documents";

        static UnityWebRequest Request(string method, string url, string body)
        {
            var request = new UnityWebRequest(url, method)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 12
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + _idToken);
            return request;
        }

        static string Str(string field, string value) =>
            "\"" + field + "\":{\"stringValue\":\"" + Escape(value) + "\"}";

        static string Int(string field, int value) =>
            "\"" + field + "\":{\"integerValue\":\"" + value.ToString(CultureInfo.InvariantCulture) + "\"}";

        internal static string Escape(string value)
        {
            var builder = new StringBuilder(value.Length + 8);
            foreach (char c in value)
            {
                if (c == '"' || c == '\\')
                    builder.Append('\\').Append(c);
                else if (c < ' ')
                    builder.Append(' ');
                else
                    builder.Append(c);
            }
            return builder.ToString();
        }

        static int ParseInt(string value) =>
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : 0;

        static void Run(IEnumerator routine)
        {
            if (_runner == null)
            {
                var go = new GameObject("Leaderboard");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<Runner>();
            }
            _runner.StartCoroutine(routine);
        }

        sealed class Runner : MonoBehaviour { }

        // Ответы Firestore REST: поля приходят обёрнутыми в {"stringValue": …} / {"integerValue": "…"}.
#pragma warning disable 0649
        [Serializable] sealed class StringValue { public string stringValue; }
        [Serializable] sealed class IntValue { public string integerValue; }

        [Serializable]
        sealed class Fields
        {
            public StringValue name;
            public StringValue avatar;
            public StringValue frame;
            public StringValue country;
            public IntValue score;
            public IntValue level;
        }

        [Serializable]
        sealed class Document
        {
            public string name;
            public Fields fields;

            public Entry ToEntry() => new Entry
            {
                uid = name.Substring(name.LastIndexOf('/') + 1),
                name = fields.name?.stringValue ?? "",
                avatar = fields.avatar?.stringValue ?? "",
                frame = fields.frame?.stringValue ?? "",
                country = fields.country?.stringValue ?? "",
                score = ParseInt(fields.score?.integerValue),
                level = ParseInt(fields.level?.integerValue),
            };
        }

        [Serializable] sealed class QueryRow { public Document document; }
        [Serializable] sealed class QueryRows { public QueryRow[] items; }
        [Serializable] sealed class CountFields { public IntValue above; }
        [Serializable] sealed class CountResult { public CountFields aggregateFields; }
        [Serializable] sealed class CountRow { public CountResult result; }
        [Serializable] sealed class CountRows { public CountRow[] items; }
        [Serializable] sealed class SignUpResponse { public string idToken; public string refreshToken; public string localId; public string expiresIn; }
        [Serializable] sealed class RefreshResponse { public string id_token; public string refresh_token; public string user_id; public string expires_in; }
#pragma warning restore 0649
    }
}
