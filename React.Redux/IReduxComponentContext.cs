namespace React.Redux
{
    public interface IReduxComponentContext<out TState, in Action>
    {
        void Dispatch(Action a);
        TState State { get; }
    }
}
