using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace React.Core.Mocks
{
    public class MockComponentContext : IComponentContext
    {
        public IEnumerable<T> AllImplementing<T>()
        {
            throw new NotImplementedException();
        }

        public T Get<T>()
        {
            throw new NotImplementedException();
        }

        public bool TryGet<T>(out T result)
        {
            throw new NotImplementedException();
        }
    }

    public static class Rendering
    {
        public static RenderContext Context(IComponentContext componentContext = null, IUpdateContext updateContext = null)
        {
            return new RenderContext(new MockRenderer(), componentContext ?? new MockComponentContext(), updateContext ?? new MockUpdateContext(), new HashSet<IDisposable>());
        }

        /// <summary>Fires events that arrived in the same frame.</summary>
        public static void FireEvents(this ICanFireEvents target, params IEvent[] events)
        {
            foreach (var @event in events)
            {
                target.FireEvent(@event);
            }
        }

        public static void AssertBounds(Bounds actual, int x, int y, int width, int height)
        {
            Assert.That((actual.X, actual.Y, actual.Width, actual.Height), Is.EqualTo((x, y, width, height)));
        }
    }
}
