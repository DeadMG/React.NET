namespace Redux.Core
{
    public interface IMiddlewareCreator<in TState, TAction>
    {
        IMiddleware<TAction> Create(IReduxStore<TState, TAction> store);
    }
}
