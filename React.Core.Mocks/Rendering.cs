using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace React.Core.Mocks
{
    /// <summary>A context with nothing in it.</summary>
    public class MockComponentContext : IComponentContext
    {
        public IEnumerable<T> AllImplementing<T>()
        {
            return Enumerable.Empty<T>();
        }

        public T Get<T>() where T : notnull
        {
            throw new InvalidOperationException();
        }

        public bool TryGet<T>([MaybeNullWhen(false)] out T result) where T : notnull
        {
            result = default;
            return false;
        }
    }

    public static class Rendering
    {
        public static RenderContext Context(IComponentContext? componentContext = null, IUpdateContext? updateContext = null)
        {
            return new RenderContext(new MockRenderer(), componentContext ?? new MockComponentContext(), updateContext ?? new MockUpdateContext(), new HashSet<IDisposable>());
        }

        /// <summary>Updates an element as the root of the tree.</summary>
        public static IElementState Update(this IElement element, IElementState? existing, RenderContext context, Bounds bounds)
        {
            return element.Update(existing, context, bounds, new ElementPathBuilder());
        }

        /// <summary>Fires events one after another, without updating the element in between.</summary>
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
