using System;
using System.Collections.Generic;

namespace React.Core.Mocks
{
    /// <summary>An element of a fixed size that records how it was updated.</summary>
    public class MockElement : IElement<MockElementState>
    {
        private readonly int width;
        private readonly int height;

        public MockElement(int width = 10, int height = 10)
        {
            this.width = width;
            this.height = height;
        }

        public List<MockElementState> States { get; } = new List<MockElementState>();
        public MockElementState LastState => States[States.Count - 1];

        public MockElementState Update(IElementState? existing, RenderContext renderContext, Bounds bounds, ElementPathBuilder path)
        {
            var state = new MockElementState(existing, renderContext, bounds, new Bounds(bounds.X, bounds.Y, width, height), path.Materialise());
            States.Add(state);
            return state;
        }
    }

    public class MockElementState : IElementState
    {
        public MockElementState(IElementState? existing, RenderContext context, Bounds availableBounds, Bounds boundingBox, ElementPath path)
        {
            this.Existing = existing;
            this.Context = context;
            this.AvailableBounds = availableBounds;
            this.BoundingBox = boundingBox;
            this.Path = path;
        }

        public IElementState? Existing { get; }
        public RenderContext Context { get; }
        public Bounds AvailableBounds { get; }
        public Bounds BoundingBox { get; }
        public ElementPath Path { get; }

        public List<IEvent> Events { get; } = new List<IEvent>();
        public List<IRenderer> RenderedWith { get; } = new List<IRenderer>();
        public Func<IEvent, IEventResult?>? OnEvent { get; set; }

        public IEventResult? FireEvent(IEvent @event)
        {
            Events.Add(@event);
            return OnEvent?.Invoke(@event);
        }

        public void Render(IRenderer r)
        {
            RenderedWith.Add(r);
        }
    }

    public class MockEvent : IEvent
    {
    }
}
