using React.Core;

namespace React.Box.Events
{
    public class MouseMoveEvent : IEvent, ILocationEvent
    {
        public required int X { get; set; }
        public required int Y { get; set; }

        public bool IsInBounds(Bounds bounds) => bounds.IsInBounds(X, Y);
    }
}
