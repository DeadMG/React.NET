using NUnit.Framework;
using System;

namespace Redux.Box.UnitTests
{
    public class StoreTests
    {
        private static string Append(string state, string action) => state + action;

        [Test]
        public void StartsWithTheInitialState()
        {
            Assert.That(new Store<string, string>("a", Append).State, Is.EqualTo("a"));
        }

        [Test]
        public void DispatchReducesTheCurrentState()
        {
            var store = new Store<string, string>("a", Append);

            store.Dispatch("b");
            store.Dispatch("c");

            Assert.That(store.State, Is.EqualTo("abc"));
        }

        [Test]
        public void AFailingReducerLeavesTheStateUnchanged()
        {
            var store = new Store<string, string>("a", (state, action) => throw new FormatException());

            Assert.Throws<FormatException>(() => store.Dispatch("b"));

            Assert.That(store.State, Is.EqualTo("a"));
        }
    }
}
