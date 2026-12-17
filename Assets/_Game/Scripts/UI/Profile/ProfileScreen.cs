using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Профиль: аватар с карандашом, имя, уровень и статистика. Аватар, рамку и имя меняют в окне
    // «Редактировать профиль» — по тапу на аватар или карандаш.
    public sealed class ProfileScreen : UiScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button[] editButtons;
        [SerializeField] AvatarView avatar;
        [SerializeField] TMP_Text playerName;
        [SerializeField] LocalizedText level;
        // Уровни, звёзды, идеальные уровни, монеты, сундуки, бутылки в коллекции.
        [SerializeField] TMP_Text[] statValues;
        [SerializeField] GridLayoutGroup statsGrid;

        public override ScreenId Id => ScreenId.Profile;

        void Awake()
        {
            closeButton.onClick.AddListener(() => Router.Show(ScreenId.Menu));
            foreach (var button in editButtons)
                button.onClick.AddListener(() => Router.ShowPopup(ScreenId.EditProfile));
        }

        void OnEnable() => PlayerData.Changed += Refresh;
        void OnDisable() => PlayerData.Changed -= Refresh;

        protected override void OnOpen()
        {
            FitStats();
            Refresh();
        }

        public override void FillForEditor() => Refresh();

        // На вытянутых телефонах Canvas уже 1080, две колонки делят ту ширину, что есть.
        void FitStats()
        {
            Canvas.ForceUpdateCanvases();
            float width = ((RectTransform)statsGrid.transform).rect.width;
            if (width <= 0f)
                return;
            statsGrid.cellSize = new Vector2((width - statsGrid.spacing.x) / 2f, statsGrid.cellSize.y);
        }

        void Refresh()
        {
            var data = PlayerData.Current;
            avatar.Show(data.avatar, data.avatarFrame, Avatars.NameOf(data));
            playerName.text = Avatars.NameOf(data);
            level.SetKey("menu_play_level", data.highestUnlocked);

            int perfect = 0;
            foreach (int stars in data.stars)
                if (stars >= 3)
                    perfect++;
            int[] values =
            {
                data.highestUnlocked - 1, data.TotalStars, perfect,
                data.coinsFromGame + data.coinsFromAds, data.starChestsOpened, data.owned.Count,
            };
            for (int i = 0; i < statValues.Length && i < values.Length; i++)
                statValues[i].text = Loc.Number(values[i]);
        }
    }
}
