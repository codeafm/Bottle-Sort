using System.Collections.Generic;
using UnityEngine;

namespace BottleSort.UI
{
    // Слияние двух сохранений одного игрока (телефон и облако, или два устройства).
    // Прогресс не теряется ни с одной стороны: звёзды по уровням — максимум, покупки и «без рекламы» — объединение.
    // Монеты и бустеры складывать нельзя (удвоились бы), поэтому их берём у того сохранения, где игрок дальше.
    public static class ProgressMerge
    {
        public static bool Into(PlayerData mine, PlayerData other)
        {
            if (mine == null || other == null)
                return false;
            string before = JsonUtility.ToJson(mine);

            if (IsAhead(other, mine))
            {
                mine.coins = other.coins;
                mine.undoCount = other.undoCount;
                mine.hintCount = other.hintCount;
                mine.extraBottleCount = other.extraBottleCount;
                mine.coinsFromGame = other.coinsFromGame;
                mine.coinsFromAds = other.coinsFromAds;
                mine.starChestsOpened = other.starChestsOpened;
                mine.chapterChests = new List<int>(other.chapterChests ?? new List<int>());
                mine.giftDate = other.giftDate;
                mine.calendarDate = other.calendarDate;
                mine.calendarDay = other.calendarDay;
                mine.wheelDate = other.wheelDate;
                mine.wheelSpins = other.wheelSpins;
                mine.coinAdDate = other.coinAdDate;
                mine.coinAdCount = other.coinAdCount;
                mine.coinAdLastUnix = other.coinAdLastUnix;
                mine.bottleSkin = other.bottleSkin;
                mine.theme = other.theme;
                if (!string.IsNullOrWhiteSpace(other.playerName))
                    mine.playerName = other.playerName;
                if (other.nameSeed > 0)
                    mine.nameSeed = other.nameSeed;
                if (!string.IsNullOrEmpty(other.avatar))
                    mine.avatar = other.avatar;
                if (!string.IsNullOrEmpty(other.avatarFrame))
                    mine.avatarFrame = other.avatarFrame;
            }

            var stars = other.stars ?? new List<int>();
            while (mine.stars.Count < stars.Count)
                mine.stars.Add(0);
            for (int i = 0; i < stars.Count; i++)
                mine.stars[i] = Mathf.Max(mine.stars[i], stars[i]);
            mine.highestUnlocked = Mathf.Max(mine.highestUnlocked, other.highestUnlocked);
            Union(mine.owned, other.owned);
            Union(mine.seenFeatures, other.seenFeatures);
            mine.noAds |= other.noAds;
            mine.tutorialGiftTaken |= other.tutorialGiftTaken;
            mine.featureCardsVersion = Mathf.Max(mine.featureCardsVersion, other.featureCardsVersion);

            return JsonUtility.ToJson(mine) != before;
        }

        // Кто дальше: открытый уровень, потом звёзды, потом сколько монет заработано всего.
        public static bool IsAhead(PlayerData a, PlayerData b)
        {
            if (a.highestUnlocked != b.highestUnlocked)
                return a.highestUnlocked > b.highestUnlocked;
            if (a.TotalStars != b.TotalStars)
                return a.TotalStars > b.TotalStars;
            return (long)a.coinsFromGame + a.coinsFromAds > (long)b.coinsFromGame + b.coinsFromAds;
        }

        static void Union(List<string> into, List<string> from)
        {
            if (from == null)
                return;
            foreach (var item in from)
                if (!into.Contains(item))
                    into.Add(item);
        }
    }
}
