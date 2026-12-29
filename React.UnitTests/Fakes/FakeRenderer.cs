using React.Core;
using System.Collections.Generic;

namespace React.UnitTests.Fakes
{
    /// <summary>Lays text out on one line, with every character <see cref="CharacterWidth"/> wide.</summary>
    public class FakeRenderer : IRenderer
    {
        public const int CharacterWidth = 10;
        public const int LineHeight = 20;

        public ITextElementState UpdateTextElementState(IElementState existing, TextElement element, RenderContext context, Bounds bounds)
        {
            return new FakeTextElementState(existing, element, context, bounds);
        }

        public IElementState UpdateSolidColourElementState(IElementState existing, SolidColourElement element, RenderContext context, Bounds bounds)
        {
            return new FakePrimitiveState(existing, element, context, bounds);
        }

        public IElementState UpdateImageElementState(IElementState existing, ImageElement element, RenderContext context, Bounds bounds)
        {
            return new FakePrimitiveState(existing, element, context, bounds);
        }

        public virtual void RenderFrame(IElementState root)
        {
        }
    }

    public class FakePrimitiveState : IElementState
    {
        public FakePrimitiveState(IElementState existing, IElement element, RenderContext context, Bounds bounds)
        {
            this.Existing = existing;
            this.Element = element;
            this.Context = context;
            this.BoundingBox = bounds;
        }

        public IElementState Existing { get; }
        public IElement Element { get; }
        public RenderContext Context { get; }
        public Bounds BoundingBox { get; protected set; }

        public virtual void FireEvents(IReadOnlyList<IEvent> events)
        {
        }

        public void Render(IRenderer r)
        {
        }
    }

    public class FakeTextElementState : FakePrimitiveState, ITextElementState
    {
        private readonly TextElementProps props;

        public FakeTextElementState(IElementState existing, TextElement element, RenderContext context, Bounds bounds)
            : base(existing, element, context, bounds)
        {
            props = element.Props;
            BoundingBox = new Bounds(bounds.X, bounds.Y, props.Text.Length * FakeRenderer.CharacterWidth, FakeRenderer.LineHeight);
        }

        public override void FireEvents(IReadOnlyList<IEvent> events)
        {
            foreach (var @event in events) props.OnEvent?.Invoke(@event, this);
        }

        public int? GetTextIndex(int x, int y)
        {
            var column = x - BoundingBox.X;
            var row = y - BoundingBox.Y;
            if (column < 0 || column > BoundingBox.Width || row < 0 || row >= BoundingBox.Height) return null;
            return column / FakeRenderer.CharacterWidth;
        }
    }
}
