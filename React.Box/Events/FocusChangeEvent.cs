using React.Core;

namespace React.Box.Events
{
    public class FocusChangeEvent : IEvent, ITargettedEvent
    {
        public required ElementPath? From { get; init; }
        public required ElementPath? To { get; init; }

        public bool IsOnPath(ElementPath path, IComponentContext context)
        {
            if (From != null && path.IsPrefixOf(From)) return true;
            if (To != null && path.IsPrefixOf(To)) return true;

            return false;
        }

        public bool IsTarget(ElementPath path, IComponentContext context) => path == From || path == To;

        // The element losing focus and the one gaining it both need to know.
        public bool StopsWhenHandled => false;
    }
}
