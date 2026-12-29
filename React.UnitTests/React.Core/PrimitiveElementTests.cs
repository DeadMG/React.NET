using NUnit.Framework;
using React.Core;
using React.UnitTests.Fakes;

namespace React.UnitTests.ReactCore
{
    public class PrimitiveElementTests
    {
        private readonly Bounds bounds = new Bounds(1, 2, 300, 400);
        private readonly RenderContext context = Rendering.Context();
        private readonly IElementState existing = new FakeElement().Update(null, null, new Bounds(0, 0, 0, 0));

        [Test]
        public void TextElementIsUpdatedByTheRenderer()
        {
            var element = new TextElement(new TextElementProps("hello"));

            var state = (FakeTextElementState)element.Update(existing, context, bounds);

            AssertPassedThrough(element, state);
        }

        [Test]
        public void SolidColourElementIsUpdatedByTheRenderer()
        {
            var element = new SolidColourElement(new SolidColourElementProps(new Colour(0, 0, 0, 1)), new FakeElement());

            var state = (FakePrimitiveState)element.Update(existing, context, bounds);

            AssertPassedThrough(element, state);
            Assert.That(state.BoundingBox, Is.SameAs(bounds));
        }

        [Test]
        public void ImageElementIsUpdatedByTheRenderer()
        {
            var element = new ImageElement(new ImageElementProps(null));

            var state = (FakePrimitiveState)element.Update(existing, context, bounds);

            AssertPassedThrough(element, state);
            Assert.That(state.BoundingBox, Is.SameAs(bounds));
        }

        [Test]
        public void TextElementTreatsNullChildrenAsNoChildren()
        {
            Assert.That(new TextElement(new TextElementProps("hello"), null).Children, Is.Empty);
        }

        private void AssertPassedThrough(IElement element, FakePrimitiveState state)
        {
            Assert.That(state.Element, Is.SameAs(element));
            Assert.That(state.Existing, Is.SameAs(existing));
            Assert.That(state.Context, Is.SameAs(context));
        }
    }
}
