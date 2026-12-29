using NUnit.Framework;
using Redux.Box;
using Redux.Core;
using System;
using System.Collections.Generic;

namespace React.UnitTests.ReduxBox
{
    public class StoreTests
    {
        private class Middleware : IMiddleware<string>, IMiddlewareCreator<string, string>
        {
            private readonly Action<Action<string>, string> dispatch;

            public Middleware(Action<Action<string>, string> dispatch)
            {
                this.dispatch = dispatch;
            }

            public IReduxStore<string, string> Store { get; private set; }

            public IMiddleware<string> Create(IReduxStore<string, string> store)
            {
                Store = store;
                return this;
            }

            public void Dispatch(Action<string> next, string action) => dispatch(next, action);
        }

        private class NullCreator : IMiddlewareCreator<string, string>
        {
            public IMiddleware<string> Create(IReduxStore<string, string> store) => null;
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
            var store = new Store<string, string>("a", Append);
            var changes = new List<(string, string)>();
            store.StateChanged += (before, after) => changes.Add((before, after));

            store.Dispatch("b");

            Assert.That(changes, Is.EqualTo(new[] { ("a", "ab") }));
        }

        [Test]
        public void StateChangedIsNotRaisedWhenTheReducerReturnsTheSameState()
        {
            var store = new Store<string, string>("a", (state, action) => state);
            var raised = false;
            store.StateChanged += (before, after) => raised = true;

            store.Dispatch("b");

            Assert.That(raised, Is.False);
        }

        [Test]
        public void MiddlewareRunsInOrderAroundTheReducer()
        {
            var log = new List<string>();
            Middleware Logger(string name) => new Middleware((next, action) =>
            {
                log.Add(name + " before");
                next(action + name);
                log.Add(name + " after");
            });
            var store = new Store<string, string>("", (state, action) => { log.Add("reduce " + action); return action; }, Logger("1"), Logger("2"));

            store.Dispatch("x");

            Assert.That(log, Is.EqualTo(new[] { "1 before", "2 before", "reduce x12", "2 after", "1 after" }));
        }

        [Test]
        public void MiddlewareCanSwallowAnAction()
        {
            var store = new Store<string, string>("a", Append, new Middleware((next, action) => { }));

            store.Dispatch("b");

            Assert.That(store.State, Is.EqualTo("a"));
        }

        [Test]
        public void MiddlewareCanDispatchSeveralActionsAsOneChange()
        {
            var store = new Store<string, string>("a", Append, new Middleware((next, action) => { next(action); next(action); }));
            var changes = new List<(string, string)>();
            store.StateChanged += (before, after) => changes.Add((before, after));

            store.Dispatch("b");

            Assert.That(changes, Is.EqualTo(new[] { ("a", "abb") }));
        }

        [Test]
        public void MiddlewareIsGivenTheStore()
        {
            var middleware = new Middleware((next, action) => next(action));

            var store = new Store<string, string>("a", Append, middleware);

            Assert.That(middleware.Store, Is.SameAs(store));
        }

        [Test]
        public void MissingMiddlewareIsIgnored()
        {
            var store = new Store<string, string>("a", Append, null, new NullCreator());

            store.Dispatch("b");

            Assert.That(store.State, Is.EqualTo("ab"));
        }

        [Test]
        public void AFailingReducerLeavesTheStateUnchanged()
        {
            var store = new Store<string, string>("a", (state, action) => throw new FormatException());
            var raised = false;
            store.StateChanged += (before, after) => raised = true;

            Assert.Throws<FormatException>(() => store.Dispatch("b"));

            Assert.That(store.State, Is.EqualTo("a"));
            Assert.That(raised, Is.False);
        }

        [Test]
        public void MiddlewareThatFailsAfterTheReducerRollsTheStateBack()
        {
            var store = new Store<string, string>("a", Append, new Middleware((next, action) => { next(action); throw new FormatException(); }));

            Assert.Throws<FormatException>(() => store.Dispatch("b"));

            Assert.That(store.State, Is.EqualTo("a"));
        }
    }
}
