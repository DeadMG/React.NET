using NUnit.Framework;
using React.Core;
using System;
using System.Collections.Generic;

namespace React.UnitTests.Fakes
{
    public class FakeComponentContext : IComponentContext
    {
    }

    public static class Rendering
    {
        public static RenderContext Context(IComponentContext componentContext = null, IUpdateContext updateContext = null)
        {
            return new RenderContext(new FakeRenderer(), componentContext ?? new FakeComponentContext(), updateContext ?? new FakeUpdateContext(), new HashSet<IDisposable>());
        }

        public static void AssertBounds(Bounds actual, int x, int y, int width, int height)
        {
            Assert.That((actual.X, actual.Y, actual.Width, actual.Height), Is.EqualTo((x, y, width, height)));
        }
    }
}
