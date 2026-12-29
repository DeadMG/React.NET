using NUnit.Framework;
using React.Box;
using React.Core;
using React.UnitTests.Fakes;
using static React.UnitTests.Fakes.Rendering;

namespace React.UnitTests.ReactBox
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
            var child = new FakeElement(1, 1);

            var state = new StretchElement(child).Update(null, Context(), bounds);

            AssertBounds(state.BoundingBox, 10, 20, 100, 200);
            Assert.That(child.LastState.AvailableBounds, Is.SameAs(bounds));
        }

        [Test]
        public void StretchElementWorksWithoutAChild()
        {
            var state = new StretchElement(null).Update(null, Context(), bounds);
            state.FireEvents(new[] { new FakeEvent() });
            state.Render(new FakeRenderer());

            AssertBounds(state.BoundingBox, 10, 20, 100, 200);
        }

        [Test]
        public void StretchElementPassesStateEventsAndRenderingToItsChild()
        {
            var child = new FakeElement();
            var element = new StretchElement(child);

            AssertPassedOn(element, child);
        }

        [Test]
        public void OverlayElementIsTheSizeOfItsChild()
        {
            var child = new FakeElement(30, 40);
            var overlay = new FakeElement(50, 60);

            var state = new OverlayElement(new OverlayElementProps(child, overlay)).Update(null, Context(), bounds);

            AssertBounds(state.BoundingBox, 10, 20, 30, 40);
            Assert.That(child.LastState.AvailableBounds, Is.SameAs(bounds));
            Assert.That(overlay.LastState.AvailableBounds, Is.SameAs(bounds));
        }

        [Test]
        public void OverlayElementPassesStateEventsAndRenderingToBothChildren()
        {
            var child = new FakeElement();
            var overlay = new FakeElement();

            AssertPassedOn(new OverlayElement(new OverlayElementProps(child, overlay)), child, overlay);
        }

        private static void AssertPassedOn(IElement element, params FakeElement[] children)
        {
            var renderer = new FakeRenderer();
            var @event = new FakeEvent();

            var state = element.Update(element.Update(null, Context(), bounds), Context(), bounds);
            state.FireEvents(new[] { @event });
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
