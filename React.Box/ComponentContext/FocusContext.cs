using React.Box.Events;
using React.Core;

namespace React.Box.ComponentContext
{
    public interface IFocusContext
    {
        ElementPath? Focused { get; }
    }

    public class FocusContext : IFocusContext, IEventResultHandler
    {
        private FocusContext() { }

        private ElementPath? focused = null;

        public ElementPath? Focused => focused;

        private void FocusChange(IUpdateContext updateContext, ElementPath? id)
        {
            if (id == focused) return;

            var previous = focused;
            focused = id;

            updateContext.OnNextUpdate(new FocusChangeEvent
            {
                From = previous,
                To = focused
            });
        }

        public void ProcessEventResult(IUpdateContext updateContext, IEvent @event, IEventResult? result)
        {
            if (@event is MouseButtonEvent mouse && mouse.Button == MouseButton.Primary && mouse.State == MouseButtonState.Down)
            {
                // Blur if nobody told us they were focused.
                FocusChange(updateContext, (result as FocusChanged)?.To);
            }
        }

        public static IFocusContext Create()
        {
            return new FocusContext();
        }
    }
}
