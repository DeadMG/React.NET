using NUnit.Framework;
using React.Core;
using React.Core.Mocks;
using System.Collections.Generic;

namespace React.Box.UnitTests
{
    public class EventHandlersTests
    {
        private static KeyboardEvent Key(string name) => new KeyboardEvent(name, null, true);

        [Test]
        public void EachEventGoesToTheHandlerForItsTypeInOrder()
        {
            var seen = new List<string>();

            new EventHandlers()
                .Add<KeyboardEvent>(key => seen.Add(key.KeyName))
                .Add<MouseMoveEvent>(move => seen.Add($"{move.X},{move.Y}"))
                .Execute(new IEvent[] { Key("a"), new MouseMoveEvent { X = 1, Y = 2 }, new MockEvent(), Key("b") });

            Assert.That(seen, Is.EqualTo(new[] { "a", "1,2", "b" }));
        }

        [Test]
        public void EachHandlerStartsFromTheStateTheLastOneReturned()
        {
            var result = new EventHandlers<string>()
                .Add<KeyboardEvent>((state, key) => state + key.KeyName)
                .Add<MouseMoveEvent>((state, move) => $"({state})")
                .Execute("s", new IEvent[] { Key("a"), new MouseMoveEvent { X = 1, Y = 2 }, new MockEvent(), Key("b") });

            Assert.That(result, Is.EqualTo("(sa)b"));
        }

        [Test]
        public void TheStateIsUnchangedWhenNothingHandlesTheEvents()
        {
            var state = new object();

            var result = new EventHandlers<object>()
                .Add<KeyboardEvent>((existing, key) => new object())
                .Execute(state, new IEvent[] { new MockEvent() });

            Assert.That(result, Is.SameAs(state));
        }
    }
}
