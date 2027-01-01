using React.Core;

namespace React.Box.Events
{
    /// <summary>
    /// An event for particular elements, wherever they are in the tree. It can have more than one target,
    /// so unlike other events, it carries on to the rest of its targets after an element returns a result.
    /// </summary>
    public interface ITargettedEvent
    {
        /// <summary>Whether a target is at this path, or somewhere below it.</summary>
        bool IsOnPath(ElementPath path, IComponentContext context);

        /// <summary>Whether the element at this path is itself a target.</summary>
        bool IsTarget(ElementPath path, IComponentContext context);
    }
}
