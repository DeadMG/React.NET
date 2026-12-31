using React.Core;
using System;

namespace React.Box.ComponentContext
{
    public class FocusChanged : IEventResult
    {
        public required Guid To { get; init; }
    }
}
