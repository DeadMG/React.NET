using System;

namespace Redux.Core
{
    public interface IMiddleware<TAction>
    {
        void Dispatch(Action<TAction> next, TAction action);
    }
}
