using React.Core;

namespace React.Box.ComponentContext
{
    public class FocusChanged : IEventResult
    {
        public required ElementPath To { get; init; }
    }
}
