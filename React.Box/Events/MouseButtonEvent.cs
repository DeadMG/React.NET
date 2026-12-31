using React.Box.Events;
using React.Core;

namespace React.Box
{
    public class MouseButtonEvent : IEvent, ILocationEvent
    {
        public MouseButtonEvent(int x, int y, MouseButton button, MouseButtonState buttonState)
        {
            this.X = x;
            this.Y = y;
            this.Button = button;
            this.State = buttonState;
        }

        public int X { get; }
        public int Y { get; }
        public MouseButton Button { get; }
        public MouseButtonState State { get; }

        public bool IsInBounds(Bounds bounds) => bounds.IsInBounds(X, Y);
    }

    public enum MouseButton
    {
        Primary,
        Secondary,
        X1,
        X2
    }

    public enum MouseButtonState
    {
        Up,
        Down
    }
}
