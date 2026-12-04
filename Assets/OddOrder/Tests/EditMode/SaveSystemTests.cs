using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OddOrder.Tests
{
    public class SaveSystemTests
    {
        private string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "OddOrderTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            SaveSystem.DirectoryOverride = folder;
            SaveSystem.Unload();
            Entitlements.ClearMemory();
        }

        [TearDown]
        public void TearDown()
        {
            Entitlements.ClearMemory();
            SaveSystem.DirectoryOverride = null;
            SaveSystem.Unload();
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void FreshSave_OwnsNothing_AndSoundOn()
        {
            Assert.AreEqual(0, SaveSystem.Data.ownedProducts.Count);
            Assert.IsTrue(SaveSystem.Settings.soundOn);
            Assert.IsTrue(SaveSystem.Settings.musicOn);
            Assert.IsFalse(SaveSystem.Settings.reduceMotion);
        }

        [Test]
        public void Settings_AndProgress_SurviveAReload()
        {
            SaveSystem.Settings.soundOn = false;
            SaveSystem.Settings.reduceMotion = true;
            SaveSystem.RecordResult(new ShiftResult { shiftIndex = 0, score = 1234, stars = 2, tips = 40 });

            SaveSystem.Unload();
            Assert.IsFalse(SaveSystem.Settings.soundOn);
            Assert.IsTrue(SaveSystem.Settings.reduceMotion);
            Assert.AreEqual(1234, SaveSystem.BestScore(0));
            Assert.AreEqual(2, SaveSystem.BestStars(0));
            Assert.AreEqual(40, SaveSystem.Data.lifetimeTips);
        }

        [Test]
        public void BestScore_OnlyGoesUp_AndStarsNeverUnlockAnything()
        {
            var first = SaveSystem.RecordResult(new ShiftResult { shiftIndex = 0, score = 20, stars = 1 });
            Assert.IsTrue(first.newBestScore);

            var again = SaveSystem.RecordResult(new ShiftResult { shiftIndex = 0, score = 5, stars = 3 });
            Assert.IsFalse(again.newBestScore);
            Assert.AreEqual(20, SaveSystem.BestScore(0));
            Assert.AreEqual(3, SaveSystem.BestStars(0));

            Assert.AreEqual(0, Entitlements.All.Count, "Playing well must not grant purchases");
        }

        [Test]
        public void DamagedFile_FallsBackToDefaults()
        {
            File.WriteAllText(SaveSystem.FilePath, "{ this is not json ]]");
            SaveSystem.Unload();
            LogAssert.ignoreFailingMessages = true;
            Assert.AreEqual(0, SaveSystem.Data.ownedProducts.Count);
            Assert.IsNotNull(SaveSystem.Settings);
            LogAssert.ignoreFailingMessages = false;
        }

        [Test]
        public void ResetProgress_KeepsSettings_AndKeepsPurchases()
        {
            SaveSystem.Settings.musicOn = false;
            SaveSystem.Data.ownedProducts = new List<string> { ProductIds.MidnightRush };
            SaveSystem.RecordResult(new ShiftResult { shiftIndex = 0, score = 99, stars = 3 });
            SaveSystem.ResetProgress();

            SaveSystem.Unload();
            Assert.IsFalse(SaveSystem.Settings.musicOn);
            Assert.AreEqual(0, SaveSystem.BestScore(0));
            CollectionAssert.AreEqual(new[] { ProductIds.MidnightRush }, SaveSystem.Data.ownedProducts,
                "Resetting scores must never take away something the player paid for");
        }

        [Test]
        public void OldSaveFiles_WithTheRemovedUnlockField_StillLoad()
        {
            File.WriteAllText(SaveSystem.FilePath, "{\"version\":1,\"unlockedShifts\":3,\"bestScores\":[100],\"bestStars\":[2]}");
            SaveSystem.Unload();
            Assert.AreEqual(100, SaveSystem.BestScore(0));
            Assert.AreEqual(0, SaveSystem.Data.ownedProducts.Count, "Old star-unlocks must not turn into paid content");
        }
    }
}
