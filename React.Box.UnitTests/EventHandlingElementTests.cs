using NUnit.Framework;
using React.Box.ComponentContext;
using React.Box.Elements;
using React.Box.Events;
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

            public MockElementState Update(MockElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path) => (MockElementState)inner.Update(existing, renderContext, bounds, path);
            public IElementState Update(IElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path) => Update(existing as MockElementState, renderContext, bounds, path);
        }

        private class MockResult : IEventResult
        {
        }

        private readonly TypedMockElement child = new TypedMockElement();

        private IElementState Update(Func<IEvent, MockElementState, IEventResult?> onEvent, IElementState? existing = null)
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
        public void OnlyLocationEventsInsideItReachAnElement()
        {
            var received = new List<IEvent>();
            var state = Update((e, state) => { received.Add(e); return null; });
            var inside = new MouseButtonEvent(25, 30, MouseButton.Primary, MouseButtonState.Down);
            var outside = new MouseButtonEvent(60, 30, MouseButton.Primary, MouseButtonState.Down);

            state.FireEvents(inside, outside);

            Assert.That(received, Is.EqualTo(new[] { inside }));
            Assert.That(child.LastState.Events, Is.EqualTo(new[] { inside }));
        }

        [Test]
        public void AnElementWithAnIdIsGivenAPathEndingWithIt()
        {
            var id = Guid.NewGuid();
            ElementPath? received = null;

            var state = new StretchElement(HandleEvents.With(id, (IEvent e, MockElementState state, ElementPath path) => { received = path; return null; }, child)).Update(null, Context(), bounds);
            state.FireEvent(new MockEvent());

            Assert.That(received?.Path, Is.EqualTo(new[] { id.ToString() }));
            Assert.That(child.LastState.Path, Is.EqualTo(received));
        }

        [Test]
        public void TargettedEventsPassThroughTheElementsAboveTheirTarget()
        {
            var (outerId, innerId) = (Guid.NewGuid(), Guid.NewGuid());
            var received = new List<string>();

            var inner = HandleEvents.With(innerId, (IEvent e, MockElementState state, ElementPath path) => { received.Add("inner"); return null; }, child);
            var outer = HandleEvents.With(outerId, (IEvent e, EventHandlingElementState<MockElementState> state, ElementPath path) => { received.Add("outer"); return new MockResult(); }, inner);
            var state = outer.Update(null, Context(), bounds);

            state.FireEvent(new FocusChangeEvent { From = null, To = new ElementPath(new[] { outerId.ToString(), innerId.ToString() }) });
            Assert.That(received, Is.EqualTo(new[] { "inner" }));

            state.FireEvent(new FocusChangeEvent { From = null, To = new ElementPath(new[] { outerId.ToString() }) });
            Assert.That(received, Is.EqualTo(new[] { "inner", "outer" }));
        }

        private class MockFocusContext : IFocusContext
        {
            public ElementPath? Focused { get; set; }
        }

        [Test]
        public void KeysOnlyReachTheElementThatIsFocusedWhenTheyArrive()
        {
            var (outerId, innerId) = (Guid.NewGuid(), Guid.NewGuid());
            var received = new List<string>();
            var focus = new MockFocusContext();
            var key = new KeyboardEvent("x", "x", true);

            var inner = HandleEvents.With(innerId, (IEvent e, MockElementState state, ElementPath path) => { received.Add("inner"); return null; }, child);
            var outer = HandleEvents.With(outerId, (IEvent e, EventHandlingElementState<MockElementState> state, ElementPath path) => { received.Add("outer"); return null; }, inner);
            var state = new LineElement(new LineProps(LineDirection.Vertical), outer).Update(null, Context(new TypedComponentContext().Add<IFocusContext>(focus)), bounds);

            state.FireEvent(key);
            Assert.That(received, Is.Empty);

            focus.Focused = new ElementPath(new[] { "0", outerId.ToString(), innerId.ToString() });
            state.FireEvent(key);
            Assert.That(received, Is.EqualTo(new[] { "inner" }));

            focus.Focused = new ElementPath(new[] { "0", outerId.ToString() });
            state.FireEvent(key);
            Assert.That(received, Is.EqualTo(new[] { "inner", "outer" }));

            focus.Focused = new ElementPath(new[] { "1", outerId.ToString() });
            state.FireEvent(key);
            Assert.That(received, Is.EqualTo(new[] { "inner", "outer" }));
        }

        [Test]
        public void KeysReachEveryElementWithoutAFocusContext()
        {
            var received = new List<string>();
            var key = new KeyboardEvent("x", "x", true);

            var inner = HandleEvents.With(Guid.NewGuid(), (IEvent e, MockElementState state, ElementPath path) => { received.Add("inner"); return null; }, child);
            var outer = HandleEvents.With(Guid.NewGuid(), (IEvent e, EventHandlingElementState<MockElementState> state, ElementPath path) => { received.Add("outer"); return null; }, inner);
            outer.Update(null, Context(), bounds).FireEvent(key);

            Assert.That(received, Is.EqualTo(new[] { "outer", "inner" }));
            Assert.That(child.LastState.Events, Is.EqualTo(new[] { key }));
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
