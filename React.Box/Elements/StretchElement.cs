using React.Box.Events;
using React.Core;

namespace React.Box.Elements
{
    public class StretchElement : Element<StretchElementState, StretchElement>
    {
        public StretchElement(IElement? child)
        {
            this.Child = child;
        }

        public IElement? Child { get; }
    }

    public class StretchElementState : IElementState
    {
        private readonly IElementState? nestedState;

        public StretchElementState(StretchElementState? existing, StretchElement element, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            nestedState = element.Child?.Update(existing?.nestedState, context, bounds, path);
            BoundingBox = bounds;
        }

        public Bounds BoundingBox { get; set; }

        public IEventResult? FireEvent(IEvent @event)
        {
            if (nestedState == null) return null;
            if (@event is ILocationEvent location && !location.IsInBounds(nestedState.BoundingBox)) return null;

            return nestedState.FireEvent(@event);
        }

        public void Render(IRenderer r)
        {
            nestedState?.Render(r);
        }
    }
}
