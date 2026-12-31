using NUnit.Framework;
using System.Collections.Generic;

namespace Redux.Box.UnitTests
{
    public class MiddlewareTests
    {
        private readonly Store<string, string> inner = new Store<string, string>("a", (state, action) => state + action);

        [Test]
        public void RunsInOrderAroundTheReducer()
        {
            var log = new List<string>();
            MockMiddleware Logger(string name) => new MockMiddleware((next, action) =>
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
        public void SharesItsStateWithTheInnerStore()
        {
            var store = Middleware.Apply(inner, new MockMiddleware((next, action) => next(action)));
            Assert.That(store.State, Is.EqualTo("a"));

            store.Dispatch("b");
            Assert.That(inner.State, Is.EqualTo("ab"));

            inner.Dispatch("c");
            Assert.That(store.State, Is.EqualTo("abc"));
        }

        [Test]
        public void CanSwallowAnAction()
        {
            var store = Middleware.Apply(inner, new MockMiddleware((next, action) => { }));

            store.Dispatch("b");

            Assert.That(store.State, Is.EqualTo("a"));
        }

        [Test]
        public void CanDispatchAnActionSeveralTimes()
        {
            var store = Middleware.Apply(inner, new MockMiddleware((next, action) => { next(action); next(action); }));

            store.Dispatch("b");

            Assert.That(store.State, Is.EqualTo("abb"));
        }

        [Test]
        public void EachMiddlewareIsGivenTheOutermostStore()
        {
            var first = new MockMiddleware((next, action) => next(action));
            var second = new MockMiddleware((next, action) => next(action));
            var store = Middleware.Apply(inner, first, second);

            store.Dispatch("b");

            Assert.That(first.Store, Is.SameAs(store));
            Assert.That(second.Store, Is.SameAs(store));
        }

        [Test]
        public void NullMiddlewareIsLeftOut()
        {
            Assert.That(Middleware.Apply(inner, new NullMiddleware<string, string>()), Is.SameAs(inner));
        }

        [Test]
        public void NullMiddlewarePassesActionsOn()
        {
            var passedOn = new List<string>();

            new NullMiddleware<string, string>().Dispatch(passedOn.Add, "b", inner);

            Assert.That(passedOn, Is.EqualTo(new[] { "b" }));
        }

        [Test]
        public void ApplyingNoMiddlewareReturnsTheSameStore()
        {
            Assert.That(Middleware.Apply(inner), Is.SameAs(inner));
        }
    }
}
