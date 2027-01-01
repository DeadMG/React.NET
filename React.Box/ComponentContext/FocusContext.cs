using React.Box.Events;
using React.Core;
using System;

namespace React.Box.ComponentContext
{
    public interface IFocusContext
    {
        bool IsFocused(Guid id);
    }

    public class FocusContext : IFocusContext, IEventTargetter, IEventResultHandler
    {
        private FocusContext() { }

        private ElementPath? focused = null;

        public bool IsFocused(Guid id) => focused?.EndsWith(id.ToString()) == true;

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

        public IEvent Target(IEvent @event) => @event is KeyboardEvent keyboard ? keyboard.For(focused) : @event;

        public void ProcessEventResult(IUpdateContext updateContext, IEvent @event, IEventResult result)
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
