using System;
using System.Linq;
using BottleSort.Services;
using BottleSort.UI;
using NUnit.Framework;

namespace BottleSort.Tests
{
    public class MiniGamesTests
    {
        static int Value(RewardBundle prize) => prize.Undo * 20 + prize.Hints * 60 + prize.Bottles * 120 + prize.Spins * 60 + prize.Coins;

        [Test]
        public void PlayingCostsCoinsAndFailsWhenShort()
        {
            var data = new PlayerData { coins = 120 };
            Assert.IsTrue(MiniGames.TryPay(data, MiniGame.Chests));
            Assert.AreEqual(20, data.coins);
            Assert.IsFalse(MiniGames.TryPay(data, MiniGame.Cups));
            Assert.AreEqual(20, data.coins);
        }

        [Test]
        public void PrizeIsBoostersOnly()
        {
            var data = new PlayerData { coins = 100 };
            MiniGames.Grant(data, MiniGame.Drop, MiniGames.DropSlots[0]);
            Assert.AreEqual(100, data.coins);
            Assert.AreEqual(1, data.extraBottleCount);
            Assert.AreEqual(1, data.hintCount);
        }

        [Test]
        public void ChestChancesAddUpAndBigPrizeIsRare()
        {
            Assert.AreEqual(100, MiniGames.ChestTable.Sum(row => row.chance));
            var random = new Random(5);
            int big = 0;
            const int rolls = 20000;
            for (int i = 0; i < rolls; i++)
                if (MiniGames.RollChest(random).Bottles > 0)
                    big++;
            Assert.That(big / (double)rolls, Is.InRange(0.12, 0.18));
        }

        [Test]
        public void DeckHasFourPairs()
        {
            var deck = MiniGames.PairsDeck(new Random(3));
            Assert.AreEqual(8, deck.Length);
            foreach (var group in deck.GroupBy(card => card))
                Assert.AreEqual(2, group.Count());
        }

        [Test]
        public void DropLandsInsideTheBoard()
        {
            var random = new Random(9);
            for (int i = 0; i < 200; i++)
            {
                int slot = MiniGames.SlotOf(MiniGames.DropPath(random));
                Assert.That(slot, Is.InRange(0, MiniGames.DropSlots.Length - 1));
            }
        }

        // Игры в среднем не выгоднее магазина, но и не пустышка: возвращается от половины до трёх четвертей цены
        [Test]
        public void AverageWinIsBelowPrice()
        {
            double cups = Value(MiniGames.CupsWin) / 3.0;
            double chests = MiniGames.ChestTable.Sum(row => Value(row.prize) * row.chance) / 100.0;
            int[] ways = { 1, 4, 6, 4, 1 };
            double drop = MiniGames.DropSlots.Select((prize, slot) => Value(prize) * ways[slot]).Sum() / 16.0;
            Assert.That(cups / MiniGames.Price(MiniGame.Cups), Is.InRange(0.45, 0.8));
            Assert.That(chests / MiniGames.Price(MiniGame.Chests), Is.InRange(0.45, 0.8));
            Assert.That(drop / MiniGames.Price(MiniGame.Drop), Is.InRange(0.45, 0.8));
        }

        // Самое ценное в «Капле» по краям, туда попадает одна капля из восьми
        [Test]
        public void DropEdgesAreRichestAndRare()
        {
            int richest = MiniGames.DropSlots.Max(Value);
            Assert.AreEqual(richest, Value(MiniGames.DropSlots[0]));
            Assert.AreEqual(richest, Value(MiniGames.DropSlots[4]));
            Assert.That(MiniGames.DropSlots.Skip(1).Take(3).All(prize => Value(prize) < richest));
        }
    }
}
