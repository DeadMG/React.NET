using React.Core;

namespace React.Box.ComponentContext
{
    /// <summary>Chooses who an event is for, just before it is fired.</summary>
    public interface IEventTargetter
    {
        /// <summary>Returns the event to fire, which is the one given if there is nothing to choose.</summary>
        IEvent Target(IEvent @event);
    }
}
