using NUnit.Framework;
using UnityEngine;

namespace WoodsGame.Tests
{
    /// <summary>Save slots: each slot keeps its own game, slot 1 is the old single save, a test key stays isolated.</summary>
    public class SaveSlotTests
    {
        string _keyBefore;

        [SetUp] public void SetUp() { _keyBefore = SaveSystem.Key; }
        [TearDown] public void TearDown() { SaveSystem.Key = _keyBefore; }

        [Test]
        public void SlotOneIsTheOldSingleSave()
        {
            Assert.AreEqual("woods_save_v2", SaveSystem.KeyFor(0));
            Assert.AreNotEqual(SaveSystem.KeyFor(1), SaveSystem.KeyFor(2));
            Assert.AreNotEqual(SaveSystem.KeyFor(0), SaveSystem.KeyFor(1));
        }

        [Test]
        public void TestKeyIgnoresRealSlots()
        {
            SaveSystem.Key = "woods_save_TEST_slots";
            SaveSystem.Delete();
            Assert.IsFalse(SaveSystem.HasAny, "a test key only sees itself");
            SaveSystem.Save(new PlayerState());
            Assert.IsTrue(SaveSystem.HasAny);
            SaveSystem.Delete();
        }

        [Test]
        public void DescribeEmptyAndUsed()
        {
            // writes straight to a slot key and restores whatever was there
            string key = SaveSystem.KeyFor(2);
            string had = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            try
            {
                PlayerPrefs.DeleteKey(key);
                Assert.AreEqual("3. (vacía)", SaveSystem.Describe(2));
                var s = PlayerState.NewCharacter(KnightClass.Default, "Aria");
                s.level = 4;
                PlayerPrefs.SetString(key, JsonUtility.ToJson(s));
                StringAssert.StartsWith("3. Aria · ", SaveSystem.Describe(2));
                StringAssert.EndsWith("Nv 4", SaveSystem.Describe(2));
            }
            finally
            {
                if (had != null) PlayerPrefs.SetString(key, had); else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}
