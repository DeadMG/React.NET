using Redux.Core;
using System;

namespace React.Redux
{
    public class ReduxComponentContext
    {
        public static IReduxComponentContext<TState, TAction> For<TState, TAction>(IReduxStore<TState, TAction> store)
        {
            return new ReduxComponentContextImpl<TState, TAction>(() => store.State, action => store.Dispatch(action));
        }

        private class ReduxComponentContextImpl<TState, TAction> : IReduxComponentContext<TState, TAction>
        {
            private readonly Func<TState> getState;
            private readonly Action<TAction> dispatch;

            public ReduxComponentContextImpl(Func<TState> getState, Action<TAction> dispatch)
            {
                this.getState = getState;
                this.dispatch = dispatch;
            }

            public TState State => getState();

            public void Dispatch(TAction a)
            {
                dispatch(a);
            }
        }
    }
}
