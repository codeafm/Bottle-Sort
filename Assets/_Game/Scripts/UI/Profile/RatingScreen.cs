using System.Collections.Generic;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Рейтинг по звёздам: сверху карточка игрока с его местом, вкладки «Весь мир» / «Моя страна», ниже топ-100 из Firestore.
    // Без сети или в редакторе список пустой, остаётся карточка игрока и строка о том, что случилось.
    public sealed class RatingScreen : UiScreen
    {
        [SerializeField] AvatarView avatar;
        [SerializeField] TMP_Text playerName;
        [SerializeField] LocalizedText level;
        [SerializeField] TMP_Text stars;
        [SerializeField] TMP_Text myRank;
        [SerializeField] Button profileButton;
        [SerializeField] RectTransform list;
        [SerializeField] RatingRow rowTemplate;
        [SerializeField] LocalizedText status;
        [SerializeField] Image myFlag;
        [SerializeField] Button worldTab;
        [SerializeField] Button countryTab;
        [SerializeField] Image worldFace;
        [SerializeField] Image countryFace;
        [SerializeField] Image countryTabFlag;
        [SerializeField] TMP_Text worldLabel;
        [SerializeField] TMP_Text countryLabel;

        bool _countryOnly;

        readonly List<RatingRow> _rows = new List<RatingRow>();
        int _request;

        public override ScreenId Id => ScreenId.Rating;

        void Awake()
        {
            profileButton.onClick.AddListener(() => Router.Show(ScreenId.Profile));
            worldTab.onClick.AddListener(() => ShowScope(false));
            countryTab.onClick.AddListener(() => ShowScope(true));
            rowTemplate.gameObject.SetActive(false);
        }

        protected override void OnOpen()
        {
            RefreshMe(0);
            RefreshTabs();
            Load();
        }

        void ShowScope(bool countryOnly)
        {
            if (_countryOnly == countryOnly)
                return;
            _countryOnly = countryOnly;
            UiFeedback.Play(UiSound.Select);
            RefreshTabs();
            RefreshMe(0);
            Load();
        }

        void RefreshTabs()
        {
            // Переключатель из двух половинок: выбранная — зелёная, вторая — только текст.
            worldFace.enabled = !_countryOnly;
            countryFace.enabled = _countryOnly;
            worldLabel.color = _countryOnly ? UiColors.Hex("#AFC2FF") : Color.white;
            countryLabel.color = _countryOnly ? Color.white : UiColors.Hex("#AFC2FF");
            var flag = Flags.For(Leaderboard.MyCountry);
            countryTabFlag.sprite = flag;
            countryTabFlag.enabled = flag != null;
            myFlag.sprite = flag;
            myFlag.enabled = flag != null;
        }

        public override void FillForEditor() => RefreshMe(0);

        void RefreshMe(int rank)
        {
            var data = PlayerData.Current;
            avatar.Refresh();
            playerName.text = Avatars.NameOf(data);
            level.SetKey("menu_play_level", data.highestUnlocked);
            stars.text = Loc.Number(Leaderboard.ScoreOf(data));
            myRank.text = rank > 0 ? "#" + Loc.Number(rank) : "";
        }

        void Load()
        {
            int request = ++_request;
            status.gameObject.SetActive(true);
            status.SetKey(Leaderboard.Available ? "rating_loading" : "rating_offline");
            if (!Leaderboard.Available)
            {
                Show(new List<Leaderboard.Entry>());
                return;
            }
            Leaderboard.LoadTop(_countryOnly ? Leaderboard.MyCountry : null, (entries, rank) =>
            {
                if (request != _request || !IsOpen)
                    return;
                RefreshMe(rank);
                status.gameObject.SetActive(entries.Count == 0);
                if (entries.Count == 0)
                    status.SetKey(Leaderboard.ServerRefused ? "rating_soon" : "rating_offline");
                Show(entries);
            });
        }

        void Show(List<Leaderboard.Entry> entries)
        {
            string me = Leaderboard.MyUid;
            for (int i = 0; i < entries.Count; i++)
            {
                if (i >= _rows.Count)
                {
                    var row = Instantiate(rowTemplate, list);
                    row.name = "Row " + (i + 1);
                    _rows.Add(row);
                }
                _rows[i].gameObject.SetActive(true);
                _rows[i].Show(entries[i], i + 1, entries[i].uid == me);
                _rows[i].Appear(i);
            }
            for (int i = entries.Count; i < _rows.Count; i++)
                _rows[i].gameObject.SetActive(false);
        }
    }
}
