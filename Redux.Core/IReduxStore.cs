namespace Redux.Core
{
    public interface IReduxStore<out TState, in TAction>
    {
        void Dispatch(TAction a);
        TState State { get; }
    }
}
