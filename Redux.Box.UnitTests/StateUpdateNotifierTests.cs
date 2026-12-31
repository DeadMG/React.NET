using NUnit.Framework;
using Redux.Core;
using System;
using System.Collections.Generic;

namespace Redux.Box.UnitTests
{
    public class StateUpdateNotifierTests
    {
        private readonly List<(string, string)> changes = new List<(string, string)>();

        private IReduxStore<string, string> Create(Func<string, string, string> reducer, params IMiddleware<string, string>[] others)
        {
            var notifier = new StateUpdateNotifier<string, string>((before, after) => changes.Add((before, after)));
            return Middleware.Apply(new Store<string, string>("a", reducer), [notifier, .. others]);
        }

        [Test]
        public void ReportsTheOldAndNewState()
        {
            Create((state, action) => state + action).Dispatch("b");

            Assert.That(changes, Is.EqualTo(new[] { ("a", "ab") }));
        }

        [Test]
        public void ReportsNothingWhenTheReducerReturnsTheSameState()
        {
            Create((state, action) => state).Dispatch("b");

            Assert.That(changes, Is.Empty);
        }

        [Test]
        public void ReportsNothingWhenTheReducerFails()
        {
            var store = Create((state, action) => throw new FormatException());

            Assert.Throws<FormatException>(() => store.Dispatch("b"));

            Assert.That(changes, Is.Empty);
        }

        [Test]
        public void SeveralActionsFromLaterMiddlewareAreReportedAsOneChange()
        {
            var store = Create((state, action) => state + action, new MockMiddleware((next, action) => { next(action); next(action); }));

            store.Dispatch("b");

            Assert.That(changes, Is.EqualTo(new[] { ("a", "abb") }));
        }
    }
}
