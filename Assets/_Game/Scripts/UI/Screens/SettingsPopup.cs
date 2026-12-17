using BottleSort.Services;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    public sealed class SettingsPopup : UiScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button dimmer;
        [SerializeField] ToggleSwitch music;
        [SerializeField] ToggleSwitch sounds;
        [SerializeField] ToggleSwitch vibration;
        [SerializeField] ToggleSwitch notifications;
        [SerializeField] Button russian;
        [SerializeField] Button english;
        [SerializeField] UiGradient russianBackground;
        [SerializeField] UiGradient englishBackground;
        // Сохранение прогресса: Game Center (только iPhone) и Google (iPhone и Android).
        // После входа кнопки прячутся, вместо них карточка аккаунта с кнопкой «Выйти».
        [SerializeField] Button appleButton;
        [SerializeField] Button googleButton;
        [SerializeField] GameObject loginNote;
        [SerializeField] GameObject accountCard;
        [SerializeField] Image accountIcon;
        [SerializeField] TMPro.TMP_Text accountName;
        [SerializeField] LocalizedText accountStatus;
        [SerializeField] Button signOutButton;
        [SerializeField] Sprite gameCenterIcon;
        [SerializeField] Sprite googleIcon;
        [SerializeField] Button privacyButton;
        [SerializeField] LocalizedText versionLabel;

        const string PrivacyUrl = "https://codeafm.dev/bottle-sort/privacy";

        public override ScreenId Id => ScreenId.Settings;
        public override bool IsPopup => true;

        void Awake()
        {
            closeButton.onClick.AddListener(Close);
            dimmer.onClick.AddListener(Close);
            music.Changed += value => Change(d => d.musicOn = value);
            sounds.Changed += value => Change(d => d.soundsOn = value);
            vibration.Changed += value =>
            {
                Change(d => d.vibrationOn = value);
                if (value)
                    Haptics.Light();
            };
            notifications.Changed += value => Change(d => d.notificationsOn = value);
            russian.onClick.AddListener(() => SetLanguage(Language.Ru));
            english.onClick.AddListener(() => SetLanguage(Language.En));
            if (appleButton != null)
                appleButton.onClick.AddListener(() => SignIn(CloudAccount.GameCenter));
            if (googleButton != null)
                googleButton.onClick.AddListener(() => SignIn(CloudAccount.Google));
            if (signOutButton != null)
                signOutButton.onClick.AddListener(SignOut);
            if (privacyButton != null)
                privacyButton.onClick.AddListener(() => Application.OpenURL(PrivacyUrl));
            CloudSave.StateChanged += RefreshAccount;
            if (WebPlatform.IsWeb)
                LayoutForWeb();
        }

        // В браузере остаются только звук и музыка: язык задаёт площадка, вибрации, уведомлений,
        // входа в аккаунты и внешних ссылок там нет. Панель ужимается под два переключателя.
        void LayoutForWeb()
        {
            var panel = (RectTransform)FindDeep(transform, "Panel");
            if (panel == null)
                return;
            foreach (string name in new[] { "Vibration", "Vibration Label", "Notifications", "Notifications Label", "Language", "Account", "Privacy", "LoginNote" })
            {
                var node = FindDeep(panel, name);
                if (node != null)
                    node.gameObject.SetActive(false);
            }
            foreach (var (name, x) in new[] { ("Sounds", -95f), ("Sounds Label", -95f), ("Music", 95f), ("Music Label", 95f) })
            {
                var node = FindDeep(panel, name) as RectTransform;
                if (node != null)
                    node.anchoredPosition = new Vector2(x, node.anchoredPosition.y);
            }
            const float webHeight = 660f;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, webHeight);
            if (FindDeep(panel, "Version") is RectTransform version)
                version.anchoredPosition = new Vector2(version.anchoredPosition.x, -webHeight + 90f);
        }

        static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child;
                var found = FindDeep(child, name);
                if (found != null)
                    return found;
            }
            return null;
        }

        void OnDestroy() => CloudSave.StateChanged -= RefreshAccount;

        void SignIn(CloudAccount account)
        {
            bool supported = account == CloudAccount.GameCenter ? CloudSave.GameCenterSupported : CloudSave.GoogleSupported;
            if (!supported)
            {
                ShowNote("settings_login_soon");
                return;
            }
            CloudSave.SignIn(account);
        }

        void SignOut()
        {
            CloudSave.SignOut();
            ShowNote("settings_signed_out");
        }

        void RefreshAccount()
        {
            if (!IsOpen)
                return;
            bool signedIn = CloudSave.SignedIn;
            // В редакторе показываем обе кнопки, на телефоне — только те, что там работают.
            bool showGameCenter = CloudSave.GameCenterSupported || Application.isEditor;
            bool showGoogle = CloudSave.GoogleSupported || Application.isEditor;
            if (appleButton != null)
                appleButton.gameObject.SetActive(!signedIn && showGameCenter);
            if (googleButton != null)
            {
                googleButton.gameObject.SetActive(!signedIn && showGoogle);
                // Одна кнопка (Android) встаёт посередине между местами двух.
                var rect = (RectTransform)googleButton.transform;
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, showGameCenter ? -90f : -27f);
            }
            if (accountCard != null)
            {
                accountCard.SetActive(signedIn);
                if (signedIn)
                {
                    accountIcon.sprite = CloudSave.Account == CloudAccount.Google ? googleIcon : gameCenterIcon;
                    accountName.text = string.IsNullOrEmpty(CloudSave.PlayerName)
                        ? (CloudSave.Account == CloudAccount.Google ? "Google" : "Game Center")
                        : CloudSave.PlayerName;
                    accountStatus.SetKey(CloudSave.Synced ? "settings_cloud_synced" : "settings_cloud_syncing");
                }
            }
            if (!signedIn && CloudSave.Problem == "settings")
                ShowNote("settings_gc_open_settings");
            else if (!signedIn && CloudSave.Problem.Length > 0)
                ShowNote("settings_cloud_error");
        }

        void ShowNote(string key)
        {
            if (loginNote == null)
                return;
            var text = loginNote.GetComponent<LocalizedText>();
            if (text != null)
                text.SetKey(key);
            ShowLoginSoon();
        }

        protected override void OnOpen()
        {
            var data = PlayerData.Current;
            music.SetValue(data.musicOn, false);
            sounds.SetValue(data.soundsOn, false);
            vibration.SetValue(data.vibrationOn, false);
            notifications.SetValue(data.notificationsOn, false);
            RefreshLanguage();
            if (loginNote != null)
                loginNote.SetActive(false);
            RefreshAccount();
            if (versionLabel != null)
                versionLabel.SetKey("settings_version", Application.version);
        }

        void Close() => Router.ClosePopup(this);

        void ShowLoginSoon()
        {
            if (loginNote == null)
                return;
            loginNote.SetActive(true);
            var rect = loginNote.transform;
            rect.localScale = Vector3.one * 0.85f;
            Tweens.Scale(rect, Vector3.one, 0.25f, Ease.OutBack);
        }

        static void Change(System.Action<PlayerData> apply)
        {
            apply(PlayerData.Current);
            PlayerData.Current.Save();
        }

        void SetLanguage(Language language)
        {
            PlayerData.Current.language = language.ToString();
            PlayerData.Current.Save();
            Loc.Set(language);
            RefreshLanguage();
        }

        void RefreshLanguage()
        {
            // Выбранный язык — зелёная таблетка, другой — тёмная, но видна целиком.
            var on = (UiColors.Hex("#A4EC4E"), UiColors.Hex("#3DAA22"));
            var off = (UiColors.Hex("#2E3F8C"), UiColors.Hex("#1B2763"));
            bool ru = Loc.Current == Language.Ru;
            russianBackground.SetColors(ru ? on.Item1 : off.Item1, ru ? on.Item2 : off.Item2);
            englishBackground.SetColors(ru ? off.Item1 : on.Item1, ru ? off.Item2 : on.Item2);
        }
    }
}
