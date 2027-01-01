using React.Core;

namespace React.Box.Events
{
    public class MouseMoveEvent : IEvent, ILocationEvent
    {
        public required int? FromX { get; set; }
        public required int? FromY { get; set; }

        public required int ToX { get; set; }
        public required int ToY { get; set; }

        public bool IsInBounds(Bounds bounds) => (FromX is int fromX && FromY is int fromY && bounds.IsInBounds(fromX, fromY)) || bounds.IsInBounds(ToX, ToY);
    }
}
