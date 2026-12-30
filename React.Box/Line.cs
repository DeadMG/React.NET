using React.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace React.Box
{
    public class LineProps
    {
        public LineProps(LineDirection direction)
        {
            this.Direction = direction;
        }

        public LineDirection Direction { get; }
    }

    public class Line : Element<LineState, Line>
    {
        public Line(LineProps props)
            : this(props, new Child[0])
        {
        }

        public Line(LineProps props, params IElement[] children)
            : this(props, children.Select(x => new Child { Element = x }).ToArray())
        {
        }

        public Line(LineProps props, params Child[] children)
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
        private readonly Dictionary<string, IElementState> nestedElementStates = new Dictionary<string, IElementState>();

        public LineState(LineState existing, Line e, RenderContext context, Bounds bounds)
        {
            var childBounds = bounds;

            foreach (var (child, index) in e.Children.Zip(Enumerable.Range(0, e.Children.Length)))
            {
                var key = child?.Key?.ToString() ?? index.ToString();
                var result = child?.Element?.Update(existing?.nestedElementStates?.GetValueOrDefault(key), context, childBounds);
                if (result != null) childBounds = childBounds.Remaining(e.Props.Direction, result.BoundingBox);
                nestedElementStates[key] = result;
            }

            BoundingBox = bounds.Sum(e.Props.Direction, nestedElementStates.Where(p => p.Value != null).Select(p => p.Value.BoundingBox));
        }
        
        public Bounds BoundingBox { get; }

        public void FireEvents(FrameEvents events)
        {
            foreach (var child in nestedElementStates)
            {
                child.Value?.FireEvents(events);
            }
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
