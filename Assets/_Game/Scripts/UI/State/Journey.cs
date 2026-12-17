using BottleSort.Core;
using BottleSort.Services;
using UnityEngine;

namespace BottleSort.UI
{
    // «Путешествие» на карте: каждые 5 уровней награда, в конце главы — сундук главы.
    // Сундук главы по-прежнему выдаёт победа над боссом (Economy.CollectChests), карта его только показывает.
    public static class Journey
    {
        public const int Step = 5;

        public enum State
        {
            Ahead,
            Ready,
            Claimed
        }

        public static bool IsChapterEnd(int level) => level == LevelPlan.ChapterEnd(LevelPlan.ChapterOf(level));

        public static bool IsMilestone(int level) => level > 0 && (level % Step == 0 || IsChapterEnd(level));

        public static RewardBundle RewardOf(int level)
        {
            int chapter = LevelPlan.ChapterOf(level);
            if (IsChapterEnd(level))
                return EconomyRules.ChapterChest(chapter);
            if (level % 25 == 0)
                return new RewardBundle(0, spins: 1);
            int coins = 20 + 5 * Mathf.Min(chapter - 1, 8);
            switch (level / Step % 6)
            {
                case 1: return new RewardBundle(coins);
                case 2: return RewardBundle.Booster(BoosterKind.Undo);
                case 3: return new RewardBundle(coins);
                case 4: return RewardBundle.Booster(BoosterKind.Hint);
                case 5: return new RewardBundle(coins + 10);
                default: return RewardBundle.Booster(BoosterKind.ExtraBottle);
            }
        }

        // Награда за уровень L доступна, когда L пройден. Старые игроки начинают с того места,
        // где их застало обновление (journeyFrom), иначе им разом упали бы десятки наград.
        public static State StateOf(PlayerData data, int level)
        {
            if (level >= data.highestUnlocked)
                return State.Ahead;
            if (IsChapterEnd(level) || level < data.journeyFrom || data.journeyClaimed.Contains(level))
                return State.Claimed;
            return State.Ready;
        }

        // Все пройденные, но ещё не выданные награды одним начислением; пусто — нечего выдавать.
        public static RewardBundle CollectAll(PlayerData data)
        {
            var total = new RewardBundle();
            for (int level = Mathf.Max(Step, data.journeyFrom); level < data.highestUnlocked; level++)
            {
                if (!IsMilestone(level) || StateOf(data, level) != State.Ready)
                    continue;
                data.journeyClaimed.Add(level);
                total += RewardOf(level);
            }
            if (!total.IsEmpty)
                Economy.Grant(data, total, "Путешествие");
            return total;
        }
    }
}
