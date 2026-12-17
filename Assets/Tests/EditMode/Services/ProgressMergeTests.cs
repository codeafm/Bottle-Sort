using System.Collections.Generic;
using BottleSort.UI;
using NUnit.Framework;

namespace BottleSort.Tests
{
    public class ProgressMergeTests
    {
        static PlayerData Save(int unlocked, int coins, params int[] stars) =>
            new PlayerData { highestUnlocked = unlocked, coins = coins, stars = new List<int>(stars) };

        [Test]
        public void StarsTakeBestOfBoth()
        {
            var phone = Save(4, 100, 3, 1, 2);
            var cloud = Save(3, 50, 1, 3);
            ProgressMerge.Into(phone, cloud);
            CollectionAssert.AreEqual(new[] { 3, 3, 2 }, phone.stars);
            Assert.AreEqual(4, phone.highestUnlocked);
        }

        [Test]
        public void CoinsComeFromTheFurtherSaveAndAreNotAdded()
        {
            var phone = Save(2, 900, 3);
            var cloud = Save(10, 300, 3, 3, 3, 3, 3, 3, 3, 3, 3);
            ProgressMerge.Into(phone, cloud);
            Assert.AreEqual(300, phone.coins);
            Assert.AreEqual(10, phone.highestUnlocked);

            var again = Save(10, 300, 3, 3, 3, 3, 3, 3, 3, 3, 3);
            ProgressMerge.Into(again, Save(2, 900, 3));
            Assert.AreEqual(300, again.coins);
        }

        [Test]
        public void PurchasesAreNeverLost()
        {
            var phone = Save(5, 0);
            phone.owned = new List<string> { "classic", "gold" };
            var cloud = Save(3, 0);
            cloud.owned = new List<string> { "classic", "neon" };
            cloud.noAds = true;
            ProgressMerge.Into(phone, cloud);
            CollectionAssert.AreEquivalent(new[] { "classic", "gold", "neon" }, phone.owned);
            Assert.IsTrue(phone.noAds);
        }

        [Test]
        public void SameSaveChangesNothing()
        {
            var phone = Save(7, 120, 3, 2, 1);
            Assert.IsFalse(ProgressMerge.Into(phone, Save(7, 120, 3, 2, 1)));
        }

        [Test]
        public void SettingsStayLocal()
        {
            var phone = Save(2, 0);
            phone.musicOn = false;
            var cloud = Save(9, 0);
            cloud.musicOn = true;
            ProgressMerge.Into(phone, cloud);
            Assert.IsFalse(phone.musicOn);
        }
    }
}
