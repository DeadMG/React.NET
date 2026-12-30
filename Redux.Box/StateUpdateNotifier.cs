using Redux.Core;
using System;

namespace Redux.Box
{
    public class StateUpdateNotifier<TState, TAction> : IMiddleware<TState, TAction>
    {
        private readonly Action<TState, TState> onStateChanged;

        public StateUpdateNotifier(Action<TState, TState> onStateChanged)
        {
            this.onStateChanged = onStateChanged;
        }

        public void Dispatch(Action<TAction> next, TAction action, IReduxStore<TState, TAction> root)
        {
            var state = root.State;
            next(action);
            var newState = root.State;
            if (!Object.ReferenceEquals(state, newState))
            {
                onStateChanged(state, newState);
            }
        }
    }
}
