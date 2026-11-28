using NUnit.Framework;

namespace WoodsGame.Tests
{
    /// <summary>Auto-updater: release tags are read as versions and only a strictly newer one triggers an update.</summary>
    public class UpdaterTests
    {
        [TestCase("v1.0.1", "1.0.0", true)]
        [TestCase("v1.1.0", "1.0.9", true)]
        [TestCase("2.0.0", "1.9.9", true)]
        [TestCase("v1.0.10", "1.0.9", true)]
        [TestCase("V1.2", "1.1.5", true)]
        [TestCase("v1.0.0", "1.0.0", false)]
        [TestCase("v1.0", "1.0.0", false)]
        [TestCase("v0.9.0", "1.0.0", false)]
        [TestCase("v1.0.1-beta", "1.0.0", true)]
        [TestCase("latest", "1.0.0", false)]
        [TestCase("", "1.0.0", false)]
        public void IsNewer(string latest, string current, bool expected)
        {
            Assert.AreEqual(expected, GameUpdater.IsNewer(latest, current));
        }

        [Test]
        public void ParseFillsMissingParts()
        {
            Assert.AreEqual("1.2.0", GameUpdater.Parse("v1.2").ToString());
            Assert.IsNull(GameUpdater.Parse("v1.x"));
        }

        [Test]
        public void EditorNeverUpdatesItself() => Assert.IsFalse(GameUpdater.Supported);
    }
}
