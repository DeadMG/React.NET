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

        public FixedWidthElementState Update(FixedWidthElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path)
        {
            return new FixedWidthElementState(Width, bounds);
        }

        public IElementState Update(IElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path)
        {
            return Update(existing as FixedWidthElementState, renderContext, bounds, path);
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
