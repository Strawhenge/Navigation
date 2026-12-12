using NUnit.Framework;
using Strawhenge.Navigation.Unity.Maneuvers;

namespace Strawhenge.Navigation.Unity.Tests
{
    // A pivot or jump's left-foot version plays only when the left foot is known to be planted.
    public class FootVariantIdTests
    {
        const int Id = 1;
        const int LeftFootPlantedId = 7;

        [TestCase(true)]
        [TestCase(false)]
        [TestCase(null)]
        public void Without_a_left_foot_version_the_id_plays_for_either_foot(bool? rightFootPlanted)
        {
            var id = new FootVariantId(Id);

            Assert.AreEqual(Id, id.For(rightFootPlanted));
        }

        [Test]
        public void Left_foot_version_plays_when_the_left_foot_is_planted()
        {
            var id = new FootVariantId(Id, LeftFootPlantedId);

            Assert.AreEqual(LeftFootPlantedId, id.For(rightFootPlanted: false));
        }

        [Test]
        public void Id_plays_when_the_right_foot_is_planted()
        {
            var id = new FootVariantId(Id, LeftFootPlantedId);

            Assert.AreEqual(Id, id.For(rightFootPlanted: true));
        }

        [Test]
        public void Id_plays_when_the_planted_foot_is_not_known()
        {
            var id = new FootVariantId(Id, LeftFootPlantedId);

            Assert.AreEqual(Id, id.For(rightFootPlanted: null));
        }
    }
}
