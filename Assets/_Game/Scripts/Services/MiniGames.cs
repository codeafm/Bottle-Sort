using System;
using BottleSort.UI;

namespace BottleSort.Services
{
    public enum MiniGame
    {
        Cups,
        Chests,
        Drop,
        Pairs
    }

    // Игровая комната: за монеты играешь, выигрываешь бустеры. Чаще всего мелочь, крупное редко,
    // в среднем возвращается 50–75 % цены по ценам магазина (отмена 20, подсказка 60, бутылка 120).
    public static class MiniGames
    {
        public const int PairsMistakes = 3;
        public const int DropRows = 4;

        public static readonly RewardBundle CupsWin = new RewardBundle(0, undo: 1, hints: 1);

        // Что лежит в сундуке и с каким шансом, в процентах
        public static readonly (RewardBundle prize, int chance)[] ChestTable =
        {
            (new RewardBundle(0, undo: 2), 35),
            (new RewardBundle(0, hints: 1), 30),
            (new RewardBundle(0, undo: 2, hints: 1), 20),
            (new RewardBundle(0, bottles: 1), 10),
            (new RewardBundle(0, hints: 1, bottles: 1), 5)
        };

        // Лунки слева направо. Капля чаще падает в середину, поэтому по краям самое ценное.
        public static readonly RewardBundle[] DropSlots =
        {
            new RewardBundle(0, hints: 1, bottles: 1),
            new RewardBundle(0, undo: 2),
            new RewardBundle(0, undo: 1),
            new RewardBundle(0, undo: 2),
            new RewardBundle(0, hints: 1, bottles: 1)
        };

        // Четыре пары карт, каждая найденная пара — своя награда
        public static readonly RewardBundle[] PairPrizes =
        {
            new RewardBundle(0, undo: 2),
            new RewardBundle(0, hints: 1),
            new RewardBundle(0, bottles: 1),
            new RewardBundle(0, spins: 1)
        };

        public static int Price(MiniGame game)
        {
            switch (game)
            {
                case MiniGame.Cups: return 50;
                case MiniGame.Chests: return 100;
                case MiniGame.Drop: return 80;
                default: return 150;
            }
        }

        public static string Title(MiniGame game) => "Игровая: " + game;

        public static bool CanPlay(PlayerData data, MiniGame game) => data.coins >= Price(game);

        public static bool TryPay(PlayerData data, MiniGame game)
        {
            int price = Price(game);
            if (data.coins < price)
                return false;
            data.coins -= price;
            data.Save();
            Analytics.CoinsSpent(price, Title(game));
            return true;
        }

        public static void Grant(PlayerData data, MiniGame game, RewardBundle prize) => Economy.Grant(data, prize, Title(game));

        // Содержимое трёх сундуков, каждый тянется по таблице отдельно
        public static RewardBundle[] RollChests(Random random)
        {
            var chests = new RewardBundle[3];
            for (int i = 0; i < chests.Length; i++)
                chests[i] = RollChest(random);
            return chests;
        }

        public static RewardBundle RollChest(Random random)
        {
            int roll = random.Next(100);
            foreach (var (prize, chance) in ChestTable)
            {
                if (roll < chance)
                    return prize;
                roll -= chance;
            }
            return ChestTable[0].prize;
        }

        // Куда капля отскакивает на каждом ряду штырьков: true — вправо. Номер лунки — число отскоков вправо.
        public static bool[] DropPath(Random random)
        {
            var path = new bool[DropRows];
            for (int i = 0; i < path.Length; i++)
                path[i] = random.Next(2) == 1;
            return path;
        }

        public static int SlotOf(bool[] path)
        {
            int slot = 0;
            foreach (bool right in path)
                if (right)
                    slot++;
            return slot;
        }

        // Восемь карт: номер пары у каждой
        public static int[] PairsDeck(Random random)
        {
            var deck = new int[PairPrizes.Length * 2];
            for (int i = 0; i < deck.Length; i++)
                deck[i] = i / 2;
            Shuffle(deck, random);
            return deck;
        }

        static void Shuffle<T>(T[] items, Random random)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
