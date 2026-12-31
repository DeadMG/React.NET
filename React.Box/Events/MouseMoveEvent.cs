using React.Core;

namespace React.Box.Events
{
    public class MouseMoveEvent : IEvent, ILocationEvent
    {
        public required int? FromX { get; set; }
        public required int? FromY { get; set; }

        public required int ToX { get; set; }
        public required int ToY { get; set; }

        public bool IsInBounds(Bounds bounds) => (FromX.HasValue && bounds.IsInBounds(FromX.Value, FromY.Value)) || bounds.IsInBounds(ToX, ToY);
    }
}
