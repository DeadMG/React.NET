using Redux.Core;
using System;

namespace Redux.Box
{
    public interface IMiddleware<TState, TAction>
    {
        void Dispatch(Action<TAction> next, TAction action, IReduxStore<TState, TAction> root);
    }
}
