using React.Box.ComponentContext;
using React.Core;

namespace React.Box.Events
{
    /// <summary>
    /// A key, for the focused element only. It reaches nothing while nothing is focused.
    /// Without an <see cref="IFocusContext"/>, it is offered to every element until one handles it.
    /// </summary>
    public class KeyboardEvent : IEvent, ITargettedEvent
    {
        public KeyboardEvent(string keyName, string? textValue, bool wasUp)
        {
            this.KeyName = keyName;
            this.WasUp = wasUp;
            this.TextValue = textValue;
        }

        public string KeyName { get; }
        public string? TextValue { get; }
        public bool WasUp { get; }

        public bool IsOnPath(ElementPath path, IComponentContext context) => !context.TryGet<IFocusContext>(out var focus) || path.IsPrefixOf(focus.Focused);
        public bool IsTarget(ElementPath path, IComponentContext context) => !context.TryGet<IFocusContext>(out var focus) || path == focus.Focused;
        public bool StopsWhenHandled => true;
    }
}
