using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Игра только онлайн (решение заказчика): без интернета поверх всего встаёт окно «Нет подключения»,
    // оно не пропускает касания, пока связь не вернётся. Живёт всю игру, сцены его не трогают.
    // Связь проверяем запросом к странице, которая отвечает пустым ответом; если первая недоступна (бывает в РФ),
    // пробуем вторую. В редакторе выключено, чтобы тесты и снимки не зависели от сети.
    public sealed class OfflineGuard : MonoBehaviour
    {
        const string PrefabName = "OfflineOverlay";
        const float OnlineCheckSeconds = 15f;
        const float OfflineCheckSeconds = 3f;
        const int TimeoutSeconds = 5;
        static readonly string[] Probes = { "https://www.google.com/generate_204", "https://ya.ru" };

        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform panel;
        [SerializeField] Button retry;
        [SerializeField] LocalizedText retryLabel;

        public static bool IsOffline { get; private set; }

        bool _checking;
        float _nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            // В браузере игра уже скачана, а запросы к чужим сайтам там блокируются и запрещены площадкой.
            if (Application.isEditor || Services.WebPlatform.IsWeb)
                return;
            var prefab = Resources.Load<OfflineGuard>(PrefabName);
            if (prefab == null)
                return;
            var guard = Instantiate(prefab);
            guard.name = PrefabName;
            DontDestroyOnLoad(guard.gameObject);
        }

        void Awake()
        {
            Hide(true);
            retry.onClick.AddListener(() => StartCoroutine(Check(true)));
        }

        void Start() => StartCoroutine(Check(false));

        void Update()
        {
            if (_checking || Time.unscaledTime < _nextCheck)
                return;
            StartCoroutine(Check(false));
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused && !_checking)
                StartCoroutine(Check(false));
        }

        IEnumerator Check(bool pressed)
        {
            if (_checking)
                yield break;
            _checking = true;
            if (pressed)
            {
                retry.interactable = false;
                retryLabel.SetKey("offline_checking");
            }

            bool online = false;
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                foreach (string url in Probes)
                {
                    using (var request = UnityWebRequest.Head(url))
                    {
                        request.timeout = TimeoutSeconds;
                        yield return request.SendWebRequest();
                        online = request.result == UnityWebRequest.Result.Success;
                    }
                    if (online)
                        break;
                }
            }

            if (online)
                Hide(false);
            else
                Show();
            if (pressed)
            {
                retry.interactable = true;
                retryLabel.SetKey("offline_retry");
                if (!online)
                    Tweens.Run(panel, "shake", 0.35f, t => panel.anchoredPosition = new Vector2(Mathf.Sin(t * 31f) * 14f * (1f - t), 0f), Ease.Linear);
            }
            _nextCheck = Time.unscaledTime + (online ? OnlineCheckSeconds : OfflineCheckSeconds);
            _checking = false;
        }

        void Show()
        {
            if (IsOffline)
                return;
            IsOffline = true;
            group.blocksRaycasts = true;
            group.interactable = true;
            Tweens.Fade(group, 1f, 0.25f);
            panel.localScale = Vector3.one * 0.9f;
            Tweens.Scale(panel, Vector3.one, 0.3f, Ease.OutBack);
        }

        void Hide(bool instant)
        {
            if (!instant && !IsOffline)
                return;
            IsOffline = false;
            group.blocksRaycasts = false;
            group.interactable = false;
            if (instant)
                group.alpha = 0f;
            else
                Tweens.Fade(group, 0f, 0.2f);
        }
    }
}
