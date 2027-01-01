using NUnit.Framework;
using React.Box.Elements;
using React.Box.Events;
using React.Core;
using React.Core.Mocks;
using System;
using System.Linq;
using static React.Core.Mocks.Rendering;

namespace React.Box.UnitTests
{
    public class LineTests
    {
        private static readonly Bounds bounds = new Bounds(10, 20, 100, 200);

        private static LineElement Horizontal(params IElement?[] children) => new LineElement(new LineProps(LineDirection.Horizontal), children);
        private static LineElement Vertical(params IElement?[] children) => new LineElement(new LineProps(LineDirection.Vertical), children);

        [Test]
        public void PropsAreRequired()
        {
            Assert.Throws<InvalidOperationException>(() => new LineElement(null!));
        }

        [Test]
        public void HorizontalChildrenAreLaidOutLeftToRight()
        {
            var first = new MockElement(30, 40);
            var second = new MockElement(5, 60);

            var state = Horizontal(first, second).Update(null, Context(), bounds);

            AssertBounds(first.LastState.AvailableBounds, 10, 20, 100, 200);
            AssertBounds(second.LastState.AvailableBounds, 40, 20, 70, 200);
            AssertBounds(state.BoundingBox, 10, 20, 35, 60);
        }

        [Test]
        public void VerticalChildrenAreLaidOutTopToBottom()
        {
            var first = new MockElement(30, 40);
            var second = new MockElement(5, 60);

            var state = Vertical(first, second).Update(null, Context(), bounds);

            AssertBounds(first.LastState.AvailableBounds, 10, 20, 100, 200);
            AssertBounds(second.LastState.AvailableBounds, 10, 60, 100, 160);
            AssertBounds(state.BoundingBox, 10, 20, 30, 100);
        }

        [Test]
        public void NullChildrenTakeNoSpaceAndAreNotRendered()
        {
            var child = new MockElement(30, 40);

            var state = Horizontal(null, child, null).Update(null, Context(), bounds);
            state.Render(new MockRenderer());

            AssertBounds(child.LastState.AvailableBounds, 10, 20, 100, 200);
            AssertBounds(state.BoundingBox, 10, 20, 30, 40);
            Assert.That(child.LastState.RenderedWith, Has.Count.EqualTo(1));
        }

        [Test]
        public void ChildrenKeepTheirStateByPosition()
        {
            var children = new[] { new MockElement(), new MockElement() };

            var original = Horizontal(children).Update(null, Context(), bounds);
            Horizontal(children).Update(original, Context(), bounds);

            foreach (var child in children)
            {
                Assert.That(child.States[0].Existing, Is.Null);
                Assert.That(child.States[1].Existing, Is.SameAs(child.States[0]));
            }
        }

        [Test]
        public void RemovingTheLastChildKeepsTheStateOfTheOthers()
        {
            var first = new MockElement();

            var original = Horizontal(first, new MockElement()).Update(null, Context(), bounds);
            Horizontal(first).Update(original, Context(), bounds);

            Assert.That(first.States[1].Existing, Is.SameAs(first.States[0]));
        }

        [Test]
        public void StateOfADifferentKindOfElementIsIgnored()
        {
            var child = new MockElement();

            Horizontal(child).Update(new MockElement().Update(null, Context(), bounds), Context(), bounds);

            Assert.That(child.LastState.Existing, Is.Null);
        }

        [Test]
        public void EventsAndRenderingReachEveryChild()
        {
            var children = new[] { new MockElement(), new MockElement() };
            var renderer = new MockRenderer();
            var @event = new MockEvent();

            var state = Horizontal(children).Update(null, Context(), bounds);
            state.FireEvents(@event);
            state.Render(renderer);

            foreach (var child in children.Select(c => c.LastState))
            {
                Assert.That(child.Events, Is.EqualTo(new[] { @event }));
                Assert.That(child.RenderedWith, Is.EqualTo(new[] { renderer }));
            }
        }

        private class MockResult : IEventResult
        {
        }

        [Test]
        public void EventsStopAtTheFirstChildThatReturnsAResult()
        {
            var children = new[] { new MockElement(), new MockElement(), new MockElement() };
            var result = new MockResult();

            var state = Horizontal(children).Update(null, Context(), bounds);
            children[1].LastState.OnEvent = _ => result;

            Assert.That(state.FireEvent(new MockEvent()), Is.SameAs(result));
            Assert.That(children.Select(c => c.LastState.Events.Count), Is.EqualTo(new[] { 1, 1, 0 }));
        }

        [Test]
        public void ThereIsNoResultWhenNoChildReturnsOne()
        {
            Assert.That(Horizontal(new MockElement(), null).Update(null, Context(), bounds).FireEvent(new MockEvent()), Is.Null);
        }

        [Test]
        public void MouseButtonsOnlyReachTheChildUnderThem()
        {
            var children = new[] { new MockElement(30, 40), new MockElement(30, 40) };
            var @event = new MouseButtonEvent(45, 30, MouseButton.Primary, MouseButtonState.Down);

            Horizontal(children[0], null, children[1]).Update(null, Context(), bounds).FireEvent(@event);

            Assert.That(children[0].LastState.Events, Is.Empty);
            Assert.That(children[1].LastState.Events, Is.EqualTo(new[] { @event }));
        }

