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

        private KeyboardEvent(KeyboardEvent original, ElementPath? target)
            : this(original.KeyName, original.TextValue, original.WasUp)
        {
            this.Target = target;
        }

        public string KeyName { get; }
        public string TextValue { get; }
        public bool WasUp { get; }
        public ElementPath? Target { get; }

        /// <summary>The same key, for another target. Nothing receives it if the target is null.</summary>
        public KeyboardEvent For(ElementPath? target) => new KeyboardEvent(this, target);

        public bool IsOnPath(ElementPath path) => Target != null && path.IsPrefixOf(Target);
        public bool IsTarget(ElementPath path) => path == Target;
    }
}
