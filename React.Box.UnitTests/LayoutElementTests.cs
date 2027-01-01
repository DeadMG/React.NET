using NUnit.Framework;
using React.Box.Elements;
using React.Box.Events;
using React.Core;
using React.Core.Mocks;
using static React.Core.Mocks.Rendering;

namespace React.Box.UnitTests
{
    public class LayoutElementTests
    {
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        [Test]
        public void FixedWidthElementOverridesOnlyTheWidth()
        {
            AssertBounds(new FixedWidthElement(7).Update(null, Context(), bounds).BoundingBox, 10, 20, 7, 200);
        }

        [Test]
        public void StretchElementFillsItsBoundsWhateverItsChildUses()
        {
            var child = new MockElement(1, 1);

            var state = new StretchElement(child).Update(null, Context(), bounds);

            AssertBounds(state.BoundingBox, 10, 20, 100, 200);
            Assert.That(child.LastState.AvailableBounds, Is.SameAs(bounds));
        }

        [Test]
        public void StretchElementWorksWithoutAChild()
        {
            var state = new StretchElement(null).Update(null, Context(), bounds);
            state.FireEvents(new MockEvent());
            state.Render(new MockRenderer());

            AssertBounds(state.BoundingBox, 10, 20, 100, 200);
        }

        [Test]
        public void StretchElementPassesStateEventsAndRenderingToItsChild()
        {
            var child = new MockElement();
            var element = new StretchElement(child);

            AssertPassedOn(element, child);
        }

        [Test]
        public void OverlayElementIsTheSizeOfItsChild()
        {
            var child = new MockElement(30, 40);
            var overlay = new MockElement(50, 60);

            var state = new OverlayElement(new OverlayElementProps(child, overlay)).Update(null, Context(), bounds);

            AssertBounds(state.BoundingBox, 10, 20, 30, 40);
            Assert.That(child.LastState.AvailableBounds, Is.SameAs(bounds));
            Assert.That(overlay.LastState.AvailableBounds, Is.SameAs(child.LastState.BoundingBox));
        }

        [Test]
        public void OverlayElementPassesStateEventsAndRenderingToBothChildren()
        {
            var child = new MockElement();
            var overlay = new MockElement();

            AssertPassedOn(new OverlayElement(new OverlayElementProps(child, overlay)), child, overlay);
        }

        private class MockResult : IEventResult
        {
        }

        [Test]
        public void StretchElementReturnsTheResultOfItsChild()
        {
            var child = new MockElement();
            var result = new MockResult();

            var state = new StretchElement(child).Update(null, Context(), bounds);
            child.LastState.OnEvent = _ => result;

            Assert.That(state.FireEvent(new MockEvent()), Is.SameAs(result));
        }

        [Test]
        public void EventsHandledByAnOverlayDoNotReachTheChildBelow()
        {
            var child = new MockElement();
            var overlay = new MockElement();
            var result = new MockResult();

            var state = new OverlayElement(new OverlayElementProps(child, overlay)).Update(null, Context(), bounds);
            overlay.LastState.OnEvent = _ => result;

            Assert.That(state.FireEvent(new MockEvent()), Is.SameAs(result));
            Assert.That(child.LastState.Events, Is.Empty);
        }

        [Test]
        public void EventsAnOverlayIgnoresAreHandledByTheChildBelow()
        {
            var child = new MockElement();
            var result = new MockResult();

            var state = new OverlayElement(new OverlayElementProps(child, new MockElement())).Update(null, Context(), bounds);
            child.LastState.OnEvent = _ => result;

            Assert.That(state.FireEvent(new MockEvent()), Is.SameAs(result));
        }

        [Test]
        public void KeysHandledByAnOverlayDoNotReachTheChildBelowWithoutAFocusContext()
        {
            var child = new MockElement();
            var overlay = new MockElement();
            var result = new MockResult();

            var state = new OverlayElement(new OverlayElementProps(child, overlay)).Update(null, Context(), bounds);
            overlay.LastState.OnEvent = _ => result;

            Assert.That(state.FireEvent(new KeyboardEvent("x", "x", true)), Is.SameAs(result));
            Assert.That(child.LastState.Events, Is.Empty);
        }

        [Test]
        public void TargettedEventsReachBothAnOverlayAndTheChildBelow()
        {
            var child = new MockElement();
            var overlay = new MockElement();
            var @event = new FocusChangeEvent { From = new ElementPath(new[] { "overlay" }), To = new ElementPath(new[] { "child" }) };

            var state = new OverlayElement(new OverlayElementProps(child, overlay)).Update(null, Context(), bounds);
            overlay.LastState.OnEvent = _ => new MockResult();
            state.FireEvent(@event);

            Assert.That(overlay.LastState.Events, Is.EqualTo(new[] { @event }));
            Assert.That(child.LastState.Events, Is.EqualTo(new[] { @event }));
        }

        [Test]
        public void StretchElementOnlyPassesOnLocationEventsInsideItsChild()
        {
            var child = new MockElement(30, 40);
            var inside = new MouseButtonEvent(25, 30, MouseButton.Primary, MouseButtonState.Down);

            new StretchElement(child).Update(null, Context(), bounds).FireEvents(inside, new MouseButtonEvent(60, 30, MouseButton.Primary, MouseButtonState.Down));
            new StretchElement(null).Update(null, Context(), bounds).FireEvents(inside);

            Assert.That(child.LastState.Events, Is.EqualTo(new[] { inside }));
        }

        private static void AssertPassedOn(IElement element, params MockElement[] children)
        {
            var renderer = new MockRenderer();
            var @event = new MockEvent();

            var state = element.Update(element.Update(null, Context(), bounds), Context(), bounds);
            state.FireEvents(@event);
            state.Render(renderer);

            foreach (var child in children)
            {
                Assert.That(child.States[0].Existing, Is.Null);
                Assert.That(child.States[1].Existing, Is.SameAs(child.States[0]));
                Assert.That(child.States[1].Events, Is.EqualTo(new[] { @event }));
                Assert.That(child.States[1].RenderedWith, Is.EqualTo(new[] { renderer }));
            }
        }
    }
}
