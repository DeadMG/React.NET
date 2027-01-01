using React.Core;

namespace React.Box.Events
{
    /// <summary>
    /// An event for particular elements, wherever they are in the tree.
    /// </summary>
    public interface ITargettedEvent
    {
        /// <summary>Whether a target is at this path, or somewhere below it.</summary>
        bool IsOnPath(ElementPath path, IComponentContext context);

        /// <summary>Whether the element at this path is itself a target.</summary>
        bool IsTarget(ElementPath path, IComponentContext context);

        /// <summary>Whether it ends when an element returns a result, rather than carrying on to other targets.</summary>
        bool StopsWhenHandled { get; }
    }
}
