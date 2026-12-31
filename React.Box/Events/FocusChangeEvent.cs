using React.Core;
using System;

namespace React.Box.Events
{
    public class FocusChangeEvent : IEvent
    {
        public required Guid? From { get; init; }
        public required Guid? To { get; init; }
    }
}
