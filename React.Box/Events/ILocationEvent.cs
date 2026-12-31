using React.Core;

namespace React.Box.Events
{
    public interface ILocationEvent
    {
        bool IsInBounds(Bounds bounds);
    }
}
