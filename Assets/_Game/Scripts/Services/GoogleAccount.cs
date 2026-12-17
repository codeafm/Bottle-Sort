using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BottleSort.Services
{
    // Аккаунт Google поверх Firebase (REST, без SDK): ID-токен Google меняем на вход в Firebase,
    // прогресс храним в Firestore saves/{uid} одной строкой JSON. Ключ Firebase берём у Leaderboard.
    // После первого входа держим refresh-токен Firebase, и дальше вход тихий, без окна Google.
    public static class GoogleAccount
    {
        // Web client ID проекта bottle-sort из Firebase → Authentication → Google. Он публичный.
        public const string WebClientId = "115774090987-kb3g1gkfas3fj6rft1jvc9ih30bdnkgn.apps.googleusercontent.com";

        // iOS-клиент из Google Cloud (создан Firebase для com.codeafm.bottlesort); схема — его ID задом наперёд.
        public const string IosClientId = "115774090987-m83e2vgnlksrchf1php11hih0bh4q7nc.apps.googleusercontent.com";
        public const string IosScheme = "com.googleusercontent.apps.115774090987-m83e2vgnlksrchf1php11hih0bh4q7nc";

        const string RefreshKey = "google_refresh";
        const string UidKey = "google_uid";
        const string NameKey = "google_name";

        static string _idToken;
        static float _tokenUntil;

        public static bool HasStoredLogin => PlayerPrefs.GetString(RefreshKey, "").Length > 0;
        public static string Uid => PlayerPrefs.GetString(UidKey, "");
        public static string Name => PlayerPrefs.GetString(NameKey, "");

        static string Documents => $"https://firestore.googleapis.com/v1/projects/{Leaderboard.ProjectId}/databases/(default)/documents";

        public static IEnumerator SignInWithGoogle(string googleIdToken, Action<bool, string> done)
        {
            if (!Leaderboard.Available)
            {
                done(false, "firebase not configured");
                yield break;
            }
            string body = "{\"postBody\":\"id_token=" + googleIdToken + "&providerId=google.com\",\"requestUri\":\"http://localhost\"," +
                          "\"returnIdpCredential\":true,\"returnSecureToken\":true}";
            using (var request = Post("https://identitytoolkit.googleapis.com/v1/accounts:signInWithIdp?key=" + Leaderboard.ApiKey, body, "application/json"))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    done(false, request.error + " " + request.downloadHandler.text);
                    yield break;
                }
                var answer = JsonUtility.FromJson<IdpAnswer>(request.downloadHandler.text);
                Remember(answer.idToken, answer.refreshToken, answer.localId, answer.expiresIn);
                string name = !string.IsNullOrEmpty(answer.displayName) ? answer.displayName : answer.email ?? "";
                PlayerPrefs.SetString(NameKey, name);
                PlayerPrefs.Save();
                done(true, name);
            }
        }

        // iPhone: код из окна Google меняем на ID-токен (PKCE, без секрета — так положено для iOS-клиентов).
        public static IEnumerator ExchangeCode(string code, string verifier, string redirect, Action<bool, string> done)
        {
            string form = "code=" + UnityWebRequest.EscapeURL(code) + "&client_id=" + UnityWebRequest.EscapeURL(IosClientId) +
                          "&redirect_uri=" + UnityWebRequest.EscapeURL(redirect) + "&grant_type=authorization_code" +
                          "&code_verifier=" + UnityWebRequest.EscapeURL(verifier);
            using (var request = Post("https://oauth2.googleapis.com/token", form, "application/x-www-form-urlencoded"))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    done(false, request.error + " " + request.downloadHandler.text);
                    yield break;
                }
                var answer = JsonUtility.FromJson<CodeAnswer>(request.downloadHandler.text);
                if (string.IsNullOrEmpty(answer.id_token))
                {
                    done(false, "no id_token");
                    yield break;
                }
                yield return SignInWithGoogle(answer.id_token, done);
            }
        }

        // Тихий вход по сохранённому refresh-токену.
        public static IEnumerator Resume(Action<bool> done)
        {
            yield return EnsureToken();
            done(_idToken != null);
        }

        public static void SignOut()
        {
            _idToken = null;
            PlayerPrefs.DeleteKey(RefreshKey);
            PlayerPrefs.DeleteKey(UidKey);
            PlayerPrefs.DeleteKey(NameKey);
            PlayerPrefs.Save();
        }

        public static IEnumerator Load(Action<bool, string> done)
        {
            yield return EnsureToken();
            if (_idToken == null)
            {
                done(false, "no token");
                yield break;
            }
            using (var request = UnityWebRequest.Get(Documents + "/saves/" + Uid))
            {
                request.SetRequestHeader("Authorization", "Bearer " + _idToken);
                request.timeout = 15;
                yield return request.SendWebRequest();
                if (request.responseCode == 404)
                {
                    done(true, "");
                    yield break;
                }
                if (request.result != UnityWebRequest.Result.Success)
                {
                    done(false, request.error);
                    yield break;
                }
                var document = JsonUtility.FromJson<SaveDocument>(request.downloadHandler.text);
                done(true, document?.fields?.data?.stringValue ?? "");
            }
        }

        public static IEnumerator Save(string json, Action<bool, string> done)
        {
            yield return EnsureToken();
            if (_idToken == null)
            {
                done(false, "no token");
                yield break;
            }
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string body = "{\"fields\":{\"data\":{\"stringValue\":\"" + Leaderboard.Escape(json) + "\"}," +
                          "\"updated\":{\"integerValue\":\"" + now + "\"}}}";
            using (var request = Post(Documents + "/saves/" + Uid, body, "application/json", "PATCH"))
            {
                request.SetRequestHeader("Authorization", "Bearer " + _idToken);
                yield return request.SendWebRequest();
                done(request.result == UnityWebRequest.Result.Success, request.error);
            }
        }

        static IEnumerator EnsureToken()
        {
            if (_idToken != null && Time.realtimeSinceStartup < _tokenUntil)
                yield break;
            string refresh = PlayerPrefs.GetString(RefreshKey, "");
            if (refresh.Length == 0 || !Leaderboard.Available)
                yield break;
            string form = "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(refresh);
            using (var request = Post("https://securetoken.googleapis.com/v1/token?key=" + Leaderboard.ApiKey, form, "application/x-www-form-urlencoded"))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    // Токен отозван (вышли из аккаунта Google, сменили пароль) — нужно войти заново.
                    if (request.result == UnityWebRequest.Result.ProtocolError)
                        SignOut();
                    yield break;
                }
                var token = JsonUtility.FromJson<RefreshAnswer>(request.downloadHandler.text);
                Remember(token.id_token, token.refresh_token, token.user_id, token.expires_in);
            }
        }

        static void Remember(string idToken, string refreshToken, string uid, string expiresIn)
        {
            _idToken = idToken;
            int.TryParse(expiresIn, out int seconds);
            _tokenUntil = Time.realtimeSinceStartup + Mathf.Max(60f, seconds - 120f);
            PlayerPrefs.SetString(RefreshKey, refreshToken ?? "");
            PlayerPrefs.SetString(UidKey, uid ?? "");
            PlayerPrefs.Save();
        }

        static UnityWebRequest Post(string url, string body, string contentType, string method = "POST")
        {
            var request = new UnityWebRequest(url, method)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 15
            };
            request.SetRequestHeader("Content-Type", contentType);
            return request;
        }

#pragma warning disable 0649
        [Serializable] sealed class IdpAnswer { public string idToken, refreshToken, localId, expiresIn, displayName, email; }
        [Serializable] sealed class CodeAnswer { public string id_token; }
        [Serializable] sealed class RefreshAnswer { public string id_token, refresh_token, user_id, expires_in; }
        [Serializable] sealed class StringValue { public string stringValue; }
        [Serializable] sealed class SaveFields { public StringValue data; }
        [Serializable] sealed class SaveDocument { public SaveFields fields; }
#pragma warning restore 0649
    }
}
