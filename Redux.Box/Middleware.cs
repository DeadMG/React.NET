using Redux.Core;
using System.Linq;

namespace Redux.Box
{
    public class Middleware
    {
        public static IReduxStore<TState, TAction> Apply<TState, TAction>(IReduxStore<TState, TAction> existing, params IMiddleware<TState, TAction>[] middleware)
        {
            middleware = middleware.Where(x => x is not NullMiddleware<TState, TAction>).ToArray();

            if (middleware.Length == 0) return existing;

            return new MiddlewareStore<TState, TAction>(existing, middleware);
        }

        private class MiddlewareStore<TState, TAction> : IReduxStore<TState, TAction>
        {
            private readonly IReduxStore<TState, TAction> inner;
            private readonly IMiddleware<TState, TAction>[] middleware;

            public MiddlewareStore(IReduxStore<TState, TAction> inner, IMiddleware<TState, TAction>[] middleware)
            {
                this.inner = inner;
                this.middleware = middleware;
            }

            public TState State => inner.State;

            public void Dispatch(TAction a)
            {
                Dispatch(a, 0);
            }

            private void Dispatch(TAction a, int index)
            {
                if (index == middleware.Length)
                {
                    inner.Dispatch(a);
                } 
                else
                {
                    middleware[index].Dispatch(action => Dispatch(action, index + 1), a, this);
                }
            }
        }
    }
}
