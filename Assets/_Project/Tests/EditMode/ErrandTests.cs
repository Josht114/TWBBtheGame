using System.Linq;
using NUnit.Framework;
using Oil.Interaction;

namespace Oil.Tests.EditMode
{
    public class ErrandTests
    {
        private static Deed Take(string item) => new Deed { Kind = DeedKind.Take, Item = item, Place = "a" };
        private static Deed Use(string item, int times = 1) => new Deed { Kind = DeedKind.Use, Item = item, Place = "b", Times = times };

        [Test]
        public void Tool_IsNeededFirst_AndLastsUntilItsLastJob()
        {
            var errand = new Errand();
            Deed pick = Take("pick"), vein = Use("pick", 3), wall = Use("pick");
            foreach (Deed deed in new[] { pick, vein, wall }) errand.Add(deed);
            CollectionAssert.AreEqual(new[] { pick }, errand.Available);
            errand.Do(pick);
            for (int i = 0; i < 3; i++) { Assert.IsFalse(vein.Done); errand.Do(vein); }
            Assert.AreEqual("pick", errand.Holding);
            Assert.IsFalse(errand.Finished);
            errand.Do(wall);
            Assert.IsNull(errand.Holding);
            Assert.IsTrue(errand.Finished);
        }

        [Test]
        public void SeveralOfAThing_AreCarriedOneAtATime()
        {
            var errand = new Errand();
            Deed first = Take("bucket"), second = Take("bucket"), fire = Use("bucket"), other = Use("bucket");
            foreach (Deed deed in new[] { first, second, fire, other }) errand.Add(deed);
            errand.Do(second);
            CollectionAssert.DoesNotContain(errand.Available, first);
            errand.Do(fire);
            Assert.IsNull(errand.Holding);
            errand.Do(first);
            errand.Do(other);
            Assert.IsTrue(errand.Finished);
        }

        [Test]
        public void Leaving_ComesLast_AndLookingIsOptional()
        {
            var errand = new Errand();
            var door = new Deed { Kind = DeedKind.Go, Place = "door" };
            var picture = new Deed { Kind = DeedKind.Look, Place = "wall" };
            Deed valve = Use(null, 2);
            foreach (Deed deed in new[] { door, picture, valve }) errand.Add(deed);
            CollectionAssert.AreEquivalent(new[] { picture, valve }, errand.Available);
            errand.Do(valve);
            errand.Do(valve);
            Assert.AreEqual(2, errand.Available.Count());
            errand.Do(door);
            Assert.IsTrue(errand.Finished);
        }

        [Test]
        public void WhatIsCarried_IsKeptForTheNextErrand()
        {
            var errand = new Errand();
            Deed take = Take("son");
            errand.Add(take);
            errand.Do(take);
            errand.Clear();
            Assert.AreEqual("son", errand.Holding);
            errand.Add(Use("son"));
            Assert.AreEqual(1, errand.Available.Count());
        }
    }
}
