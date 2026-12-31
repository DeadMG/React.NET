using React.Box.Events;
using React.Core;

namespace React.Box.Elements
{
    public class OverlayElementProps
    {
        public OverlayElementProps(IElement child, IElement overlay)
        {
            this.Overlay = overlay;
            this.Child = child;
        }

        public IElement Child { get; }
        public IElement Overlay { get; }
    }

    public class OverlayElement : Element<OverlayElementState, OverlayElement>
    {
        public OverlayElement(OverlayElementProps props)
        {
            this.Props = props;
        }

        public OverlayElementProps Props { get; }
    }

    public class OverlayElementState : IElementState
    {
        private readonly IElementState child;
        private readonly IElementState overlay;

        public OverlayElementState(OverlayElementState existing, OverlayElement element, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            child = path.With("child", () => element.Props.Child.Update(existing?.child, context, bounds, path));
            overlay = path.With("overlay", () => element.Props.Overlay.Update(existing?.overlay, context, child.BoundingBox, path));
        }

        public Bounds BoundingBox => child.BoundingBox;

        public IEventResult? FireEvent(IEvent @event)
        {
            var result = overlay.FireEvent(@event);
            if (result != null && @event is not ITargettedEvent) return result;

            return child.FireEvent(@event);
        }

        public void Render(IRenderer r)
        {
            child?.Render(r);
            overlay?.Render(r);
        }
    }
}