        [Test]
        public void MouseMovesReachTheChildrenTheyLeaveAndEnter()
        {
            var children = new[] { new MockElement(30, 40), new MockElement(30, 40), new MockElement(30, 40) };
            var @event = new MouseMoveEvent { FromX = 15, FromY = 30, ToX = 45, ToY = 30 };

            Horizontal(children).Update(null, Context(), bounds).FireEvent(@event);

            Assert.That(children.Select(c => c.LastState.Events.Count), Is.EqualTo(new[] { 1, 1, 0 }));
        }

        [Test]
        public void TargettedEventsReachEveryTargetAndNothingElse()
        {
            var children = new[] { new MockElement(), new MockElement(), new MockElement() };

            var state = Horizontal(children).Update(null, Context(), bounds);
            children[0].LastState.OnEvent = _ => new MockResult();
            state.FireEvent(new FocusChangeEvent { From = new ElementPath(new[] { "0" }), To = new ElementPath(new[] { "2", "deeper" }) });

            Assert.That(children.Select(c => c.LastState.Events.Count), Is.EqualTo(new[] { 1, 0, 1 }));
        }

        [Test]
        public void KeysAreOfferedToEveryChildUntilOneHandlesThemWithoutAFocusContext()
        {
            var children = new[] { new MockElement(), new MockElement(), new MockElement() };
            var result = new MockResult();
            var key = new KeyboardEvent("x", "x", true);

            var state = Horizontal(children).Update(null, Context(), bounds);
            state.FireEvent(key);
            Assert.That(children.Select(c => c.LastState.Events.Count), Is.EqualTo(new[] { 1, 1, 1 }));

            children[1].LastState.OnEvent = _ => result;
            Assert.That(state.FireEvent(key), Is.SameAs(result));
            Assert.That(children.Select(c => c.LastState.Events.Count), Is.EqualTo(new[] { 2, 2, 1 }));
        }

        [Test]
        public void PathsListKeysAndPositionsFromTheRootDown()
        {
            var key = Guid.NewGuid();
            var child = new MockElement();

            Horizontal(null, Keyed((key, child))).Update(null, Context(), bounds);

            Assert.That(child.LastState.Path.Path, Is.EqualTo(new[] { "1", key.ToString() }));
        }

        private static LineElement Keyed(params (Guid?, IElement)[] children)
        {
            return new LineElement(new LineProps(LineDirection.Vertical), children.Select(c => new Child { Key = c.Item1, Element = c.Item2 }).ToArray());
        }

        [Test]
        public void KeyedChildrenKeepTheirStateWhenTheyMove()
        {
            var (firstKey, secondKey) = (Guid.NewGuid(), Guid.NewGuid());
            var (first, second, added) = (new MockElement(), new MockElement(), new MockElement());

            var original = Keyed((firstKey, first), (secondKey, second)).Update(null, Context(), bounds);
            Keyed((Guid.NewGuid(), added), (secondKey, second), (firstKey, first)).Update(original, Context(), bounds);

            Assert.That(added.LastState.Existing, Is.Null);
            Assert.That(first.LastState.Existing, Is.SameAs(first.States[0]));
            Assert.That(second.LastState.Existing, Is.SameAs(second.States[0]));
        }

        [Test]
        public void KeyedChildrenAreLaidOutInTheOrderGiven()
        {
            var (firstKey, secondKey) = (Guid.NewGuid(), Guid.NewGuid());
            var (first, second) = (new MockElement(10, 10), new MockElement(10, 30));

            var original = Keyed((firstKey, first), (secondKey, second)).Update(null, Context(), bounds);
            Keyed((secondKey, second), (firstKey, first)).Update(original, Context(), bounds);

            AssertBounds(second.LastState.BoundingBox, 10, 20, 10, 30);
            AssertBounds(first.LastState.BoundingBox, 10, 50, 10, 10);
        }

        [Test]
        public void AChildWithANewKeyStartsAfresh()
        {
            var child = new MockElement();

            var original = Keyed((Guid.NewGuid(), child)).Update(null, Context(), bounds);
            Keyed((Guid.NewGuid(), child)).Update(original, Context(), bounds);

            Assert.That(child.LastState.Existing, Is.Null);
        }

        [Test]
        public void EventsSkipNullChildren()
        {
            var child = new MockElement();

            Horizontal(null, child).Update(null, Context(), bounds).FireEvents(new MockEvent());

            Assert.That(child.LastState.Events, Has.Count.EqualTo(1));
        }

        [Test]
        public void AddingAChildKeepsTheStateOfTheOthers()
        {
            var first = new MockElement();
            var added = new MockElement();

            var original = Horizontal(first).Update(null, Context(), bounds);
            Horizontal(first, added).Update(original, Context(), bounds);

            Assert.That(first.States[1].Existing, Is.SameAs(first.States[0]));
            Assert.That(added.LastState.Existing, Is.Null);
        }

        [Test]
        public void ALineWithNoChildrenTakesNoSpace()
        {
            AssertBounds(Horizontal().Update(null, Context(), bounds).BoundingBox, 10, 20, 0, 0);
            AssertBounds(Vertical().Update(null, Context(), bounds).BoundingBox, 10, 20, 0, 0);
            AssertBounds(Horizontal(null, null).Update(null, Context(), bounds).BoundingBox, 10, 20, 0, 0);
        }
    }
}
