using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OddOrder.EditorTools;
using UnityEditor;

namespace OddOrder.Tests
{
    /// <summary>Checks which shifts are for sale, and that the product IDs are valid for Google Play Console.</summary>
    public class StoreCatalogTests
    {
        private GameDatabase db;

        [SetUp]
        public void SetUp()
        {
            db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ArtAssets.DatabasePath);
            if (db == null) Assert.Ignore("No GameDatabase yet. Run Odd Order > Build Everything first.");
        }

        [Test]
        public void ExactlyTheTwoLockedShifts_AreProducts_AndShiftOneIsFree()
        {
            Assert.IsFalse(db.shifts[0].IsPaid, "Quiet Night must stay free");
            Assert.AreEqual("Midnight Rush", db.shifts[1].displayName);
            Assert.AreEqual(ProductIds.MidnightRush, db.shifts[1].productId);
            Assert.AreEqual("Full Moon Frenzy", db.shifts[2].displayName);
            Assert.AreEqual(ProductIds.FullMoonFrenzy, db.shifts[2].productId);
            Assert.AreEqual(2, db.shifts.Count(s => s.IsPaid), "Only the two locked shifts may be for sale");
        }

        [Test]
        public void ProductIds_AreUnique_AndValidForGooglePlay()
        {
            // Google Play: lowercase letters, digits, underscores, periods; start with a letter or digit; max 40 chars.
            var valid = new Regex("^[a-z0-9][a-z0-9_.]{0,39}$");
            var ids = db.shifts.Where(s => s.IsPaid).Select(s => s.productId).ToList();
            foreach (string id in ids) Assert.IsTrue(valid.IsMatch(id), id + " is not a valid Play Console product ID");
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "Product IDs must be unique");
        }
    }
}
