using React.Box.Events;
using React.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace React.Box.Elements
{
    public class LineProps
    {
        public LineProps(LineDirection direction)
        {
            this.Direction = direction;
        }

        public LineDirection Direction { get; }
    }

    public class LineElement : Element<LineState, LineElement>
    {
        public LineElement(LineProps props)
            : this(props, new Child[0])
        {
        }

        public LineElement(LineProps props, params IElement[] children)
            : this(props, children.Select(x => new Child { Element = x }).ToArray())
        {
        }

        public LineElement(LineProps props, params Child[] children)
        {
            if (props == null) throw new InvalidOperationException();
            this.Children = children;
            this.Props = props;
        }

        public Child[] Children { get; }
        public LineProps Props { get; }
    }

    public class LineState : IElementState
    {
        private readonly IComponentContext context;
        private readonly Dictionary<string, IElementState> nestedElementStates = new Dictionary<string, IElementState>();
        private readonly Dictionary<string, ElementPath> nestedElementPaths = new Dictionary<string, ElementPath>();

        public LineState(LineState existing, LineElement e, RenderContext context, Bounds bounds, ElementPathBuilder path)
        {
            this.context = context.Context;
            var childBounds = bounds;

            foreach (var (child, index) in e.Children.Zip(Enumerable.Range(0, e.Children.Length)))
            {
                var key = child?.Key?.ToString() ?? index.ToString();
                var result = path.With(key, () =>
                {
                    nestedElementPaths[key] = path.Materialise();
                    return child?.Element?.Update(existing?.nestedElementStates?.GetValueOrDefault(key), context, childBounds, path);
                });
                if (result != null) childBounds = childBounds.Remaining(e.Props.Direction, result.BoundingBox);
                nestedElementStates[key] = result;
            }

            BoundingBox = bounds.Sum(e.Props.Direction, nestedElementStates.Where(p => p.Value != null).Select(p => p.Value.BoundingBox));
        }

        public Bounds BoundingBox { get; }

        public IEventResult? FireEvent(IEvent @event)
        {
            foreach (var child in nestedElementStates)
            {
                if (child.Value == null || !@event.CanReach(child.Value.BoundingBox, nestedElementPaths[child.Key], context)) continue;

                var result = child.Value.FireEvent(@event);
                if (result != null && @event is not ITargettedEvent) return result;
            }

            return null;
        }

        public void Render(IRenderer r)
        {
            foreach (var element in nestedElementStates)
            {
                element.Value?.Render(r);
            }
        }
    }
}
