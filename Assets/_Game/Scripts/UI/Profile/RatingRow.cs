using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Строка рейтинга: место (первые три — медали), аватар с рамкой, имя, страна и звёзды. Своя строка — золотая.
    public sealed class RatingRow : MonoBehaviour
    {
        static readonly Color[] Medals = { UiColors.Hex("#FFC830"), UiColors.Hex("#C9D6E8"), UiColors.Hex("#E08A4A") };

        [SerializeField] Image background;
        [SerializeField] Sprite normalCard;
        [SerializeField] Sprite myCard;
        [SerializeField] Image medal;
        // Нарисованные медали за 1–3 место: золото, серебро, бронза. Без них медаль — подкрашенный кружок
        [SerializeField] Sprite[] medalSprites;
        [SerializeField] TMP_Text rank;
        [SerializeField] AvatarView avatar;
        [SerializeField] TMP_Text playerName;
        [SerializeField] TMP_Text country;
        [SerializeField] Image flag;
        // Светлая строка, своя — золотая. Без tint (старые префабы) меняется картинка карточки.
        [SerializeField] UiGradient tint;
        [SerializeField] TMP_Text score;
        [SerializeField] RectTransform body;

        public void Show(Leaderboard.Entry entry, int place, bool isMe)
        {
            if (tint != null)
            {
                if (isMe)
                    tint.SetColors(UiColors.Hex("#FFE47A"), UiColors.Hex("#F5B43A"));
                else
                    tint.SetColors(UiColors.Hex("#FFFDF7"), UiColors.Hex("#EFE3C6"));
            }
            else
                background.sprite = isMe ? myCard : normalCard;
            medal.gameObject.SetActive(place <= 3);
            bool painted = medalSprites != null && medalSprites.Length >= 3;
            if (place <= 3)
            {
                if (painted)
                {
                    medal.sprite = medalSprites[place - 1];
                    medal.color = Color.white;
                }
                else
                    medal.color = Medals[place - 1];
            }
            rank.text = Loc.Number(place);
            rank.color = place > 3 ? UiColors.Hex("#14245C") : painted ? Color.white : UiColors.Hex("#4A2A00");
            avatar.Show(entry.avatar, string.IsNullOrEmpty(entry.frame) ? Avatars.DefaultFrame : entry.frame, entry.name);
            playerName.text = string.IsNullOrWhiteSpace(entry.name) ? "?" : entry.name;
            // Флаг вместо букв; буквы остаются только для кода, которого нет в атласе.
            var sprite = Flags.For(entry.country);
            flag.sprite = sprite;
            flag.enabled = sprite != null;
            country.transform.parent.gameObject.SetActive(sprite == null);
            country.text = string.IsNullOrEmpty(entry.country) ? "—" : entry.country;
            score.text = Loc.Number(entry.score);
        }

        // Строки въезжают справа лесенкой при каждом открытии.
        public void Appear(int index)
        {
            if (!Application.isPlaying)
                return;
            body.anchoredPosition = new Vector2(600f, 0f);
            float delay = Mathf.Min(index, 12) * 0.035f;
            Tweens.Run(body, "appear", 0.35f, t => body.anchoredPosition = new Vector2(Mathf.LerpUnclamped(600f, 0f, t), 0f),
                Ease.OutCubic, null, delay);
        }
    }
}
