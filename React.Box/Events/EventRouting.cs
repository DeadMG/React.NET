using React.Core;

namespace React.Box.Events
{
    public static class EventRouting
    {
        /// <summary>Whether an event could be for an element with these bounds at this path, or for something inside it.</summary>
        public static bool CanReach(this IEvent @event, Bounds bounds, ElementPath path, IComponentContext context)
        {
            if (@event is ILocationEvent location && !location.IsInBounds(bounds)) return false;
            if (@event is ITargettedEvent targetted && !targetted.IsOnPath(path, context)) return false;

            return true;
        }

        /// <summary>Whether an element's result means that no other element gets the event.</summary>
        public static bool StopsAt(this IEvent @event, IEventResult? result)
        {
            return result != null && (@event is not ITargettedEvent targetted || targetted.StopsWhenHandled);
        }
    }
}
