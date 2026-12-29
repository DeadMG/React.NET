using React.Core;

namespace React.Redux
{
    public class StoreUpdateEvent<StoreState> : IEvent
    {
        public required StoreState Previous { get; init; }
        public required StoreState Updated { get; init; }
    }
}
