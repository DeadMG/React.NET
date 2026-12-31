namespace React.Core
{
    public interface ICanFireEvents
    {
        IEventResult? FireEvent(IEvent @event);
    }
}
