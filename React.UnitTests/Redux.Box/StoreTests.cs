using NUnit.Framework;
using Redux.Box;
using Redux.Core;
using System;
using System.Collections.Generic;

namespace React.UnitTests.ReduxBox
{
    public class StoreTests
    {
        private class TestMiddleware : IMiddleware<string, string>
        {
            private readonly Action<Action<string>, string> dispatch;

            public TestMiddleware(Action<Action<string>, string> dispatch)
            {
                this.dispatch = dispatch;
            }

            public IReduxStore<string, string> Store { get; private set; }

            public void Dispatch(Action<string> next, string action, IReduxStore<string, string> root) {
                dispatch(next, action);
                Store = root;
            }
        }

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
        public void StateChangedReportsTheOldAndNewState()
        {
            var changes = new List<(string, string)>();
            var store = Middleware.Apply(new Store<string, string>("a", Append), 
                new StateUpdateNotifier<string, string>((before, after) => changes.Add((before, after))));

            store.Dispatch("b");

            Assert.That(changes, Is.EqualTo(new[] { ("a", "ab") }));
        }

        [Test]
        public void StateChangedIsNotRaisedWhenTheReducerReturnsTheSameState()
        {
            var raised = false;
            var store = Middleware.Apply(new Store<string, string>("a", (state, action) => state),
                new StateUpdateNotifier<string, string>((before, after) => raised = true));

            store.Dispatch("b");

            Assert.That(raised, Is.False);
        }

        [Test]
        public void MiddlewareRunsInOrderAroundTheReducer()
        {
            var log = new List<string>();
            TestMiddleware Logger(string name) => new TestMiddleware((next, action) =>
            {
                log.Add(name + " before");
                next(action + name);
                log.Add(name + " after");
            });
            var store = Middleware.Apply(new Store<string, string>("", (state, action) => { log.Add("reduce " + action); return action; }), Logger("1"), Logger("2"));

            store.Dispatch("x");

            Assert.That(log, Is.EqualTo(new[] { "1 before", "2 before", "reduce x12", "2 after", "1 after" }));
        }

        [Test]
        public void MiddlewareCanSwallowAnAction()
        {
            var store = Middleware.Apply(new Store<string, string>("a", Append), new TestMiddleware((next, action) => { }));

            store.Dispatch("b");

            Assert.That(store.State, Is.EqualTo("a"));
        }

        [Test]
        public void MiddlewareCanDispatchSeveralActionsAsOneChange()
        {
            var changes = new List<(string, string)>();
            var store = Middleware.Apply(new Store<string, string>("a", Append),
                new StateUpdateNotifier<string, string>((before, after) => changes.Add((before, after))),
                new TestMiddleware((next, action) => { next(action); next(action); }));

            store.Dispatch("b");

            Assert.That(changes, Is.EqualTo(new[] { ("a", "abb") }));
        }

        [Test]
        public void MiddlewareIsGivenTheStore()
        {
            var middleware = new TestMiddleware((next, action) => next(action));

            var store = Middleware.Apply(new Store<string, string>("a", Append), middleware);
            store.Dispatch("");

            Assert.That(middleware.Store, Is.SameAs(store));
        }

        [Test]
        public void MissingMiddlewareIsIgnored()
        {
            var store = Middleware.Apply(new Store<string, string>("a", Append), new NullMiddleware<string, string>());

            store.Dispatch("b");

            Assert.That(store.State, Is.EqualTo("ab"));
        }

        [Test]
        public void AFailingReducerLeavesTheStateUnchanged()
        {
            var raised = false;
            var store = Middleware.Apply(new Store<string, string>("a", (state, action) => throw new FormatException()),
                new StateUpdateNotifier<string, string>((before, after) => raised = true));

            Assert.Throws<FormatException>(() => store.Dispatch("b"));

            Assert.That(store.State, Is.EqualTo("a"));
            Assert.That(raised, Is.False);
        }
    }
}
