using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Аватары кладём картинками в Art/Resources/Avatars (квадрат, любое имя), рамки — в Art/Resources/AvatarFrames.
    // Пока картинок нет, вместо аватара — цветная плашка с первой буквой имени.
    public static class Avatars
    {
        public const string Folder = "Avatars";
        public const string FramesFolder = "AvatarFrames";
        public const string DefaultFrame = "frame_avatar";

        // Рамка открывается на уровне игрока.
        public static readonly (string id, int level)[] Frames =
        {
            (DefaultFrame, 1),
            ("frame_gold", 50),
            ("frame_ice", 100),
            ("frame_rainbow", 200),
        };

        static Sprite[] _all;

        public static IReadOnlyList<Sprite> All
        {
            get
            {
                if (_all == null)
                {
                    _all = Resources.LoadAll<Sprite>(Folder);
                    Array.Sort(_all, (a, b) => string.CompareOrdinal(a.name, b.name));
                }
                return _all;
            }
        }

        public static Sprite Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (var sprite in All)
                if (sprite.name == id)
                    return sprite;
            return null;
        }

        // Пока игрок сам не выбрал, у него один из готовых аватаров — свой для каждого имени, а не буква.
        public static Sprite Resolve(string id, string playerName)
        {
            var sprite = Find(id);
            if (sprite != null || All.Count == 0)
                return sprite;
            return All[StableHash(string.IsNullOrEmpty(playerName) ? "?" : playerName) % All.Count];
        }

        public static Sprite Frame(string id) =>
            Resources.Load<Sprite>($"{FramesFolder}/{id}") ?? Resources.Load<Sprite>($"{FramesFolder}/{DefaultFrame}");

        public static bool FrameOpen(PlayerData data, string id)
        {
            foreach (var frame in Frames)
                if (frame.id == id)
                    return data.highestUnlocked >= frame.level;
            return false;
        }

        public static string NameOf(PlayerData data)
        {
            if (!string.IsNullOrWhiteSpace(data.playerName))
                return data.playerName;
            return PlayerNames.For(data.nameSeed);
        }

        // string.GetHashCode может меняться между запусками, а имя и цвет плашки должны быть одни и те же.
        public static int StableHash(string text)
        {
            unchecked
            {
                int hash = 23;
                foreach (char c in text)
                    hash = hash * 31 + c;
                return hash & int.MaxValue;
            }
        }
    }

    public sealed class AvatarView : MonoBehaviour
    {
        static readonly Color[] Tints =
        {
            UiColors.Hex("#E8394A"), UiColors.Hex("#2F7BEA"), UiColors.Hex("#F5B81C"),
            UiColors.Hex("#2DB34A"), UiColors.Hex("#9B4DE0"), UiColors.Hex("#F07A1A"),
        };

        [SerializeField] Image tile;
        [SerializeField] Image picture;
        [SerializeField] TMP_Text initial;
        [SerializeField] Image frame;
        // В профиле показываем то, что игрок сейчас выбирает, а не сохранённое.
        [SerializeField] bool followPlayer = true;

        void OnEnable()
        {
            if (!followPlayer || !Application.isPlaying)
                return;
            PlayerData.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (followPlayer)
                PlayerData.Changed -= Refresh;
        }

        public void Refresh()
        {
            var data = PlayerData.Current;
            Show(data.avatar, data.avatarFrame, Avatars.NameOf(data));
        }

        public void Show(string avatarId, string frameId, string playerName)
        {
            var sprite = Avatars.Resolve(avatarId, playerName);
            picture.sprite = sprite;
            picture.enabled = sprite != null;
            initial.gameObject.SetActive(sprite == null);
            string name = string.IsNullOrWhiteSpace(playerName) ? "?" : playerName.Trim();
            initial.text = char.ToUpperInvariant(name[0]).ToString();
            tile.color = Tints[Avatars.StableHash(name) % Tints.Length];
            if (frame != null && frameId != null)
                frame.sprite = Avatars.Frame(frameId);
        }
    }
}
