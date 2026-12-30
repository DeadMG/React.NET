using Redux.Core;
using System;

namespace Redux.Box
{
    public class NullMiddleware<TState, TAction> : IMiddleware<TState, TAction>
    {
        public void Dispatch(Action<TAction> next, TAction action, IReduxStore<TState, TAction> root)
        {
            next(action);
        }
    }
}
