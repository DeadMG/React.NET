using React.Box.ComponentContext;
using React.Core;

namespace React.Box.Events
{
    /// <summary>A key, for the focused element only. It reaches nothing until it has been given a target.</summary>
    public class KeyboardEvent : IEvent, ITargettedEvent
    {
        public KeyboardEvent(string keyName, string textValue, bool wasUp)
        {
            this.KeyName = keyName;
            this.WasUp = wasUp;
            this.TextValue = textValue;
        }

        public string KeyName { get; }
        public string TextValue { get; }
        public bool WasUp { get; }

        public bool IsOnPath(ElementPath path, IComponentContext context) => path.IsPrefixOf(context.Get<IFocusContext>().Focused);
        public bool IsTarget(ElementPath path, IComponentContext context) => path == context.Get<IFocusContext>().Focused;
    }
}
