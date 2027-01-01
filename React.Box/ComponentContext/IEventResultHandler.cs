using React.Core;

namespace React.Box.ComponentContext
{
    public interface IEventResultHandler
    {
        void ProcessEventResult(IUpdateContext updateContext, IEvent @event, IEventResult? result);
    }
}
