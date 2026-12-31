using React.Core;

namespace React.Box.Events
{
    public class KeyboardEvent : IEvent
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
    }
}
