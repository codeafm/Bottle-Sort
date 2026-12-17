using System.Collections.Generic;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // «Редактировать профиль»: превью сверху и три вкладки — аватар, рамка, имя. Выбор сразу видно в превью,
    // в сохранение он попадает только по кнопке «Сохранить».
    public sealed class EditProfilePopup : UiScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button dimmer;
        [SerializeField] AvatarView preview;
        [SerializeField] TMP_Text previewName;
        [SerializeField] Button[] tabButtons;
        [SerializeField] Image[] tabFaces;
        [SerializeField] TMP_Text[] tabLabels;
        [SerializeField] GameObject[] pages;
        [SerializeField] Sprite tabOn;
        [SerializeField] Sprite tabOff;
        [SerializeField] RectTransform avatarGrid;
        [SerializeField] Button avatarTemplate;
        [SerializeField] Button[] frameButtons;
        [SerializeField] GameObject[] frameChecks;
        [SerializeField] GameObject[] frameLocks;
        [SerializeField] TMP_Text[] frameLockLabels;
        [SerializeField] TMP_InputField nameInput;
        [SerializeField] Button saveButton;

        readonly List<(Button button, GameObject check, string id)> _avatars = new List<(Button, GameObject, string)>();
        string _avatar;
        string _frame;
        string _name;
        int _tab;

        // С какой вкладки открыть: 0 — аватар, 1 — рамка, 2 — имя. Сбрасывается после открытия.
        public static int StartTab;

        public override ScreenId Id => ScreenId.EditProfile;
        public override bool IsPopup => true;

        void Awake()
        {
            closeButton.onClick.AddListener(Close);
            dimmer.onClick.AddListener(Close);
            saveButton.onClick.AddListener(Save);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int tab = i;
                tabButtons[i].onClick.AddListener(() => ShowTab(tab, true));
            }
            for (int i = 0; i < frameButtons.Length; i++)
            {
                int index = i;
                frameButtons[i].onClick.AddListener(() => PickFrame(index));
            }
            nameInput.characterLimit = 16;
            nameInput.onValueChanged.AddListener(value =>
            {
                _name = value;
                RefreshPreview(false);
            });
            BuildAvatars();
        }

        protected override void OnOpen()
        {
            var data = PlayerData.Current;
            _avatar = data.avatar;
            _frame = data.avatarFrame;
            _name = Avatars.NameOf(data);
            nameInput.SetTextWithoutNotify(_name);
            ShowTab(Mathf.Clamp(StartTab, 0, pages.Length - 1), false);
            StartTab = 0;
            RefreshPreview(false);
        }

        public override void FillForEditor()
        {
            _avatar = "";
            _frame = Avatars.DefaultFrame;
            _name = "Игрок";
            ShowTab(0, false);
        }

        void BuildAvatars()
        {
            avatarTemplate.gameObject.SetActive(false);
            foreach (var sprite in Avatars.All)
            {
                var option = Instantiate(avatarTemplate, avatarGrid);
                option.gameObject.SetActive(true);
                option.name = sprite.name;
                option.transform.Find("Picture").GetComponent<Image>().sprite = sprite;
                string id = sprite.name;
                option.onClick.AddListener(() => PickAvatar(id, option.transform));
                _avatars.Add((option, option.transform.Find("Check").gameObject, id));
            }
        }

        void ShowTab(int tab, bool animated)
        {
            _tab = tab;
            for (int i = 0; i < pages.Length; i++)
            {
                bool on = i == tab;
                pages[i].SetActive(on);
                tabFaces[i].sprite = on ? tabOn : tabOff;
                tabLabels[i].color = on ? Color.white : UiColors.Hex("#CFE0FF");
                if (on && animated)
                    Pop(pages[i].transform, 0.94f);
            }
            if (animated)
                UiFeedback.Play(UiSound.Select);
            RefreshChoices();
        }

        void PickAvatar(string id, Transform option)
        {
            _avatar = id;
            Pop(option, 1.18f);
            UiFeedback.Play(UiSound.Select);
            Haptics.Soft(0.5f);
            RefreshChoices();
            RefreshPreview(true);
        }

        void PickFrame(int index)
        {
            var frame = Avatars.Frames[index];
            if (PlayerData.Current.highestUnlocked < frame.level)
            {
                Shake(frameButtons[index].transform);
                UiFeedback.Play(UiSound.Wrong);
                Haptics.Soft(0.3f);
                return;
            }
            _frame = frame.id;
            Pop(frameButtons[index].transform, 1.15f);
            UiFeedback.Play(UiSound.Select);
            Haptics.Soft(0.5f);
            RefreshChoices();
            RefreshPreview(true);
        }

        void RefreshChoices()
        {
            foreach (var option in _avatars)
                option.check.SetActive(option.id == _avatar);
            int level = PlayerData.Current.highestUnlocked;
            for (int i = 0; i < frameButtons.Length; i++)
            {
                var frame = Avatars.Frames[i];
                bool open = level >= frame.level;
                frameLocks[i].SetActive(!open);
                frameLockLabels[i].text = Loc.Format("profile_frame_level", frame.level);
                frameChecks[i].SetActive(open && frame.id == _frame);
            }
        }

        void RefreshPreview(bool bounce)
        {
            string name = string.IsNullOrWhiteSpace(_name) ? Avatars.NameOf(PlayerData.Current) : _name.Trim();
            preview.Show(_avatar, _frame, name);
            previewName.text = name;
            if (bounce)
                Pop(preview.transform, 1.12f);
        }

        void Save()
        {
            var data = PlayerData.Current;
            data.avatar = _avatar ?? "";
            data.avatarFrame = string.IsNullOrEmpty(_frame) ? Avatars.DefaultFrame : _frame;
            string trimmed = (_name ?? "").Trim();
            data.playerName = trimmed;
            data.Save();
            UiFeedback.Play(UiSound.Reward);
            Haptics.Success();
            Close();
        }

        void Close() => Router.ClosePopup(this);

        public override bool OnBack()
        {
            Close();
            return true;
        }

        // Пружинка: из scale к 1 с перелётом.
        static void Pop(Transform target, float from)
        {
            if (!Application.isPlaying)
                return;
            target.localScale = Vector3.one * from;
            Tweens.Scale(target, Vector3.one, 0.28f, Ease.OutBack);
        }

        // Закрытая рамка трясётся «нет».
        static void Shake(Transform target)
        {
            if (!Application.isPlaying)
                return;
            var start = target.localPosition;
            Tweens.Run(target, "shake", 0.35f, t =>
                target.localPosition = start + new Vector3(Mathf.Sin(t * Mathf.PI * 6f) * 14f * (1f - t), 0f, 0f),
                Ease.Linear, () => target.localPosition = start);
        }
    }
}
