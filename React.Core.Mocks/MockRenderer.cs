using System;

namespace React.Core.Mocks
{
    /// <summary>Lays text out on one line, with every character <see cref="CharacterWidth"/> wide.</summary>
    public class MockRenderer : IRenderer
    {
        public const int CharacterWidth = 10;
        public const int LineHeight = 20;

        public ITextElementState UpdateTextElementState(ITextElementState? existing, TextElement element, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            return new MockTextElementState(existing, element, context, bounds);
        }

        public IElementState UpdateSolidColourElementState(IElementState? existing, SolidColourElement element, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            return new MockPrimitiveState(existing, element, context, bounds);
        }

        public IElementState UpdateImageElementState(IElementState? existing, ImageElement element, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            return new MockPrimitiveState(existing, element, context, bounds);
        }

        public virtual void RenderFrame(IElementState root)
        {
        }
    }

    public class MockPrimitiveState : IElementState
    {
        public MockPrimitiveState(IElementState? existing, IElement element, RenderContext context, Bounds bounds)
        {
            this.Existing = existing;
            this.Element = element;
            this.Context = context;
            this.BoundingBox = bounds;
        }

        public IElementState? Existing { get; }
        public IElement Element { get; }
        public RenderContext Context { get; }
        public Bounds BoundingBox { get; protected set; }

        public virtual IEventResult? FireEvent(IEvent @event)
        {
            return null;
        }

        public void Render(IRenderer r)
        {
        }
    }

    public class MockTextElementState : MockPrimitiveState, ITextElementState
    {
        private readonly TextElementProps props;

        public MockTextElementState(IElementState? existing, TextElement element, RenderContext context, Bounds bounds)
            : base(existing, element, context, bounds)
        {
            props = element.Props;
            BoundingBox = new Bounds(bounds.X, bounds.Y, props.Text.Length * MockRenderer.CharacterWidth, MockRenderer.LineHeight);
        }

        public override IEventResult? FireEvent(IEvent events)
        {
            return null;
        }

        public int? GetTextIndex(int x, int y)
        {
            var column = x - BoundingBox.X;
            var row = y - BoundingBox.Y;
            if (column < 0 || column > BoundingBox.Width || row < 0 || row >= BoundingBox.Height) return null;
            // Like the real renderer, the second half of a character counts as the position after it.
            return Math.Min((column + MockRenderer.CharacterWidth / 2) / MockRenderer.CharacterWidth, props.Text.Length);
        }
    }
}
