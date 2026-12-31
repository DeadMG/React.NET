using React.Core;
using System;

namespace React.Box
{
    public class FocusContext
    {
        private Guid? focused = null;

        private readonly IUpdateContext updateContext;

        public FocusContext(IUpdateContext updateContext)
        {
            this.updateContext = updateContext;
        }

        public bool IsFocused(Guid id) => focused == id;

        public void FocusChange(Guid? id)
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
    }
}
