using React.Core;

namespace React.Box.Events
{
    public class MouseMoveEvent : IEvent
    {
        public required int X { get; set; }
        public required int Y { get; set; }
    }
}
