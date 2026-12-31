using NUnit.Framework;
using React.Box.Elements;
using React.Core;
using React.Core.Mocks;
using System;
using System.Collections.Generic;
using static React.Core.Mocks.Rendering;

namespace React.Box.UnitTests
{
    public class EventHandlingElementTests
    {
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        /// <summary>A <see cref="MockElement"/> whose type of state is known.</summary>
        private class TypedMockElement : IElement<MockElementState>
        {
            private readonly MockElement inner = new MockElement(30, 40);

            public List<MockElementState> States => inner.States;
            public MockElementState LastState => inner.LastState;

            public MockElementState Update(MockElementState existing, RenderContext renderContext, Bounds bounds) => (MockElementState)inner.Update(existing, renderContext, bounds);
            public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds) => Update(existing as MockElementState, renderContext, bounds);
        }

        private class MockResult : IEventResult
        {
        }

        private readonly TypedMockElement child = new TypedMockElement();

        private IElementState Update(Func<IEvent, MockElementState, IEventResult> onEvent, IElementState existing = null)
        {
            return HandleEvents.With(onEvent, child).Update(existing, Context(), bounds);
        }

        [Test]
        public void TheHandlerIsGivenTheEventAndTheStateOfItsChild()
        {
            var received = new List<(IEvent, MockElementState)>();
            var @event = new MockEvent();

            Update((e, state) => { received.Add((e, state)); return null; }).FireEvent(@event);

            Assert.That(received, Is.EqualTo(new[] { ((IEvent)@event, child.LastState) }));
        }

        [Test]
        public void TheResultOfTheHandlerIsReturned()
        {
            var result = new MockResult();

            Assert.That(Update((e, state) => result).FireEvent(new MockEvent()), Is.SameAs(result));
        }

        [Test]
        public void EventsTheHandlerIgnoresAreHandledByTheChild()
        {
            var result = new MockResult();
            var @event = new MockEvent();

            var state = Update((e, state) => null);
            child.LastState.OnEvent = _ => result;

            Assert.That(state.FireEvent(@event), Is.SameAs(result));
            Assert.That(child.LastState.Events, Is.EqualTo(new[] { @event }));
        }

        [Test]
        public void PassesLayoutStateAndRenderingToItsChild()
        {
            var state = Update((e, state) => null, Update((e, state) => null));
            state.Render(new MockRenderer());

            AssertBounds(state.BoundingBox, 10, 20, 30, 40);
            Assert.That(child.LastState.AvailableBounds, Is.SameAs(bounds));
            Assert.That(child.LastState.Existing, Is.SameAs(child.States[0]));
            Assert.That(child.LastState.RenderedWith, Has.Count.EqualTo(1));
        }
    }
}
