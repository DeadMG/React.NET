using NUnit.Framework;
using React.Core.Mocks;

namespace React.Core.UnitTests
{
    public class PrimitiveElementTests
    {
        private readonly Bounds bounds = new Bounds(1, 2, 300, 400);
        private readonly RenderContext context = Rendering.Context();
        private readonly IElementState existing = new MockElement().Update(null, Rendering.Context(), new Bounds(0, 0, 0, 0));

        [Test]
        public void TextElementIsUpdatedByTheRenderer()
        {
            var element = new TextElement(new TextElementProps("hello"));
            var existingText = element.Update((IElementState?)null, context, bounds);

            var state = (MockTextElementState)element.Update(existingText, context, bounds);

            AssertPassedThrough(element, state, existingText);
        }

        [Test]
        public void TextElementIgnoresTheStateOfADifferentKindOfElement()
        {
            var state = (MockTextElementState)new TextElement(new TextElementProps("hello")).Update(existing, context, bounds);

            Assert.That(state.Existing, Is.Null);
        }

        [Test]
        public void SolidColourElementIsUpdatedByTheRenderer()
        {
            var element = new SolidColourElement(new SolidColourElementProps(new Colour(0, 0, 0, 1)), new MockElement());

            var state = (MockPrimitiveState)element.Update(existing, context, bounds);

            AssertPassedThrough(element, state, existing);
            Assert.That(state.BoundingBox, Is.SameAs(bounds));
        }

        [Test]
        public void ImageElementIsUpdatedByTheRenderer()
        {
            var element = new ImageElement(new ImageElementProps(null!));

            var state = (MockPrimitiveState)element.Update(existing, context, bounds);

            AssertPassedThrough(element, state, existing);
            Assert.That(state.BoundingBox, Is.SameAs(bounds));
        }

        [Test]
        public void TextElementTreatsNullChildrenAsNoChildren()
        {
            Assert.That(new TextElement(new TextElementProps("hello"), null).Children, Is.Empty);
        }

        private void AssertPassedThrough(IElement element, MockPrimitiveState state, IElementState expectedExisting)
        {
            Assert.That(state.Element, Is.SameAs(element));
            Assert.That(state.Existing, Is.SameAs(expectedExisting));
            Assert.That(state.Context, Is.SameAs(context));
        }
    }
}
