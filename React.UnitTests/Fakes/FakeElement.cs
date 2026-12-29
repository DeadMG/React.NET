using React.Core;
using System;
using System.Collections.Generic;

namespace React.UnitTests.Fakes
{
    /// <summary>An element of a fixed size that records how it was updated.</summary>
    public class FakeElement : IElement
    {
        private readonly int width;
        private readonly int height;

        public FakeElement(int width = 10, int height = 10)
        {
            this.width = width;
            this.height = height;
        }

        public List<FakeElementState> States { get; } = new List<FakeElementState>();
        public FakeElementState LastState => States[States.Count - 1];

        public IElementState Update(IElementState existing, RenderContext renderContext, Bounds bounds)
        {
            var state = new FakeElementState(existing, renderContext, bounds, new Bounds(bounds.X, bounds.Y, width, height));
            States.Add(state);
            return state;
        }
    }

    public class FakeElementState : IElementState
    {
        public FakeElementState(IElementState existing, RenderContext context, Bounds availableBounds, Bounds boundingBox)
        {
            this.Existing = existing;
            this.Context = context;
            this.AvailableBounds = availableBounds;
            this.BoundingBox = boundingBox;
        }

        public IElementState Existing { get; }
        public RenderContext Context { get; }
        public Bounds AvailableBounds { get; }
        public Bounds BoundingBox { get; }

        public List<IEvent> Events { get; } = new List<IEvent>();
        public List<IRenderer> RenderedWith { get; } = new List<IRenderer>();
        public Action<IEvent> OnEvent { get; set; }

        public void FireEvents(IReadOnlyList<IEvent> events)
        {
            Events.AddRange(events);
            foreach (var @event in events) OnEvent?.Invoke(@event);
        }

        public void Render(IRenderer r)
        {
            RenderedWith.Add(r);
        }
    }

    public class FakeEvent : IEvent
    {
    }
}
