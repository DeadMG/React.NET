using React.Core;

namespace React.Box.Elements
{
    public class FixedWidthElement : IElement<FixedWidthElementState>
    {
        public FixedWidthElement(int width)
        {
            this.Width = width;
        }

        public int Width { get; }

        public FixedWidthElementState Update(FixedWidthElementState? existing, ElementPathBuilder path, RenderContext renderContext, Bounds bounds)
        {
            return new FixedWidthElementState(Width, bounds);
        }

        public IElementState Update(IElementState existing, ElementPathBuilder path, RenderContext renderContext, Bounds bounds)
        {
            return Update(existing as FixedWidthElementState, path, renderContext, bounds);
        }
    }

    public class FixedWidthElementState : IElementState
    {
        public FixedWidthElementState(int width, Bounds bounds)
        {
            BoundingBox = new Bounds(bounds.X, bounds.Y, width, bounds.Height);
        }

        public Bounds BoundingBox { get; }

        public IEventResult? FireEvent(IEvent @event)
        {
            return null;
        }

        public void Render(IRenderer r)
        {
        }
    }
}
