using React.Core;
using System.Collections.Generic;

namespace React.Box
{
    public class StretchElement : Element<StretchElementState, StretchElement>
    {
        public StretchElement(IElement child)
        {
            this.Child = child;
        }

        public IElement Child { get; }
    }

    public class StretchElementState : IElementState
    {
        private readonly IElementState nestedState;
        
        public StretchElementState(StretchElementState existing, StretchElement element, RenderContext context, Bounds bounds)
        {
            nestedState = element.Child?.Update(existing?.nestedState, context, bounds);
            BoundingBox = bounds;
        }

        public Bounds BoundingBox { get; set; }

        public void FireEvent(IEvent ev)
        {
            nestedState?.FireEvent(ev);
        }

        public void Render(IRenderer r)
        {
            nestedState?.Render(r);
        }
    }
}
